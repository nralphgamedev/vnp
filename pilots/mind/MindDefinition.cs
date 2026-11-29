using Godot;

/// <summary>
/// The rebuilt pilot's wants: a weight for each, and a shape value only where a behaviour test needs one
/// (docs/dev/calibration/PILOT_REBUILD_PLAN.md). Every want is always on, scaled by continuous judgements rather
/// than switched on and off. A skill level flies the rebuilt pilot when it names one of these (PilotDefinition.Mind);
/// how it sees and plans (reaction, awareness, look-ahead, paths, attention) stays in the skill level.
/// Files sit beside the code in res://pilots/mind/.
/// </summary>
[GlobalClass]
public partial class MindDefinition : Resource
{
	/// <summary>Stays the same if the name changes.</summary>
	[Export] public string Id;

	/// <summary>How much it minds harm a path would take, as a share of its health now, so the same hit matters
	/// more at low health.</summary>
	[ExportGroup("Weights")]
	[Export] public float HarmWeight = 10f;

	/// <summary>How much it minds coming close to hazards that hurt it, such as a contact enemy's body, a Lancer's
	/// line or a shot: up to 1 a hazard, at its edge, falling to nothing at HazardClearance.</summary>
	[Export] public float HazardWeight = 2f;

	/// <summary>How much it minds its drones riding into hazards that hurt them, such as a drone eater's reach,
	/// scaled by how much it relies on them (their share of the cap).</summary>
	[Export] public float DroneDangerWeight = 1f;

	/// <summary>How strongly it closes on the material it would harvest, per full-speed look-ahead of progress.</summary>
	[Export] public float HarvestWeight = 1f;

	/// <summary>How strongly it keeps enemies coming for it out at its drones' reach (KeepAwayReach), so the drones
	/// meet them before the VNP does. Behaviour tests (pending): meets a wave from one side; gets out of a pincer.</summary>
	[Export] public float KeepAwayWeight;

	/// <summary>How much it wants to keep moving rather than park: a path's travel, as a share of the farthest it could
	/// go, scaled by how much what comes for it presses (MovingReach). The designer parks to harvest when nothing is
	/// near and moves at full speed nearly all the time once anything comes within about 20 units. Behaviour tests
	/// (pending): meets a wave from one side; gets out of a pincer.</summary>
	[Export] public float MovingWeight;

	/// <summary>How strongly it stays within WithDronesReach of its drones' middle, so moving doesn't outrun them.</summary>
	[Export] public float WithDronesWeight;

	/// <summary>How much it minds turning sharply or reversing, so it carries its speed through turns rather than
	/// flicking from one way to another.</summary>
	[Export] public float TurnWeight;

	/// <summary>How much harder harvesting pulls with no drones than at the cap: its pull is multiplied by 1 + this times
	/// the share of the drone cap it is missing. The designer harvests twice as much of the time as the pilot when down
	/// to a few drones, and rebuilds fast. Behaviour test (pending): rebuilds its drones.</summary>
	[Export] public float RebuildPull;

	/// <summary>Keeping away again, scaled by the share of its drones it is missing: with few drones it avoids fights it
	/// can't afford while it rebuilds, so harvesting can pull harder without flying into enemies.</summary>
	[Export] public float KeepAwayWhenLow;

	/// <summary>Harvesting on the move: how much it wants a path to stay within beam reach of material, as the share of
	/// the path's steps spent there, pulling harder with fewer drones as harvesting does (RebuildPull). With nothing
	/// pressing, every path within reach ties and it parks; with moving or keeping away, it moves among the material
	/// rather than leaving it. With 3 drones or fewer, the designer is at full speed nearly all the time with enemies
	/// within 20, and harvesting most of it.</summary>
	[Export] public float InReachWeight;

	/// <summary>Exploring: with no material in view, how strongly it goes on to find some, along the way it is moving or,
	/// when nearly still, out from the gateway, rather than sitting idle. With nothing within 48, the designer is at full
	/// speed half the time or more. Behaviour test: finds material out of sight.</summary>
	[Export] public float ExploreWeight;

	/// <summary>How much the material around a rock, within ClusterReach of it, adds to its worth when choosing what to
	/// harvest, as a share of that material's own worth: its drones harvest a field beside it, so a field is worth
	/// more than a lone rock (the first pilot's ClusterWeight, from watching the designer; on Dense the designer earns
	/// about twice the pilot's experience a second of harvesting). Behaviour test: heads for a field.</summary>
	[Export] public float ClusterWeight;

	/// <summary>Whether it predicts enemies coming for it as closing on where it will be along each path, at their
	/// speed, rather than keeping their course: a goo turns after the VNP, so a path circling a rock with one
	/// behind it is less safe than its straight course says.</summary>
	[Export] public bool PredictChasers;

	/// <summary>How far from a hazard's edge it starts minding it.</summary>
	[ExportGroup("Shapes")]
	[Export] public float HazardClearance = 5f;

	/// <summary>Material's pull is its worth's square root over its distance plus this: lower makes the nearest
	/// rock win more often, higher lets a rich rock farther off win. Behaviour test: harvests the best material.</summary>
	[Export] public float HarvestNearness = 10f;

	/// <summary>How far into the beam's reach it closes before it counts as there, as a share of the reach, so
	/// drifting a little doesn't break the beam.</summary>
	[Export(PropertyHint.Range, "0.1,1,0.01")] public float HoldWithinBeam = 0.6f;

	/// <summary>How far it keeps enemies coming for it, edge to edge, as a share of the drones' engage range
	/// (EngageRange in tuning/drones.tres): far enough that its drones, riding round it, meet them first.</summary>
	[Export(PropertyHint.Range, "0.1,1.5,0.01")] public float KeepAwayReach = 0.6f;

	/// <summary>How far from its drones' middle it lets itself get, as a share of the drones' engage range.</summary>
	[Export(PropertyHint.Range, "0.1,1.5,0.01")] public float WithDronesReach = 0.4f;

	/// <summary>How far off, from the VNP to its edge, the nearest enemy coming for it starts to press it to keep moving,
	/// as a share of the drones' engage range: pressure is 1 at its touch and falls evenly to nothing here.</summary>
	[Export(PropertyHint.Range, "0.1,4,0.01")] public float MovingReach = 2f;

	/// <summary>How far from its path it counts hazards to its drones, as a share of the drones' engage range
	/// (EngageRange in tuning/drones.tres), since they go out that far to fight; 0 counts only the ring they ride in
	/// (FlockRadius × 1.5). Drones charge into a drone eater's group anywhere within their engage range.</summary>
	[Export(PropertyHint.Range, "0,1.5,0.01")] public float DroneDangerReach;

	/// <summary>How near another piece of material must be to a rock to count as its field, as a share of the drones'
	/// engage range.</summary>
	[Export(PropertyHint.Range, "0.1,1.5,0.01")] public float ClusterReach = 0.75f;
}
