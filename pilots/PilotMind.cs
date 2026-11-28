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
/// - harvesting: going for the best material it sees until its beam reaches it, or heading on to find some.
/// </summary>
public sealed class PilotMind
{
	private readonly MindDefinition _mind;
	private readonly PilotDefinition _skill;
	private readonly Arbiter.IRandom _random;
	private readonly Arbiter.PathPlanner _planner = new();
	private readonly Arbiter.Decision _move = new("move");
	private readonly int _tHarm, _tClose, _tDrones, _tHarvest, _tExplore, _tTurn;

	// What the terms aim at this decision.
	private int _targetId;
	private NVector2 _harvestAt;
	private float _harvestReach;
	private NVector2 _exploreAt;
	private readonly Vector2 _exploreHeading;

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

		bool harvesting = PickMaterial(view);
		if (!harvesting)
			_exploreAt = (view.Position + _exploreHeading * view.MoveSpeed * _planner.Horizon * 2f).ToArbiter();
		Goal = harvesting ? "harvesting" : "exploring";

		_move.SetWeight(_tHarm, _mind.HarmWeight);
		_move.SetWeight(_tClose, _mind.CloseWeight);
		_move.SetWeight(_tDrones, _mind.DroneDangerWeight * view.DroneReliance);
		_move.SetWeight(_tHarvest, harvesting ? _mind.HarvestWeight : 0f);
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
	public string Explain() => $"MIND {Goal} | paths: {_move.Explain(3, _planner.Describe)}";
#endif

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

	// ───────────── Terms: each a value for one path, higher better, about -1 to 1 ─────────────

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
