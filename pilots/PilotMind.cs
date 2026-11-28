using Godot;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// A rebuilt pilot's mind: it decides where to move from a PilotView alone, by scoring Arbiter's candidate paths
/// with always-on wants weighted by a MindDefinition (docs/dev/calibration/PILOT_REBUILD_PLAN.md). It reads nothing
/// from the live fight, so it can also be asked what it would do at a recorded moment.
///
/// No want switches another off: each is scaled by what the view shows. Behaviours are added one at a time, each
/// kept only once its behaviour tests pass; so far:
/// - keeping safe: the harm a path would bring, coming close to hazards, and danger to its drones;
/// - harvesting: going for the best material it sees until its beam reaches it, or heading on to find some;
///   and keeping its beam on material as it goes, so it harvests on the move;
/// - keeping what comes at drone reach: enemies coming for it kept beyond about its drones' engage range, by where
///   they will be, and keeping up speed, as the designer does with a wave;
/// - withdrawing: once what comes for it is more than it can afford, pulling away from it, toward material that
///   looks safer, so it drags its drones out of a fight it can't win.
/// </summary>
public sealed class PilotMind
{
	private readonly MindDefinition _mind;
	private readonly PilotDefinition _skill;
	private readonly Arbiter.IRandom _random;
	private readonly Arbiter.PathPlanner _planner = new();
	private readonly Arbiter.Decision _move = new("move");
	private readonly int _tHarm, _tClose, _tDrones, _tHarvest, _tBeam, _tIncoming, _tMove, _tAway, _tExplore, _tTurn;

	// What the terms aim at this decision.
	private int _targetId;
	private NVector2 _harvestAt;
	private float _harvestReach;
	private NVector2 _exploreAt;
	private readonly Vector2 _exploreHeading;
	// Material near enough to reach on a path this decision, with how near the beam must be (its radius plus the
	// beam's reach), for the beam term; and where each enemy coming for it will be, for the incoming term.
	private NVector2[] _reachable = new NVector2[128];
	private float[] _reachableRadius = new float[128];
	private int _reachableCount;
	private NVector2[] _incoming = new NVector2[128];
	private float[] _incomingRadius = new float[128];
	private int _incomingCount;
	private float _keepIncoming;
	// How far past what it can afford the threat is, from 0 (affordable) to 1 (twice it), and which way is away.
	private float _withdraw;
	private double _lastTime = double.NaN;
	private NVector2 _away;

	/// <summary>The threat at its latest decision against what it could afford: above 1 it withdraws.</summary>
	public float Pressure { get; private set; }

	/// <summary>What it is doing, in a word or two, for explaining.</summary>
	public string Goal { get; private set; } = "";

	/// <summary>Its latest movement decision: every path's value for every term, and the one chosen. Read-only,
	/// for the replay, which compares its choice with a person's at recorded moments.</summary>
	public Arbiter.Decision Moves => _move;

	/// <summary>The paths of its latest decision, read-only, for the replay.</summary>
	public Arbiter.PathPlanner Paths => _planner;

	public PilotMind(MindDefinition mind, PilotDefinition skill, Arbiter.IRandom random, Vector2 exploreHeading)
	{
		_mind = mind;
		_skill = skill;
		_random = random;
		_exploreHeading = exploreHeading;
		_tHarm = _move.AddTerm("harm", p => -_planner.HarmOf(p) / Mathf.Max(1f, _health));
		_tClose = _move.AddTerm("close", p => -_planner.ClosenessOf(p));
		_tDrones = _move.AddTerm("drones", p => -_planner.AllyDangerOf(p));
		_tHarvest = _move.AddTerm("harvest", HarvestTerm);
		_tBeam = _move.AddTerm("beam", BeamTerm);
		_tIncoming = _move.AddTerm("incoming", IncomingTerm);
		_tAway = _move.AddTerm("away", p => NVector2.Dot(_planner.End(p) - _planner.Start.Position, _away) / _planner.MaxTravel);
		_tMove = _move.AddTerm("move", p => NVector2.Distance(_planner.End(p), _planner.Start.Position) / _planner.MaxTravel);
		_tExplore = _move.AddTerm("explore", p => Progress(p, _exploreAt));
		_tTurn = _move.AddTerm("turn", TurnTerm);
	}

