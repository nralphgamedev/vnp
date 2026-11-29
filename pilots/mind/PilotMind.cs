using System;
using System.Collections.Generic;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// The rebuilt pilot's judgement (docs/dev/calibration/PILOT_REBUILD_PLAN.md): it reads one PilotView and nothing
/// else, so it decides the same from the live fight or a recorded moment, and remembers nothing between decisions.
/// Arbiter's planner tries short paths from where it is, and the decision core scores them by its wants, each always
/// on: harm a path would take, coming close to hazards, danger to its drones, and closing on the material it would
/// harvest. Its one memory is the material it has seen (RememberMaterial), as a player remembers where the fields
/// were; a replay feeds it every moment in order, so it remembers the same. Behaviours are added one at a time, each kept only when its tests, agreement with the designer's moments
/// and real fights say it works.
/// </summary>
public sealed class PilotMind
{
	/// <summary>How it plans, from its skill level and the game's tuning.</summary>
	public struct Planning
	{
		public float LookAheadSeconds;
		public int Directions;
		public int Attention;
		public float Acceleration, Deceleration;
		/// <summary>How quickly its stick moves to a new direction, in full turns a second.</summary>
		public float ControlRate;
		/// <summary>The VNP's own size, for hazards reaching it.</summary>
		public float HitRadius;
		/// <summary>How far round it its drones ride, for hazards reaching them.</summary>
		public float AllyRadius;
		/// <summary>How far its drones reach to engage an enemy.</summary>
		public float DroneReach;
	}

	private readonly Arbiter.PathPlanner _planner = new();
	private readonly Arbiter.Decision _move = new("move");
	private readonly int _tHarm, _tHazard, _tDrones, _tHarvest, _tKeepAway, _tMoving, _tWithDrones, _tTurn, _tKeepAwayLow, _tInReach, _tExplore, _tLeaveIdle, _tWithdraw;

	// How far it keeps enemies coming for it, and how far it lets its drones' middle get, at this decision.
	private float _keepAwayAt, _withDronesAt;
	// Harvesting's pull at this decision: 1 at the drone cap, growing as drones fall (RebuildPull).
	private float _rebuildPull = 1f;
	// How much more it minds harm for being low on health, beyond counting it against its health (LowHealthCare).
	private float _lowHealthCare = 1f;
	// Its health as a share of its maximum, at this decision.
	private float _healthShare = 1f;
	// How much harvesting on the move counts for its health, at this decision.
	private float _inReachHealth = 1f;
	// How much what comes for it presses at this decision: 1 at the nearest coming enemy's touch, 0 from MovingReach on.
	private float _pressure;
	// The drones' engage range, which some shapes are a share of.
	private float _droneReach;
	// How near an idle enemy it can come without waking it, edge to edge, at this decision (IdleClearance).
	private float _idleClearance;
	// How outnumbered it is at this decision (0 to 1), and the way away from what chases it.
	private float _outnumbered;
	public float Outnumbering => _outnumbered;
	private NVector2 _withdrawHeading;
	// The way it explores at this decision, with no material in view: on the way it is going, or out from the gateway.
	private NVector2 _exploreHeading;
	// Material it has seen and not seen gone, by ID: where it is, its size and its worth.
	private readonly Dictionary<int, (NVector2 At, float Radius, float Worth)> _remembered = new();
	private readonly HashSet<int> _seenNow = new();
	private readonly List<int> _forget = new();
	private const int MaxRemembered = 256;
	// Material a path could pass within beam reach of at this decision: where each is and how near counts, edge in.
	private readonly List<(NVector2 At, float Reach)> _nearMaterial = new();
	private NVector2 _droneMiddle;
	// Whether the middle is its fighting drones' (WithFightingDrones).
	private bool _fightingMiddle;
	private bool _hasDrones;

	private PilotView _view;
	// How much it relies on its drones: their share of the cap.
	private float _reliance;

	// The material it would harvest at this decision: where it is, and how near counts as there.
	private bool _hasTarget;
	private int _targetId;
	private NVector2 _targetAt;
	private float _targetReach;

	public Arbiter.PathPlanner Planner => _planner;
	public Arbiter.Decision Move => _move;

	/// <summary>The material it would harvest at its latest decision, by ID, or 0 for none.</summary>
	public int TargetId => _hasTarget ? _targetId : 0;

