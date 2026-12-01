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

	/// <summary>How strongly it stays within WithDronesReach of its drones' middle, so it doesn't draw away from them.</summary>
	[Export] public float WithDronesWeight;

	/// <summary>Whether staying with its drones means its fighting drones (three or more), so it doesn't leave them
	/// fighting a pack that then lives on to chase it, rather than the middle of them all.</summary>
	[Export] public bool WithFightingDrones;

	/// <summary>How much harder harvesting pulls with no drones than at the cap: its pull is multiplied by 1 + this times
	/// the share of the drone cap it is missing. The designer harvests twice as much of the time as the pilot when down
	/// to a few drones, and rebuilds fast. Behaviour test: rebuilds its drones.</summary>
	[Export] public float RebuildPull;

	/// <summary>Harvesting on the move: how much it wants a path to stay within beam reach of material, as the share of
	/// the path's steps spent there, pulling harder with fewer drones as harvesting does (RebuildPull). With nothing
	/// pressing, every path within reach ties and it parks; withdrawing, it moves among the material rather than
	/// leaving it. With 3 drones or fewer, the designer is at full speed nearly all the time with enemies
	/// within 20, and harvesting most of it.</summary>
	[Export] public float InReachWeight;

	/// <summary>The share of its health at and below which harvesting on the move counts for nothing, rising evenly to
	/// full at full health: lingering by rocks while hurt costs touches (the low-health rebuild test: 70 of 100
	/// untouched with it counted by health alone, 81 without it).</summary>
	[Export(PropertyHint.Range, "0,0.99,0.01")] public float InReachBelowHealth;

	/// <summary>Exploring: with no material in view, how strongly it goes on to find some, along the way it is moving or,
	/// when nearly still, out from the gateway, rather than sitting idle. With nothing within 48, the designer is at full
	/// speed half the time or more. Behaviour test: finds material out of sight.</summary>
	[Export] public float ExploreWeight;

	/// <summary>How much the material around a rock, within ClusterReach of it, adds to its worth when choosing what to
	/// harvest, as a share of that material's own worth: its drones harvest a field beside it, so a field is worth
	/// more than a lone rock (the first pilot's ClusterWeight, from watching the designer; on Dense the designer earns
	/// about twice the pilot's experience a second of harvesting). Behaviour test: heads for a field.</summary>
	[Export] public float ClusterWeight;

	/// <summary>How much material within IdleClearance of an idle enemy is worth when choosing what to harvest, as a
	/// share: harvesting it would wake them. 1 counts it fully.</summary>
	[Export(PropertyHint.Range, "0,1,0.01")] public float NearIdleWorth = 1f;

	/// <summary>While outnumbered by what chases it, how much material on the chasers' side is worth when choosing what
	/// to harvest, as a share; 1 counts it fully. With the pack between it and its target, it withdrew from the pack
	/// and turned back to the target in turn, never reaching it (Dense seed 91 at 1:20, kiting close); the designer
	/// harvests on the side the pack isn't, with it trailing behind.</summary>
	[Export(PropertyHint.Range, "0,1,0.01")] public float ChaserSideWorth = 1f;

	/// <summary>How much more its current harvest target's pull counts, as a factor (1: chosen afresh each decision). With
	/// about 20 pieces in view it switched target five times in 8 s and turned back and forth instead of going through a
	/// gap to a debris field (Pincer seed 148 at 2:32). Danger terms stay on whatever the target.</summary>
	[Export] public float TargetStick = 1f;

	/// <summary>Whether staying with its fighting drones stops counting while a drone-absorbing enemy is within engage reach
	/// of their middle: it stayed beside drones fighting a Devourer, which absorbs them (seed 148 at 2:32, 6 drones to 4).</summary>
	[Export] public bool LeaveAbsorberFights;

	/// <summary>Remembering material: it keeps every piece it has seen, with no time limit, forgets one only when it can
	/// see the spot and the piece is gone, and remembered pieces compete by the same pull as what is in view. Running from a
	/// pack carried a debris field out of sight in about 3 s and it never went back (Pincer seed 148 at 3:10); the
	/// rebuild's memory, used only with nothing in view, made no difference, since a stray piece in sight hid the field.
	/// Behaviour test: goes back to a field it saw.</summary>
	[Export] public bool RememberMaterial;

	/// <summary>How much remembered material's pull counts against what is in view, as a share: it may be gone (goos absorb
	/// debris) or far. At 1, memory cost about 1,600 experience by 5:00 on both plans.</summary>
	[Export(PropertyHint.Range, "0,1,0.01")] public float RememberedWorth = 1f;

	/// <summary>How long it remembers a piece after last seeing it, in seconds (the designer: a minute).</summary>
	[Export] public float RememberSeconds = 60f;

	/// <summary>How far off remembered material still pulls, in units: its pull falls evenly to nothing here.</summary>
	[Export] public float RememberReach = 150f;

	/// <summary>Withdrawing when outnumbered: how strongly it moves away from the middle of what chases it, scaled by
	/// how far its chasers (within WithdrawReach) outnumber its drones (ChasersPerDrone each), over WithdrawRamp. On
	/// Dense, its early deaths start with 14 chasers near it in the first 15 s and its drones gone by 0:30, then a
	/// horde of 30 or more; in fights it lives through, chasers stay about 10 against 10-14 drones. Behaviour test:
	/// escapes a horde.</summary>
	[Export] public float WithdrawWeight;

	/// <summary>Whether withdrawing is scaled by the share of its health it has lost too, so at full health it stands
	/// and fights a wave (on Pincer, withdrawing from every wave cost harvesting and drones), and backs off from a
	/// horde as it is worn down (its early deaths on Dense come with health falling all along).</summary>
	[Export] public bool WithdrawWhenHurt;

	/// <summary>How many chasers it can face with its weapons alone before it counts as outnumbered, so with few drones
	/// it still rebuilds near a few chasers rather than backing off from every one.</summary>
	[Export] public float ChasersAlone;

	/// <summary>How many chasers each of its drones can meet before it counts as outnumbered.</summary>
	[Export] public float ChasersPerDrone = 1f;

	/// <summary>Withdrawing enough: a path that gets away at this share of full speed or more counts as fully withdrawing,
	/// so among the paths that keep the pack off, harvesting chooses, and it can curve back round to material instead of
	/// fleeing straight; 0 counts straight away best, as before. Pincer seed 148 at 1:58: it remembered material behind
	/// the pack, but a sideways path scored nothing for withdrawing, so it never looped back. Behaviour test: loops back
	/// to a field.</summary>
	[Export(PropertyHint.Range, "0,1,0.01")] public float WithdrawEnough;

	/// <summary>How many chasers beyond what its drones can meet make it withdraw fully.</summary>
	[Export] public float WithdrawRamp = 10f;

	/// <summary>Withdrawing past material: the way it withdraws is chosen among WithdrawHeadings ways, none toward what
	/// chases it, by how directly each gets away plus this times the share of a WithdrawLine-long line that way within
	/// beam reach of material worth harvesting. 0 withdraws straight away, as before. The designer drags their drones
	/// along material while chased: with 3 drones or fewer, material is within their beam's reach 52-57% of the time,
	/// the pilot's 20-25% (pilot goals stage 1). Behaviour test: kites past material.</summary>
	[Export] public float WithdrawPastMaterial;

	/// <summary>How far from a hazard's edge it starts minding it.</summary>
	[ExportGroup("Shapes")]
	[Export] public float HazardClearance = 5f;

	/// <summary>Material's pull is its worth's square root over its distance plus this: lower makes the nearest
	/// rock win more often, higher lets a rich rock farther off win. Behaviour test: harvests the best material.</summary>
	[Export] public float HarvestNearness = 10f;

	/// <summary>How far into the beam's reach it closes before it counts as there, as a share of the reach, so
	/// drifting a little doesn't break the beam.</summary>
	[Export(PropertyHint.Range, "0.1,1,0.01")] public float HoldWithinBeam = 0.6f;

	/// <summary>How far from its drones' middle it lets itself get, as a share of the drones' engage range.</summary>
	[Export(PropertyHint.Range, "0.1,1.5,0.01")] public float WithDronesReach = 0.4f;

	/// <summary>How near another piece of material must be to a rock to count as its field, as a share of the drones'
	/// engage range.</summary>
	[Export(PropertyHint.Range, "0.1,1.5,0.01")] public float ClusterReach = 0.75f;

	/// <summary>How near an idle enemy it lets itself come, edge to edge, as a share of the drones' engage range: beyond
	/// a basic goo's aggro range (24), and far enough that its drones, out to their engage range, don't go for it.</summary>
	[Export(PropertyHint.Range, "0,3,0.01")] public float IdleClearance = 1.5f;

	/// <summary>How near, edge to edge, chasers count toward being outnumbered, as a share of the drones' engage range.</summary>
	[Export(PropertyHint.Range, "0,4,0.01")] public float WithdrawReach = 2.4f;

	/// <summary>Withdrawing only while the nearest chaser's edge is within this, in units, fading to nothing over
	/// WithdrawFade beyond it; 0 withdraws whatever their distance. A pack that keeps pace at about 30 kept it running for
	/// the second half of sparse Pincer fights, away from the debris it needed (seed 148 at 3:10); the designer harvests
	/// with chasers at 10-20. Behaviour test: harvests behind a pack.</summary>
	[Export] public float WithdrawWithin;

	/// <summary>How far beyond WithdrawWithin withdrawing fades out, in units.</summary>
	[Export] public float WithdrawFade = 5f;

	/// <summary>How far ahead each way to withdraw is judged for material, in units (WithdrawPastMaterial).</summary>
	[Export] public float WithdrawLine = 25f;

	/// <summary>How many ways to withdraw it weighs (WithdrawPastMaterial).</summary>
	[Export] public int WithdrawHeadings = 16;
}
