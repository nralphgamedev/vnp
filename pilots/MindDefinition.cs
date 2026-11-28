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

	/// <summary>How much it wants paths that keep its harvest beam on material as it goes, as the share of the
	/// path within beam reach of any, so it harvests on the move through a field rather than parking at one rock,
	/// as the designer does.</summary>
	[Export] public float BeamWeight = 1f;

	/// <summary>How much it minds enemies coming for it getting closer than KeepIncomingDistance, by where they
	/// will be, so its drones meet only the front of a group: the designer keeps 2 or 3 within their drones' reach
	/// as a wave comes in.</summary>
	[ExportGroup("Keeping what comes at drone reach")]
	[Export] public float IncomingWeight = 2f;

	/// <summary>How far from their edge it keeps enemies coming for it. 0 is the drones' engage range.</summary>
	[Export] public float KeepIncomingDistance;

	/// <summary>How much it wants to keep up speed: the designer moves at full speed about 90% of a fight.</summary>
	[Export] public float MoveWeight = 2f;

	/// <summary>How much it wants to withdraw, away from what comes for it, once that is more than it can afford:
	/// the want grows from nothing as the threat passes what it can afford to twice that, and material's danger
	/// counts for as much more in where it goes, so it drags its drones toward material that looks safer, as the
	/// designer does when a fight becomes untenable. Below what it can afford, it stays and fights.</summary>
	[ExportGroup("Withdrawing")]
	[Export] public float WithdrawWeight = 2f;

	/// <summary>The threat it can afford with no drones at level 1. Threat is each enemy coming for it within twice
	/// the drones' engage range, more the closer (one at its edge counts fully), drone eaters counting more.</summary>
	[Export] public float AffordableThreat = 1f;

	/// <summary>How much each drone adds to what it can afford, as a share of AffordableThreat.</summary>
	[Export] public float StrengthPerDrone = 0.14f;

	/// <summary>How much each level past the first adds to what it can afford, as a share of AffordableThreat: its
	/// weapons and upgrades.</summary>
	[Export] public float StrengthPerLevel = 1f;

	/// <summary>How many times an enemy that absorbs drones counts in the threat.</summary>
	[Export] public float DroneEaterThreat = 3f;

	/// <summary>How fast the threat it feels can fall, a second, so it doesn't stop withdrawing the moment a wave
	/// is a little farther off, as the old pilot learned. It rises at once.</summary>
	[Export] public float PressureFall = 0.3f;

	/// <summary>How far it keeps what comes for it when withdrawing fully: the distance kept grows from the drones'
	/// engage range to this as it withdraws, so its drones, which engage only near it, come away too.</summary>
	[Export] public float WithdrawDistance = 45f;

	/// <summary>With no material in sight, how much it wants to head on to find some.</summary>
	[ExportGroup("Moving")]
	[Export] public float ExploreWeight = 1f;

	/// <summary>How much it minds turning sharply or reversing, against flicking from one way to another.</summary>
	[Export] public float TurnCost = 0.2f;
}