	public PilotMind()
	{
		_tHarm = _move.AddTerm("harm", p => -_planner.HarmOf(p) / Math.Max(1f, _view.Health) * _lowHealthCare);
		_tHazard = _move.AddTerm("hazard", p => -_planner.ClosenessOf(p));
		_tDrones = _move.AddTerm("drones", p => -_planner.AllyDangerOf(p) * _reliance);
		// Harvesting pulls harder the fewer drones it has, as the designer harvests first when low (rebuilding).
		_tHarvest = _move.AddTerm("harvest", p => _hasTarget ? HarvestTerm(p) * _rebuildPull : 0f);
		_tKeepAway = _move.AddTerm("keep away", KeepAwayTerm);
		// Avoiding fights it can't afford: keeping away again, by the share of its drones it is missing.
		_tKeepAwayLow = _move.AddTerm("keep away, few drones", p => KeepAwayTerm(p) * (1f - _reliance));
		// Keeping moving: how far a path goes, as a share of the farthest it could, by how much what comes for it presses,
		// so it parks to harvest when nothing is near and keeps moving when something is (the designer's play).
		_tMoving = _move.AddTerm("moving", p => _pressure <= 0f ? 0f
			: _pressure * NVector2.Distance(_planner.End(p), _planner.Start.Position) / _planner.MaxTravel);
		// With its fighting drones, it counts by how much it relies on them, so with few it harvests to rebuild first, and by
		// the share of health left, as the designer avoids being touched more when low.
		_tWithDrones = _move.AddTerm("with drones", p => _fightingMiddle ? WithDronesTerm(p) * _reliance * _healthShare : WithDronesTerm(p));
		// Turning: 0 straight on, -1 straight back, against flicking from one way to another (the first pilot's lesson).
		_tTurn = _move.AddTerm("turn", TurnTerm);
		// Harvesting on the move: the share of a path spent within beam reach of material, so it can keep moving or keep
		// enemies off while its beam works, as the designer does; pulling harder with fewer drones, as harvesting does.
		// Leaving idle enemies alone: waking one wakes its group, and a field woken a group at a time becomes a horde.
		_tLeaveIdle = _move.AddTerm("leave idle", LeaveIdleTerm);
		// Withdrawing when outnumbered: away from what chases it, by how far its chasers outnumber its drones, so a
		// bad start doesn't become a horde (they lose interest once far enough off).
		_tWithdraw = _move.AddTerm("withdraw", p => _outnumbered <= 0f ? 0f
			: _outnumbered * NVector2.Dot(_planner.End(p) - _planner.Start.Position, _withdrawHeading) / _planner.MaxTravel);
		// Exploring: with no material in view, going on to find some rather than sitting idle, as the designer does.
		_tExplore = _move.AddTerm("explore", p => _hasTarget ? 0f
			: NVector2.Dot(_planner.End(p) - _planner.Start.Position, _exploreHeading) / _planner.MaxTravel);
		// It pulls less as health falls, as the designer avoids being touched more when low on health: from full health
		// down to nothing at InReachBelowHealth.
		_tInReach = _move.AddTerm("in beam reach", p => _nearMaterial.Count == 0 ? 0f : InReachTerm(p) * _rebuildPull * _inReachHealth);
	}

