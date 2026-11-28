using Godot;

/// <summary>
/// What a rebuilt pilot wants, as weights on always-on wants, for PilotMind. A skill level (PilotDefinition) that
/// names one flies with it; one that doesn't keeps the old judgements. How well a pilot perceives (reaction,
/// awareness, noticing, look-ahead, paths, attention, wander) stays in its skill level.
///
/// Built one tested behaviour at a time (docs/dev/calibration/PILOT_REBUILD_PLAN.md): every want here is always
/// on, scaled by continuous judgements rather than switched on and off, and each was kept only once its behaviour
/// tests passed.
/// </summary>
[GlobalClass]
public partial class MindDefinition : Resource
{
	/// <summary>Stays the same if the name changes.</summary>
	[Export] public string Id;

	/// <summary>How much it minds the harm a path would bring it, as a share of its health.</summary>
	[ExportGroup("Keeping safe")]
	[Export] public float HarmWeight = 10f;

	/// <summary>How much it minds coming within KeepClearDistance of a hazard, even one that wouldn't land.</summary>
	[Export] public float CloseWeight = 2f;

	/// <summary>How near a hazard counts as close.</summary>
	[Export] public float KeepClearDistance = 5f;

	/// <summary>How much it minds its drones flying near hazards that hurt them, scaled by how much it relies on
	/// its drones.</summary>
	[Export] public float DroneDangerWeight = 1f;

	/// <summary>How much it wants to reach the best material it sees, until its beam reaches it.</summary>
	[ExportGroup("Harvesting")]
	[Export] public float HarvestWeight = 1f;

	/// <summary>How much the asteroids around a piece of material add to its worth, as a share of their worth, so it
	/// goes for clusters it can harvest one after another rather than lone rocks with travel between. Debris around
	/// it doesn't count yet: counting it drew the old pilot into fights.</summary>
	[Export] public float ClusterWeight = 0.5f;

	/// <summary>How far around a piece of material counts as its cluster.</summary>
	[Export] public float ClusterRadius = 15f;

	/// <summary>How much more it values the material it is already going for, so it doesn't dither between two.</summary>
	[Export] public float KeepTargetBonus = 1.5f;

	/// <summary>How distance discounts material: its worth's square root over (distance to its edge + this), so
	/// near material beats far, but not by so much that a pebble beside it beats a rich rock a little farther.</summary>
	[Export] public float MaterialDistanceOffset = 10f;

	/// <summary>How far inside its beam's reach it wants material before it holds there, as a share of the reach,
	/// so the beam doesn't slip off as it settles.</summary>
	[Export] public float HoldWithinBeam = 0.6f;

	/// <summary>With no material in sight, how much it wants to head on to find some.</summary>
	[ExportGroup("Moving")]
	[Export] public float ExploreWeight = 1f;

	/// <summary>How much it minds turning sharply or reversing, against flicking from one way to another.</summary>
	[Export] public float TurnCost = 0.2f;
}