	private float _health;

	/// <summary>
	/// Where to move now, as a stick direction up to length 1. <paramref name="stick"/> is where the stick is, and
	/// <paramref name="stickRate"/> how fast it turns, so the paths it weighs are ones it can really fly.
	/// </summary>
	public Vector2 Decide(PilotView view, Vector2 stick, float stickRate)
	{
		_health = view.Health;

		// The paths it could fly over its look-ahead, assessed against what it notices.
		_planner.Horizon = Mathf.Max(0.2f, _skill.LookAheadSeconds);
		_planner.Steps = Mathf.Max(4, Mathf.RoundToInt(_planner.Horizon / 0.1f));
		_planner.Directions = Mathf.Max(4, _skill.PathDirections);
		_planner.Attention = _skill.Attention;
		_planner.Build(new Arbiter.Motion { Position = view.Position.ToArbiter(), Velocity = view.Velocity.ToArbiter(), Control = stick.ToArbiter() },
			new Arbiter.Mover { MaxSpeed = view.MoveSpeed, Acceleration = view.Acceleration, Deceleration = view.Deceleration, ControlRate = stickRate });
		view.Situation.Overlook(_skill.DodgeChance, _random);
		_planner.Assess(view.Situation, view.HitRadius, _mind.KeepClearDistance, view.DroneFlockRadius * 1.5f);

		JudgeThreat(view);
		bool harvesting = PickMaterial(view);
		GatherReachable(view);
		GatherIncoming(view);
		if (!harvesting)
			_exploreAt = (view.Position + _exploreHeading * view.MoveSpeed * _planner.Horizon * 2f).ToArbiter();
		Goal = _withdraw > 0f ? "withdrawing" : harvesting ? "harvesting" : "exploring";

		_move.SetWeight(_tHarm, _mind.HarmWeight);
		_move.SetWeight(_tClose, _mind.CloseWeight);
		_move.SetWeight(_tDrones, _mind.DroneDangerWeight * view.DroneReliance);
		_move.SetWeight(_tHarvest, harvesting ? _mind.HarvestWeight : 0f);
		_move.SetWeight(_tBeam, _reachableCount > 0 ? _mind.BeamWeight : 0f);
		_move.SetWeight(_tIncoming, _incomingCount > 0 ? _mind.IncomingWeight : 0f);
		_move.SetWeight(_tMove, _mind.MoveWeight);
		_move.SetWeight(_tAway, _withdraw > 0f ? _mind.WithdrawWeight * _withdraw : 0f);
		_move.SetWeight(_tExplore, harvesting ? 0f : _mind.ExploreWeight);
		_move.SetWeight(_tTurn, _mind.TurnCost);

		int best = _move.Choose(_planner.Count);
		Vector2 control = best >= 0 ? _planner.Control(best).ToGodot() : Vector2.Zero;
		if (control.LengthSquared() > 0.0001f && _skill.WanderDegrees > 0f)
			control = control.Rotated(Mathf.DegToRad(_skill.WanderDegrees) * (_random.Value() * 2f - 1f));
		return control.LimitLength(1f);
	}

#if TOOLS
	/// <summary>Its latest decision in a line: what it was doing and its best few paths, term by term.</summary>
	public string Explain() => $"MIND {Goal} pressure {Pressure:0.00} | paths: {_move.Explain(3, _planner.Describe)}";
#endif

	// ───────────── Withdrawing ─────────────