	/// <summary>Chooses a path from the view and returns it, or -1 if there is none. Its control is
	/// <c>Planner.Control(path)</c>.</summary>
	public int Decide(PilotView view, MindDefinition mind, in Planning planning)
	{
		_view = view;
		_droneReach = planning.DroneReach;
		_idleClearance = planning.DroneReach * mind.IdleClearance;
		if (mind.RememberMaterial)
			Remember(view);
		ChooseHarvestTarget(view, mind);

		_planner.Horizon = Math.Max(0.2f, planning.LookAheadSeconds);
		_planner.Steps = Math.Max(4, (int)MathF.Round(_planner.Horizon / 0.1f));
		_planner.Directions = Math.Max(4, planning.Directions);
		_planner.Attention = planning.Attention;
		_planner.Build(new Arbiter.Motion { Position = view.Position, Velocity = view.Velocity, Control = view.Control },
			new Arbiter.Mover { MaxSpeed = view.MoveSpeed, Acceleration = planning.Acceleration, Deceleration = planning.Deceleration,
				ControlRate = planning.ControlRate });
		// Its drones ride within the ally radius but go out to their engage range to fight, so danger to them can be
		// counted out to a share of that reach instead (DroneDangerReach).
		// Enemies coming for it close on where it will be, rather than keeping their course (PredictChasers).
		if (mind.PredictChasers)
			foreach (PilotView.Enemy e in view.Enemies)
				if (e.Chasing)
					view.Threats.Pursue(e.Id, e.Velocity.Length());
		float allyRadius = mind.DroneDangerReach > 0f ? planning.DroneReach * mind.DroneDangerReach : planning.AllyRadius;
		_planner.Assess(view.Threats, planning.HitRadius, mind.HazardClearance, allyRadius);

		// The weights are the mind's own at every moment; judgements scale the terms' values instead, so weights can be
		// fitted to recorded moments as one set.
		_reliance = view.DroneCap > 0 ? Math.Clamp((float)view.Drones / view.DroneCap, 0f, 1f) : 0f;
		_lowHealthCare = mind.LowHealthCare > 0f && view.Health > 0f
			? MathF.Pow(Math.Max(1f, view.MaxHealth / view.Health), mind.LowHealthCare) : 1f;
		_move.SetWeight(_tHarm, mind.HarmWeight);
		_move.SetWeight(_tHazard, mind.HazardWeight);
		_move.SetWeight(_tDrones, mind.DroneDangerWeight);
		_rebuildPull = 1f + Math.Max(0f, mind.RebuildPull) * (1f - _reliance);
		_move.SetWeight(_tHarvest, mind.HarvestWeight);
		_keepAwayAt = planning.DroneReach * mind.KeepAwayReach;
		_move.SetWeight(_tKeepAway, mind.KeepAwayWeight);
		_move.SetWeight(_tKeepAwayLow, mind.KeepAwayWhenLow);
		_pressure = PressureOf(view, planning.DroneReach * mind.MovingReach);
		_move.SetWeight(_tMoving, mind.MovingWeight);
		_withDronesAt = planning.DroneReach * mind.WithDronesReach;
		_fightingMiddle = mind.WithFightingDrones;
		DroneMiddle(view, mind.WithFightingDrones);
		_move.SetWeight(_tWithDrones, mind.WithDronesWeight);
		_move.SetWeight(_tTurn, mind.TurnWeight);
		_healthShare = view.MaxHealth > 0f ? Math.Clamp(view.Health / view.MaxHealth, 0f, 1f) : 1f;
		_inReachHealth = mind.InReachBelowHealth < 1f
			? Math.Clamp((_healthShare - mind.InReachBelowHealth) / (1f - mind.InReachBelowHealth), 0f, 1f) : 0f;
		NearMaterial(view, mind);
		_move.SetWeight(_tInReach, mind.InReachWeight);
		_exploreHeading = ExploreHeading(view);
		_move.SetWeight(_tExplore, mind.ExploreWeight);
		_move.SetWeight(_tLeaveIdle, mind.LeaveIdleWeight);
		Outnumbered(view, mind, planning.DroneReach * mind.WithdrawReach);
		_move.SetWeight(_tWithdraw, mind.WithdrawWeight);
		int best = _move.Choose(_planner.Count);
		// With nothing to gain by moving, it stays put, rather than taking whichever path happens to come first.
		int stop = _planner.Count - 1;
		if (best >= 0 && _planner.IncludeStop && _move.TotalOf(stop) >= _move.TotalOf(best) - 1e-6f)
			best = stop;
		return best;
	}

	/// <summary>
	/// The material with the most pull from where it is: its worth's square root (mass, with debris valued as
	/// Debris reward upgrades make it) over its distance plus HarvestNearness. Chosen afresh each decision, from the
	/// view alone; heading for a rock raises its pull over the others, so it doesn't dither between them.
	/// </summary>
	private void ChooseHarvestTarget(PilotView view, MindDefinition mind)
	{
		ChooseInView(view, mind);
		if (_hasTarget || !mind.RememberMaterial || _remembered.Count == 0)
			return;
		// Nothing in view: the remembered material with the most pull, as the designer heads back to fields they passed.
		float bestPull = 0f;
		foreach (var (id, seen) in _remembered)
		{
			float reach = seen.Radius + view.BeamRange * mind.HoldWithinBeam;
			float gap = Math.Max(0f, NVector2.Distance(view.Position, seen.At) - reach);
			float pull = MathF.Sqrt(seen.Worth) / (gap + Math.Max(0.01f, mind.HarvestNearness));
			if (pull > bestPull)
			{
				bestPull = pull;
				_hasTarget = true;
				_targetId = id;
				_targetAt = seen.At;
				_targetReach = reach;
			}
		}
	}

