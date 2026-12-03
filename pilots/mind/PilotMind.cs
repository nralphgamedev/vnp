using System;
using System.Collections.Generic;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// The pilot's judgement (docs/dev/PILOT_ADDENDUM.md): it reads one PilotView and nothing
/// else, so it decides the same from the live fight or a recorded moment. Between decisions it keeps only the
/// material it has seen (RememberMaterial) and its last harvest target (TargetStick).
/// Arbiter's planner tries short paths from where it is, and the decision core scores them by its wants, each always
/// on: harm a path would take, coming close to hazards, danger to its drones, and closing on the material it would
/// harvest. Behaviours are added one at a time, each kept only when its tests and the objective in real fights
/// say it works (the keep rule, PILOT_ADDENDUM.md); its weights come from the weight search; the rejected ones are in the journal and git history, not left in the code at 0.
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
	private readonly int _tHarm, _tHazard, _tDrones, _tHarvest, _tWithDrones, _tInReach, _tExplore, _tWithdraw;

	// How far it lets its drones' middle get, at this decision.
	private float _withDronesAt;
	// Harvesting's pull at this decision: 1 at the drone cap, growing as drones fall (RebuildPull).
	private float _rebuildPull = 1f;
	// Its health as a share of its maximum, at this decision.
	private float _healthShare = 1f;
	// How much harvesting on the move counts for its health, at this decision.
	private float _inReachHealth = 1f;
	// The drones' engage range, which some shapes are a share of.
	private float _droneReach;
	// How outnumbered it is at this decision (0 to 1), and the way away from what chases it.
	private float _outnumbered;
	public float Outnumbering => _outnumbered;
	private NVector2 _withdrawHeading;
	// The share of full speed away that counts as fully withdrawing (WithdrawEnough), at this decision.
	private float _withdrawEnough;
	// The way it explores at this decision, with no material in view: on the way it is going, or out from the gateway.
	private NVector2 _exploreHeading;
	// Material a path could pass within beam reach of at this decision: where each is and how near counts, edge in.
	private readonly List<(NVector2 At, float Reach)> _nearMaterial = new();
	// Memory (RememberMaterial): every piece of material it has seen, where, how big and its field's worth, until it
	// sees the spot without it; the farthest go first beyond MaxRemembered. Its only memory between decisions.
	private readonly Dictionary<int, (NVector2 At, float Radius, float Worth, float Seen)> _remembered = new();
	private readonly HashSet<int> _seenNow = new();
	private readonly List<int> _forget = new();
	private const int MaxRemembered = 512;
	// Material along the ways it could withdraw, at this decision (WithdrawPastMaterial).
	private readonly List<(NVector2 At, float Reach)> _lineMaterial = new();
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
	// Whether the target is remembered rather than in view (RememberMaterial), for Explain.
	private bool _targetRemembered;
	// Its target at the last decision (TargetStick), the one thing besides memory it keeps between decisions.
	private int _lastTargetId;
	private NVector2 _targetAt;
	private float _targetReach;

	public Arbiter.PathPlanner Planner => _planner;
	public Arbiter.Decision Move => _move;

	/// <summary>The material it would harvest at its latest decision, by ID, or 0 for none.</summary>
	public int TargetId => _hasTarget ? _targetId : 0;

	public PilotMind()
	{
		_tHarm = _move.AddTerm("harm", p => -_planner.HarmOf(p) / Math.Max(1f, _view.Health));
		_tHazard = _move.AddTerm("hazard", p => -_planner.ClosenessOf(p));
		_tDrones = _move.AddTerm("drones", p => -_planner.AllyDangerOf(p) * _reliance);
		// Harvesting pulls harder the fewer drones it has, as the designer harvests first when low (rebuilding).
		_tHarvest = _move.AddTerm("harvest", p => _hasTarget ? HarvestTerm(p) * _rebuildPull : 0f);
		// With its fighting drones, it counts by how much it relies on them, so with few it harvests to rebuild first, and by
		// the share of health left, as the designer avoids being touched more when low.
		_tWithDrones = _move.AddTerm("with drones", p => _fightingMiddle ? WithDronesTerm(p) * _reliance * _healthShare : WithDronesTerm(p));
		// Withdrawing when outnumbered: away from what chases it, by how far its chasers outnumber its drones, so a
		// bad start doesn't become a horde (they lose interest once far enough off).
		_tWithdraw = _move.AddTerm("withdraw", p => _outnumbered <= 0f ? 0f
			: _outnumbered * WithdrawTerm(p));
		// Exploring: with no material in view, going on to find some rather than sitting idle, as the designer does.
		_tExplore = _move.AddTerm("explore", p => _hasTarget ? 0f
			: NVector2.Dot(_planner.End(p) - _planner.Start.Position, _exploreHeading) / _planner.MaxTravel);
		// Harvesting on the move: the share of a path spent within beam reach of material, so it can withdraw or fight
		// beside its drones while its beam works, as the designer does; pulling harder with fewer drones, as harvesting
		// does, and less as health falls, as the designer avoids being touched more when low on health: from full
		// health down to nothing at InReachBelowHealth.
		_tInReach = _move.AddTerm("in beam reach", p => _nearMaterial.Count == 0 ? 0f : InReachTerm(p) * _rebuildPull * _inReachHealth);
	}

	/// <summary>Chooses a path from the view and returns it, or -1 if there is none. Its control is
	/// <c>Planner.Control(path)</c>.</summary>
	public int Decide(PilotView view, MindDefinition mind, in Planning planning)
	{
		_view = view;
		_droneReach = planning.DroneReach;
		ChooseHarvestTarget(view, mind);
		_lastTargetId = _hasTarget ? _targetId : 0;

		_planner.Horizon = Math.Max(0.2f, planning.LookAheadSeconds);
		_planner.Steps = Math.Max(4, (int)MathF.Round(_planner.Horizon / 0.1f));
		_planner.Directions = Math.Max(4, planning.Directions);
		_planner.Attention = planning.Attention;
		_planner.Build(new Arbiter.Motion { Position = view.Position, Velocity = view.Velocity, Control = view.Control },
			new Arbiter.Mover { MaxSpeed = view.MoveSpeed, Acceleration = planning.Acceleration, Deceleration = planning.Deceleration,
				ControlRate = planning.ControlRate });
		_planner.Assess(view.Threats, planning.HitRadius, mind.HazardClearance, planning.AllyRadius);

		// The weights are the mind's own at every moment; judgements scale the terms' values instead, so the weight search
		// tunes them as one set.
		_reliance = view.DroneCap > 0 ? Math.Clamp((float)view.Drones / view.DroneCap, 0f, 1f) : 0f;
		_move.SetWeight(_tHarm, mind.HarmWeight);
		_move.SetWeight(_tHazard, mind.HazardWeight);
		_move.SetWeight(_tDrones, mind.DroneDangerWeight);
		_rebuildPull = 1f + Math.Max(0f, mind.RebuildPull) * (1f - _reliance);
		_move.SetWeight(_tHarvest, mind.HarvestWeight);
		_withDronesAt = planning.DroneReach * mind.WithDronesReach;
		_fightingMiddle = mind.WithFightingDrones;
		DroneMiddle(view, mind.WithFightingDrones);
		// Not beside drones fighting what absorbs them (LeaveAbsorberFights): staying there only feeds it drones.
		if (_hasDrones && mind.LeaveAbsorberFights)
			foreach (PilotView.Enemy e in view.Enemies)
				if (e.AbsorbsDrones && NVector2.Distance(e.Position, _droneMiddle) - e.Radius <= planning.DroneReach)
				{
					_hasDrones = false;
					break;
				}
		_move.SetWeight(_tWithDrones, mind.WithDronesWeight);
		_healthShare = view.MaxHealth > 0f ? Math.Clamp(view.Health / view.MaxHealth, 0f, 1f) : 1f;
		_inReachHealth = mind.InReachBelowHealth < 1f
			? Math.Clamp((_healthShare - mind.InReachBelowHealth) / (1f - mind.InReachBelowHealth), 0f, 1f) : 0f;
		NearMaterial(view, mind);
		_move.SetWeight(_tInReach, mind.InReachWeight);
		_exploreHeading = ExploreHeading(view);
		_move.SetWeight(_tExplore, mind.ExploreWeight);
		Outnumbered(view, mind, planning.DroneReach * mind.WithdrawReach);
		_withdrawEnough = mind.WithdrawEnough;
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
	/// Debris reward upgrades make it) over its distance plus HarvestNearness. Chosen each decision from the view and
	/// what it remembers; its last target's pull is raised (TargetStick), so it doesn't dither between them.
	/// </summary>
	private void ChooseHarvestTarget(PilotView view, MindDefinition mind)
	{
		_hasTarget = false;
		_targetRemembered = false;
		float bestPull = 0f;
		// Outnumbered by what chases it, the side they are on (ChaserSideWorth): material that way is behind the pack.
		bool chased = false;
		NVector2 chaserSide = NVector2.Zero;
		if (mind.ChaserSideWorth < 1f)
		{
			float reach = mind.WithdrawReach * _droneReach;
			int chasing = 0;
			NVector2 sum = NVector2.Zero;
			foreach (PilotView.Enemy e in view.Enemies)
				if (e.Chasing && NVector2.Distance(view.Position, e.Position) - e.Radius <= reach)
				{
					chasing++;
					sum += e.Position;
				}
			chased = chasing > 0 && chasing - mind.ChasersAlone - view.Drones * mind.ChasersPerDrone > 0f;
			if (chased)
				chaserSide = sum / chasing - view.Position;
		}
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
			if (mind.RememberMaterial)
			{
				_seenNow.Add(m.Id);
				_remembered[m.Id] = (m.Position, m.Radius, worth, view.Time);
			}
			Consider(m.Id, m.Position, m.Radius, worth, 1f, false);
		}

		// Memory (RememberMaterial): material it has seen and can't see now competes by the same pull, its field's worth
		// as last seen. It forgets a piece only when it can see the spot and the piece isn't there.
		if (!mind.RememberMaterial)
			return;
		_forget.Clear();
		foreach (var (id, seen) in _remembered)
			if (!_seenNow.Contains(id))
			{
				// Forgotten when it can see the spot without it, or RememberSeconds after it was last in view.
				if (view.Sees(seen.At) || view.Time - seen.Seen > mind.RememberSeconds || view.Time < seen.Seen)
					_forget.Add(id);
				else
				{
					// Its pull falls evenly with distance, to nothing at RememberReach.
					float near = Math.Clamp(1f - NVector2.Distance(view.Position, seen.At) / Math.Max(1f, mind.RememberReach), 0f, 1f);
					Consider(id, seen.At, seen.Radius, seen.Worth, Math.Max(0f, mind.RememberedWorth) * near, true);
				}
			}
		foreach (int id in _forget)
			_remembered.Remove(id);
		_seenNow.Clear();
		while (_remembered.Count > MaxRemembered)
		{
			int farthestId = 0;
			float far = -1f;
			foreach (var (id, seen) in _remembered)
			{
				float d = NVector2.DistanceSquared(seen.At, view.Position);
				if (d > far)
				{
					far = d;
					farthestId = id;
				}
			}
			_remembered.Remove(farthestId);
		}

		void Consider(int id, NVector2 at, float radius, float worth, float share, bool remembered)
		{
			float reach = radius + view.BeamRange * mind.HoldWithinBeam;
			float gap = Math.Max(0f, NVector2.Distance(view.Position, at) - reach);
			float pull = share * MathF.Sqrt(worth) / (gap + Math.Max(0.01f, mind.HarvestNearness));
			// Material beside idle enemies is worth less: going there would wake them (NearIdleWorth).
			if (mind.NearIdleWorth < 1f && NearIdle(view, at, mind.IdleClearance * _droneReach))
				pull *= Math.Max(0f, mind.NearIdleWorth);
			if (chased && NVector2.Dot(at - view.Position, chaserSide) > 0f)
				pull *= Math.Max(0f, mind.ChaserSideWorth);
			// Its target from the last decision counts higher (TargetStick), so it switches only for a clearly better one.
			if (id == _lastTargetId)
				pull *= Math.Max(1f, mind.TargetStick);
			if (pull > bestPull)
			{
				bestPull = pull;
				_hasTarget = true;
				_targetId = id;
				_targetAt = at;
				_targetReach = reach;
				_targetRemembered = remembered;
			}
		}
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
		float nearest = float.MaxValue;
		NVector2 sum = NVector2.Zero;
		foreach (PilotView.Enemy e in view.Enemies)
		{
			float edge = NVector2.Distance(view.Position, e.Position) - e.Radius;
			if (e.Chasing && edge <= reach)
			{
				chasing++;
				sum += e.Position;
				nearest = Math.Min(nearest, edge);
			}
		}
		float excess = chasing - mind.ChasersAlone - view.Drones * mind.ChasersPerDrone;
		if (chasing == 0 || excess <= 0f)
			return;
		NVector2 away = view.Position - sum / chasing;
		if (away.LengthSquared() < 1e-6f)
			return;
		_withdrawHeading = NVector2.Normalize(away);
		if (mind.WithdrawPastMaterial > 0f)
			_withdrawHeading = PastMaterial(view, mind, _withdrawHeading);
		_outnumbered = Math.Clamp(excess / mind.WithdrawRamp, 0f, 1f);
		// Only as hurt as it is: at full health it stands and lets its drones and weapons fight a wave.
		if (mind.WithdrawWhenHurt && view.MaxHealth > 0f)
			_outnumbered *= Math.Clamp(1f - view.Health / view.MaxHealth, 0f, 1f);
		// Only while the nearest chaser is close (WithdrawWithin), fading out over WithdrawFade beyond it.
		if (mind.WithdrawWithin > 0f)
			_outnumbered *= Math.Clamp(1f - (nearest - mind.WithdrawWithin) / Math.Max(0.01f, mind.WithdrawFade), 0f, 1f);
	}

	/// <summary>The way to withdraw, among WithdrawHeadings ways none toward its chasers' middle: how directly each gets
	/// away, plus WithdrawPastMaterial times the share of a WithdrawLine-long line that way within beam reach of material
	/// worth harvesting and not beside idle enemies (WithdrawPastMaterial).</summary>
	private NVector2 PastMaterial(PilotView view, MindDefinition mind, NVector2 away)
	{
		_lineMaterial.Clear();
		float line = Math.Max(1f, mind.WithdrawLine);
		foreach (PilotView.Material m in view.Materials)
		{
			if (WorthOf(m, view) <= 0f)
				continue;
			float reach = m.Radius + view.BeamRange;
			if (NVector2.Distance(view.Position, m.Position) > line + reach)
				continue;
			if (mind.NearIdleWorth < 1f && NearIdle(view, m.Position, mind.IdleClearance * _droneReach))
				continue;
			_lineMaterial.Add((m.Position, reach));
		}
		if (_lineMaterial.Count == 0)
			return away;
		int ways = Math.Max(4, mind.WithdrawHeadings);
		const int Samples = 12;
		NVector2 best = away;
		float bestScore = 1f;
		float start = MathF.Atan2(away.Y, away.X);
		for (int w = 0; w < ways; w++)
		{
			float angle = start + MathF.Tau * w / ways;
			var heading = new NVector2(MathF.Cos(angle), MathF.Sin(angle));
			float direct = NVector2.Dot(heading, away);
			if (direct < 0f)
				continue;
			int inReach = 0;
			for (int s = 1; s <= Samples; s++)
			{
				NVector2 at = view.Position + heading * (line * s / Samples);
				foreach ((NVector2 m, float reach) in _lineMaterial)
					if (NVector2.DistanceSquared(at, m) <= reach * reach)
					{
						inReach++;
						break;
					}
			}
			float score = direct + mind.WithdrawPastMaterial * inReach / Samples;
			if (score > bestScore + 1e-6f)
			{
				bestScore = score;
				best = heading;
			}
		}
		return best;
	}

	/// <summary>How far a path takes it away along the way to withdraw, as a share of the farthest it could go; with
	/// WithdrawEnough, as a share of that much, at most 1, so every path that gets away fast enough counts the same and
	/// harvesting chooses among them.</summary>
	private float WithdrawTerm(int p)
	{
		float away = NVector2.Dot(_planner.End(p) - _planner.Start.Position, _withdrawHeading) / _planner.MaxTravel;
		return _withdrawEnough > 0f ? Math.Clamp(away / _withdrawEnough, -1f, 1f) : away;
	}

	/// <summary>Whether an idle enemy is within <paramref name="clearance"/> of <paramref name="point"/>, edge in.</summary>
	private static bool NearIdle(PilotView view, NVector2 point, float clearance)
	{
		foreach (PilotView.Enemy e in view.Enemies)
			if (!e.Chasing && NVector2.Distance(e.Position, point) - e.Radius < clearance)
				return true;
		return false;
	}

	private static float WorthOf(in PilotView.Material m, PilotView view) =>
		m.Mass * (m.IsAsteroid ? 1f : Math.Max(0f, view.DebrisValue));

	/// <summary>Closing on the harvest target: how much a path closes the gap to holding distance, as a share of the
	/// farthest it could go, so a path that overshoots past the rock scores worse than one that stops beside it.</summary>
	private float HarvestTerm(int p)
	{
		float Gap(NVector2 at) => Math.Max(0f, NVector2.Distance(at, _targetAt) - _targetReach);
		return (Gap(_planner.Start.Position) - Gap(_planner.End(p))) / _planner.MaxTravel;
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
		$"target {(_hasTarget ? _targetId + (_targetRemembered ? " (remembered)" : "") : "none")} | seen: enemies {_view.Enemies.Count}, material {_view.Materials.Count}, " +
		$"hazards {_view.Threats.Hazards.Length} | drones {_view.Drones}/{_view.DroneCap} | health {_view.Health:0} | " +
		$"paths: {_move.Explain(3, _planner.Describe)}";
}