	/// <summary>The threat from enemies coming for it, against what it can afford with its drones and level, and
	/// which way is away from it.</summary>
	private void JudgeThreat(PilotView view)
	{
		float range = view.DroneEngageRange * 2f;
		float threat = 0f, pull = 0f;
		Vector2 away = Vector2.Zero;
		for (int i = 0; i < view.EnemyCount; i++)
		{
			PilotView.Enemy e = view.Enemies[i];
			if (!e.Chasing)
				continue;
			Vector2 offset = view.Position - e.Position;
			float distance = Mathf.Max(0.5f, offset.Length() - e.Radius);
			float closeness = Mathf.Clamp(1f - distance / range, 0f, 1f);
			float weight = e.AbsorbsDrones ? _mind.DroneEaterThreat : 1f;
			threat += weight * closeness * closeness;
			away += offset / Mathf.Max(0.5f, offset.Length()) * weight * closeness;
			pull += weight * closeness;
		}
		float affordable = _mind.AffordableThreat * (1f + _mind.StrengthPerDrone * view.DroneCount
			+ _mind.StrengthPerLevel * Mathf.Max(0, view.Level - 1));
		float pressure = threat / Mathf.Max(0.01f, affordable);
		// It rises at once and falls slowly.
		float since = double.IsNaN(_lastTime) ? 0f : (float)Mathf.Max(0.0, view.Time - _lastTime);
		_lastTime = view.Time;
		Pressure = Mathf.Max(pressure, Pressure - _mind.PressureFall * since);
		// Withdrawing is only as strong as the threat is one-sided: from all round, away points nowhere, and pulling
		// that way only squeezes it through a gap in the ring.
		float oneSided = pull > 0f ? away.Length() / pull : 0f;
		_withdraw = Mathf.Clamp(Pressure - 1f, 0f, 1f) * oneSided;
		_away = away != Vector2.Zero ? away.Normalized().ToArbiter() : NVector2.Zero;
	}

	/// <summary>How dangerous a spot is: the enemies coming for it near there, drone eaters counting more.</summary>
	private float DangerAt(PilotView view, Vector2 at)
	{
		float danger = 0f;
		float near = view.DroneEngageRange;
		for (int i = 0; i < view.EnemyCount; i++)
		{
			PilotView.Enemy e = view.Enemies[i];
			if (!e.Chasing)
				continue;
			float closeness = Mathf.Clamp(1f - (e.Position.DistanceTo(at) - e.Radius) / near, 0f, 1f);
			danger += closeness * (e.AbsorbsDrones ? _mind.DroneEaterThreat : 1f);
		}
		return danger;
	}

	// ───────────── Harvesting ─────────────

	/// <summary>Picks the best material it sees, by worth discounted by distance, keeping to the one it was going
	/// for unless another is clearly better. False when it sees none.</summary>
	private bool PickMaterial(PilotView view)
	{
		int best = -1;
		float bestScore = 0f;
		float clusterSquared = _mind.ClusterRadius * _mind.ClusterRadius;
		for (int i = 0; i < view.MaterialCount; i++)
		{
			PilotView.Material m = view.Materials[i];
			float worth = m.Mass * (m.Asteroid ? 1f : view.DebrisValue);
			// The asteroids around it, so a cluster beats a lone rock.
			if (_mind.ClusterWeight > 0f)
			{
				for (int j = 0; j < view.MaterialCount; j++)
				{
					PilotView.Material other = view.Materials[j];
					if (j != i && other.Asteroid && other.Position.DistanceSquaredTo(m.Position) <= clusterSquared)
						worth += _mind.ClusterWeight * other.Mass;
				}
			}
			float edge = Mathf.Max(0f, m.Position.DistanceTo(view.Position) - m.Radius);
			float score = Mathf.Sqrt(Mathf.Max(0.01f, worth)) / (edge + _mind.MaterialDistanceOffset);
			if (m.Id == _targetId)
				score *= _mind.KeepTargetBonus;
			// While withdrawing, material in danger counts for less, so it heads for what looks safer.
			if (_withdraw > 0f)
				score /= 1f + _withdraw * DangerAt(view, m.Position);
			if (score > bestScore)
			{
				bestScore = score;
				best = i;
			}
		}
		if (best < 0)
		{
			_targetId = 0;
			return false;
		}
		PilotView.Material target = view.Materials[best];
		_targetId = target.Id;
		_harvestAt = target.Position.ToArbiter();
		_harvestReach = target.Radius + view.BeamRange * _mind.HoldWithinBeam;
		return true;
	}

	/// <summary>The material its beam could reach somewhere along a path this decision.</summary>
	private void GatherReachable(PilotView view)
	{
		_reachableCount = 0;
		float travel = view.MoveSpeed * _planner.Horizon;
		for (int i = 0; i < view.MaterialCount; i++)
		{
			PilotView.Material m = view.Materials[i];
			float reach = m.Radius + view.BeamRange;
			if (m.Position.DistanceTo(view.Position) > travel + reach)
				continue;
			if (_reachableCount == _reachable.Length)
			{
				System.Array.Resize(ref _reachable, _reachable.Length * 2);
				System.Array.Resize(ref _reachableRadius, _reachableRadius.Length * 2);
			}
			_reachable[_reachableCount] = m.Position.ToArbiter();
			_reachableRadius[_reachableCount++] = reach;
		}
	}

