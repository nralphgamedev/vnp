using Godot;

/// <summary>
/// A pilot's skill level: how it sees, reacts and plans, and which mind (its wants, pilots/mind/) it flies with, when
/// it flies a VNP in place of a player. One file per level in res://pilots/skill_levels/; today there is one, ceiling,
/// the pilot tuned by the weight search (docs/dev/PILOT_ADDENDUM.md). Pilot.cs uses it.
/// </summary>
[GlobalClass]
public partial class PilotDefinition : Resource
{
	/// <summary>Stays the same if the name changes. Written in fight logs.</summary>
	[Export] public string Id;

	[Export] public string Name;

	/// <summary>Its wants: what it is trying to do and how much (pilots/mind/). Required.</summary>
	[Export] public MindDefinition Mind;

	/// <summary>Seconds between its decisions about where to move. Lower reacts faster. It is varied a little
	/// each time, so decisions don't fall in lockstep.</summary>
	[ExportGroup("Seeing and reacting")]
	[Export] public float ReactionSeconds;

	/// <summary>How far around the VNP it sees enemies, shots and material. It only ever sees what is on screen,
	/// as a player does, so a radius past the screen's corners (about 103 units away) means it sees everything a player
	/// would.</summary>
	[Export] public float AwarenessRadius;

	/// <summary>How much its movement wanders from what it wants, in degrees either side. A little makes it
	/// look less mechanical; a lot makes it sloppy.</summary>
	[Export] public float WanderDegrees;

	/// <summary>Seconds ahead each candidate path looks, predicting where it and the hazards will be.</summary>
	[ExportGroup("Planning")]
	[Export] public float LookAheadSeconds = 1f;

	/// <summary>Directions it tries, evenly round the circle, each at a few speeds, plus stopping.</summary>
	[Export] public int PathDirections = 16;

	/// <summary>The most hazards it keeps track of at once, nearest first, as a player can only watch so much. It
	/// also bounds the planner's cost in a big crowd. 0 for no limit.</summary>
	[Export] public int Attention = 64;

	/// <summary>Randomness added to every upgrade's score when it chooses, on top of its build's. Lower is more
	/// consistent.</summary>
	[ExportGroup("Choosing upgrades")]
	[Export] public float PickNoise;

	/// <summary>Seconds it looks at a level-up offer before choosing, so a watched fight can be followed. It
	/// costs a batch nothing, since the fight is paused meanwhile.</summary>
	[Export] public float UpgradeDecisionSeconds;
}