	/// <summary>The material in view with the most pull, as below.</summary>
	private void ChooseInView(PilotView view, MindDefinition mind)
	{
		_hasTarget = false;
		float bestPull = 0f;
		float clusterReach = mind.ClusterReach * _droneReach;
		foreach (PilotView.Material m in view.Materials)
		{
			float worth = WorthOf(m, view);
			if (worth <= 0f)
				continue;
			// A rock in a field counts the field around it, which its drones harvest beside it (ClusterWeight).
			if (mind.ClusterWeight > 0f && clusterReach > 0f)
				foreach (PilotView.Material other in view.Materials)
					if (other.Id != m.Id && NVector2.DistanceSquared(other.Position, m.Position) <= clusterReach * clusterReach)
						worth += mind.ClusterWeight * WorthOf(other, view);
			float reach = m.Radius + view.BeamRange * mind.HoldWithinBeam;
			float gap = Math.Max(0f, NVector2.Distance(view.Position, m.Position) - reach);
			float pull = MathF.Sqrt(worth) / (gap + Math.Max(0.01f, mind.HarvestNearness));
			// Material beside idle enemies, or with them on the way to it, is worth less: going there would wake them
			// (NearIdleWorth; the first pilot's lesson that an enemy on the way to material counts as danger at it).
			if (mind.NearIdleWorth < 1f && NearIdle(view, m.Position, mind.IdleClearance * _droneReach,
				mind.IdleOnTheWay ? view.Position : m.Position))
				pull *= Math.Max(0f, mind.NearIdleWorth);
			if (pull > bestPull)
			{
				bestPull = pull;
				_hasTarget = true;
				_targetId = m.Id;
				_targetAt = m.Position;
				_targetReach = reach;
			}
		}
	}

	/// <summary>How much what comes for it presses: 1 at the nearest coming enemy's touch, falling evenly to 0 at
	/// <paramref name="reach"/> from the VNP to its edge.</summary>
	private static float PressureOf(PilotView view, float reach)
	{
		if (reach <= 0f)
			return 0f;
		float nearest = float.MaxValue;
		foreach (PilotView.Enemy e in view.Enemies)
			if (e.Chasing)
				nearest = Math.Min(nearest, NVector2.Distance(view.Position, e.Position) - e.Radius);
		return Math.Clamp(1f - nearest / reach, 0f, 1f);
	}

	/// <summary>The way to explore: on the way it is going, if it is moving at a quarter of its speed or more, so it
	/// doesn't turn back over ground it has seen; otherwise out from the gateway (the arena's origin, which the screen's
	/// indicator always shows), since fields are placed as the arena is explored outward.</summary>
	private static NVector2 ExploreHeading(PilotView view)
	{
		if (view.Velocity.LengthSquared() >= 0.0625f * view.MoveSpeed * view.MoveSpeed)
			return NVector2.Normalize(view.Velocity);
		return view.Position.LengthSquared() > 1f ? NVector2.Normalize(view.Position) : NVector2.UnitX;
	}

	/// <summary>Gathers the material a path could come within beam reach of: worth something, and no farther than the
	/// farthest a path goes plus its beam reach.</summary>
	private void NearMaterial(PilotView view, MindDefinition mind)
	{
		_nearMaterial.Clear();
		float travel = _planner.MaxTravel;
		foreach (PilotView.Material m in view.Materials)
		{
			if (m.Mass * (m.IsAsteroid ? 1f : Math.Max(0f, view.DebrisValue)) <= 0f)
				continue;
			float reach = m.Radius + view.BeamRange;
			// Material beside idle enemies isn't worth lingering by, as it isn't worth heading for (NearIdleWorth).
			if (mind.NearIdleWorth < 1f && NearIdle(view, m.Position, mind.IdleClearance * _droneReach))
				continue;
			if (NVector2.Distance(view.Position, m.Position) <= travel + reach)
				_nearMaterial.Add((m.Position, reach));
		}
	}

	/// <summary>The share of a path's steps within beam reach of any material near enough to matter.</summary>
	private float InReachTerm(int p)
	{
		int steps = _planner.Steps, inReach = 0;
		for (int i = 0; i < steps; i++)
		{
			NVector2 at = _planner.Point(p, i);
			foreach ((NVector2 m, float reach) in _nearMaterial)
				if (NVector2.DistanceSquared(at, m) <= reach * reach)
				{
					inReach++;
					break;
				}
		}
		return (float)inReach / Math.Max(1, steps);
	}