	/// <summary>Where each enemy coming for it will be at the end of its look-ahead, near enough to matter.</summary>
	private void GatherIncoming(PilotView view)
	{
		_incomingCount = 0;
		_keepIncoming = _mind.KeepIncomingDistance > 0f ? _mind.KeepIncomingDistance : view.DroneEngageRange;
		_keepIncoming = Mathf.Lerp(_keepIncoming, Mathf.Max(_keepIncoming, _mind.WithdrawDistance), _withdraw);
		for (int i = 0; i < view.EnemyCount; i++)
		{
			PilotView.Enemy e = view.Enemies[i];
			if (!e.Chasing)
				continue;
			Vector2 at = e.Position + e.Velocity * _planner.Horizon;
			if (at.DistanceTo(view.Position) - e.Radius > _keepIncoming * 2f)
				continue;
			if (_incomingCount == _incoming.Length)
			{
				System.Array.Resize(ref _incoming, _incoming.Length * 2);
				System.Array.Resize(ref _incomingRadius, _incomingRadius.Length * 2);
			}
			_incoming[_incomingCount] = at.ToArbiter();
			_incomingRadius[_incomingCount++] = e.Radius;
		}
	}

	// ───────────── Terms: each a value for one path, higher better, about -1 to 1 ─────────────

	/// <summary>The share of a path's steps with some material within its beam's reach.</summary>
	private float BeamTerm(int p)
	{
		int within = 0;
		for (int step = 0; step < _planner.Steps; step++)
		{
			NVector2 at = _planner.Point(p, step);
			for (int m = 0; m < _reachableCount; m++)
			{
				if (NVector2.DistanceSquared(at, _reachable[m]) <= _reachableRadius[m] * _reachableRadius[m])
				{
					within++;
					break;
				}
			}
		}
		return (float)within / _planner.Steps;
	}

	/// <summary>How much a path lowers how far enemies coming for it would be inside the distance it keeps them at,
	/// on average over them, as a share of the farthest it could go, so a crowd weighs no more than the
	/// harm of breaking through it would.</summary>
	private float IncomingTerm(int p)
	{
		NVector2 start = _planner.Start.Position, end = _planner.End(p);
		float before = 0f, after = 0f;
		for (int i = 0; i < _incomingCount; i++)
		{
			before += Mathf.Max(0f, _keepIncoming - (NVector2.Distance(start, _incoming[i]) - _incomingRadius[i]));
			after += Mathf.Max(0f, _keepIncoming - (NVector2.Distance(end, _incoming[i]) - _incomingRadius[i]));
		}
		return (before - after) / (_planner.MaxTravel * Mathf.Max(1, _incomingCount));
	}

	/// <summary>How much closer a path ends to a point than it starts, as a share of the farthest it could go.</summary>
	private float Progress(int p, NVector2 target) =>
		(NVector2.Distance(_planner.Start.Position, target) - NVector2.Distance(_planner.End(p), target)) / _planner.MaxTravel;

	/// <summary>Getting within holding distance of its material: how much a path closes the gap that's left, so a
	/// path that overshoots past it scores worse than one that stops beside it.</summary>
	private float HarvestTerm(int p)
	{
		float Gap(NVector2 at) => Mathf.Max(0f, NVector2.Distance(at, _harvestAt) - _harvestReach);
		return (Gap(_planner.Start.Position) - Gap(_planner.End(p))) / _planner.MaxTravel;
	}

	/// <summary>A cost for heading off at an angle to the way it is going: 0 straight on, -1 straight back.</summary>
	private float TurnTerm(int p)
	{
		NVector2 velocity = _planner.Start.Velocity;
		NVector2 moved = _planner.End(p) - _planner.Start.Position;
		if (velocity.LengthSquared() < 4f || moved.LengthSquared() < 0.01f)
			return 0f;
		return -(1f - NVector2.Dot(NVector2.Normalize(velocity), NVector2.Normalize(moved))) * 0.5f;
	}
}
