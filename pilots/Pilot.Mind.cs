using Godot;

/// <summary>
/// The rebuilt pilot (docs/dev/calibration/PILOT_REBUILD_PLAN.md), flown when the skill level names a mind
/// (PilotDefinition.Mind); otherwise the planning pilot flies (Pilot.Planning.cs). Each decision fills its view from
/// the fight and lets the mind choose a path; the mind reads nothing else, so the replay can ask it the same from a
/// recorded moment. Upgrade picks are the same for both.
/// </summary>
public partial class Pilot
{
	private PilotMind _mind;
	private PilotView _view;
	private readonly Arbiter.Situation _declared = new();

	/// <summary>The view the rebuilt pilot decided from last, for tools that read it.</summary>
	public PilotView View => _view;

	/// <summary>The path the rebuilt pilot chose at its latest decision, or -1.</summary>
	public int ChosenPath { get; private set; } = -1;

	public bool FliesMind => Skill.Mind != null;

#if RECORDING
	/// <summary>Raised as the rebuilt pilot decides, after choosing and before its stick moves, so a whole-fight
	/// recording can take the moment it decided from, with its pick, for checking the replay against.</summary>
	public event System.Action<Pilot> MindDecided;

	/// <summary>The stick of the path it chose at its latest decision, before any wander.</summary>
	public Vector2 PickedControl { get; private set; }
#endif

	private void DecideByMind()
	{
		_mind ??= new PilotMind();
		_view ??= new PilotView();
		Vector2 me = _vnp.PlanePosition;
		float awareness = Mathf.Min(Skill.AwarenessRadius, ScreenReach(me));
		ViewFromFight.Fill(_view, _fight, _vnp, _drones, Move, awareness, _enemies, _declared);
		int best = _mind.Decide(_view, Skill.Mind, PlanningOf(Skill));
		ChosenPath = best;
		Vector2 control = best >= 0 ? _mind.Planner.Control(best).ToGodot() : Vector2.Zero;
#if RECORDING
		PickedControl = control;
		MindDecided?.Invoke(this);
#endif
		if (Skill.WanderDegrees > 0f && control.LengthSquared() > 0.0001f)
		{
			float wander = Mathf.DegToRad(Skill.WanderDegrees);
			control = control.Rotated(Rng.Range(-wander, wander));
		}
		_wanted = control.LimitLength(1f);
		Decisions++;
#if TOOLS
		if (Explaining)
			Reasoning = "MIND " + _mind.Explain();
#endif
	}

	/// <summary>How a skill level plans, with the game's tuning for the VNP and its drones.</summary>
	public static PilotMind.Planning PlanningOf(PilotDefinition skill) => new()
	{
		LookAheadSeconds = skill.LookAheadSeconds,
		Directions = skill.PathDirections,
		Attention = skill.Attention,
		Acceleration = Tuning.Vnp.Acceleration,
		Deceleration = Tuning.Vnp.Deceleration,
		ControlRate = StickSpeed,
		HitRadius = Tuning.Vnp.HitRadius,
		AllyRadius = Tuning.Drones.FlockRadius * 1.5f,
		DroneReach = Tuning.Drones.EngageRange,
	};
}