	/// <summary>How outnumbered it is: the enemies chasing it within <paramref name="reach"/> (edge in) beyond
	/// ChasersAlone and ChasersPerDrone for each of its drones, over WithdrawRamp, from 0 to 1; and the way away from them, from their
	/// middle.</summary>
	private void Outnumbered(PilotView view, MindDefinition mind, float reach)
	{
		_outnumbered = 0f;
		if (reach <= 0f || mind.WithdrawRamp <= 0f)
			return;
		int chasing = 0;
		NVector2 sum = NVector2.Zero;
		foreach (PilotView.Enemy e in view.Enemies)
			if (e.Chasing && NVector2.Distance(view.Position, e.Position) - e.Radius <= reach)
			{
				chasing++;
				sum += e.Position;
			}
		float excess = chasing - mind.ChasersAlone - view.Drones * mind.ChasersPerDrone;
		if (chasing == 0 || excess <= 0f)
			return;
		NVector2 away = view.Position - sum / chasing;
		if (away.LengthSquared() < 1e-6f)
			return;
		_withdrawHeading = NVector2.Normalize(away);
		_outnumbered = Math.Clamp(excess / mind.WithdrawRamp, 0f, 1f);
		// Only as hurt as it is: at full health it stands and lets its drones and weapons fight a wave.
		if (mind.WithdrawWhenHurt && view.MaxHealth > 0f)
			_outnumbered *= Math.Clamp(1f - view.Health / view.MaxHealth, 0f, 1f);
	}

	/// <summary>Whether an idle enemy is within <paramref name="clearance"/> of <paramref name="point"/>, edge in.</summary>
	private static bool NearIdle(PilotView view, NVector2 point, float clearance) => NearIdle(view, point, clearance, point);

	/// <summary>Whether an idle enemy is within <paramref name="clearance"/> of the way from <paramref name="from"/>
	/// to <paramref name="point"/>, edge in.</summary>
	private static bool NearIdle(PilotView view, NVector2 point, float clearance, NVector2 from)
	{
		foreach (PilotView.Enemy e in view.Enemies)
			if (!e.Chasing && Arbiter.Area.DistanceToSegment(e.Position, from, point) - e.Radius < clearance)
				return true;
		return false;
	}

	/// <summary>Leaving idle enemies alone: for each idle enemy within reach, how much a path takes it out of its
	/// clearance (IdleClearance), from where it is to where the path ends, 1 for all of it; negative closing in.</summary>
	private float LeaveIdleTerm(int p)
	{
		if (_idleClearance <= 0f)
			return 0f;
		NVector2 start = _planner.Start.Position, end = _planner.End(p);
		float total = 0f;
		foreach (PilotView.Enemy e in _view.Enemies)
		{
			if (e.Chasing)
				continue;
			float now = Math.Clamp(1f - (NVector2.Distance(start, e.Position) - e.Radius) / _idleClearance, 0f, 1f);
			float then = Math.Clamp(1f - (NVector2.Distance(end, e.Position) - e.Radius) / _idleClearance, 0f, 1f);
			total += now - then;
		}
		return total;
	}

	private static float WorthOf(in PilotView.Material m, PilotView view) =>
		m.Mass * (m.IsAsteroid ? 1f : Math.Max(0f, view.DebrisValue));

	/// <summary>Remembers the material in view, and forgets material it remembers where it can see it isn't any more.</summary>
	private void Remember(PilotView view)
	{
		_seenNow.Clear();
		foreach (PilotView.Material m in view.Materials)
		{
			_seenNow.Add(m.Id);
			float worth = WorthOf(m, view);
			if (worth > 0f)
				_remembered[m.Id] = (m.Position, m.Radius, worth);
		}
		_forget.Clear();
		foreach (var (id, seen) in _remembered)
			if (!_seenNow.Contains(id) && view.Sees(seen.At))
				_forget.Add(id);
		foreach (int id in _forget)
			_remembered.Remove(id);
		// Beyond what it can keep, the farthest go first.
		while (_remembered.Count > MaxRemembered)
		{
			int farthest = 0;
			float far = -1f;
			foreach (var (id, seen) in _remembered)
			{
				float d = NVector2.DistanceSquared(seen.At, view.Position);
				if (d > far)
				{
					far = d;
					farthest = id;
				}
			}
			_remembered.Remove(farthest);
		}
	}

	/// <summary>Closing on the harvest target: how much a path closes the gap to holding distance, as a share of the
	/// farthest it could go, so a path that overshoots past the rock scores worse than one that stops beside it.</summary>
	private float HarvestTerm(int p)
	{
		float Gap(NVector2 at) => Math.Max(0f, NVector2.Distance(at, _targetAt) - _targetReach);
		return (Gap(_planner.Start.Position) - Gap(_planner.End(p))) / _planner.MaxTravel;
	}

	/// <summary>Keeping enemies coming for it out at its drones' reach: for each, how much a path keeps it from
	/// closing inside that distance, edge to edge, by how near it can come to the path's end, as a share of the farthest
	/// the path could go. Enemies inside it already count most, and a crowd counts for more than one.</summary>
	private float KeepAwayTerm(int p)
	{
		if (_keepAwayAt <= 0f)
			return 0f;
		NVector2 start = _planner.Start.Position, end = _planner.End(p);
		float horizon = _planner.Horizon, total = 0f;
		foreach (PilotView.Enemy e in _view.Enemies)
		{
			if (!e.Chasing)
				continue;
			float now = Math.Max(0f, _keepAwayAt - (NVector2.Distance(start, e.Position) - e.Radius));
			// It comes for the VNP, so by the path's end it has closed on where the VNP will be at its own speed. Carried
			// straight on instead, an enemy met head-on would seem to pass behind a path straight through it.
			float then = Math.Max(0f, _keepAwayAt - (NVector2.Distance(end, e.Position) - e.Radius - e.Velocity.Length() * horizon));
			total += now - then;
		}
		return total / _planner.MaxTravel;
	}

	/// <summary>A cost for heading off at an angle to the way it is going: 0 straight on, -1 straight back; nothing
	/// when it is nearly still.</summary>
	private float TurnTerm(int p)
	{
		NVector2 velocity = _planner.Start.Velocity, moved = _planner.End(p) - _planner.Start.Position;
		if (velocity.LengthSquared() < 4f || moved.LengthSquared() < 0.01f)
			return 0f;
		return -(1f - NVector2.Dot(NVector2.Normalize(velocity), NVector2.Normalize(moved))) * 0.5f;
	}

	/// <summary>The middle of its drones, where three or more are in view.</summary>
	private void DroneMiddle(PilotView view, bool fighting)
	{
		// The middle of its fighting drones when three or more fight (WithFightingDrones), else of them all.
		if (fighting)
		{
			NVector2 sum = NVector2.Zero;
			int n = 0;
			for (int i = 0; i < view.DronePositions.Count; i++)
				if (i < view.DroneFighting.Count && view.DroneFighting[i])
				{
					sum += view.DronePositions[i];
					n++;
				}
			_hasDrones = n >= 3;
			if (_hasDrones)
				_droneMiddle = sum / n;
			return;
		}
		_hasDrones = view.DronePositions.Count >= 3;
		if (!_hasDrones)
			return;
		NVector2 all = NVector2.Zero;
		foreach (NVector2 d in view.DronePositions)
			all += d;
		_droneMiddle = all / view.DronePositions.Count;
	}

	/// <summary>Staying with its drones: how much a path keeps it from drawing away from their middle past
	/// WithDronesReach, as a share of the farthest it could go, so it doesn't outrun them.</summary>
	private float WithDronesTerm(int p)
	{
		if (!_hasDrones)
			return 0f;
		float Gap(NVector2 at) => Math.Max(0f, NVector2.Distance(at, _droneMiddle) - _withDronesAt);
		return (Gap(_planner.Start.Position) - Gap(_planner.End(p))) / _planner.MaxTravel;
	}

	/// <summary>Its latest decision in a line: the target and the best few paths with the terms that scored them.</summary>
	public string Explain() =>
		$"target {(_hasTarget ? _targetId.ToString() : "none")} | seen: enemies {_view.Enemies.Count}, material {_view.Materials.Count}, " +
		$"hazards {_view.Threats.Hazards.Length} | drones {_view.Drones}/{_view.DroneCap} | health {_view.Health:0} | " +
		$"paths: {_move.Explain(3, _planner.Describe)}";
}
