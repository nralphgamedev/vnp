using Godot;
using System.Collections.Generic;

/// <summary>
/// Flies a VNP in place of a player: it chooses a direction to move each moment, and picks from level-up
/// offers. How it sees and plans comes from a PilotDefinition (its skill level), what it wants from the skill level's
/// mind (pilots/mind/, Pilot.Mind.cs), and what it picks from a BuildDefinition.
///
/// It sees only what a player could: what is on screen (enemies, shots, material, and what its weapons declare), plus
/// its own health, drones and level. It never reads hidden information, such as when the next wave comes.
///
/// It flies any VNP it is given, and doesn't assume it is the player's or the only one. For now it only flies
/// the player's VNP in the scenario harness and batches; nothing in a normal fight uses it. Rival VNPs and
/// escort VNPs in the full game are meant to be flown by the same logic.
/// </summary>
public partial class Pilot : Node, IVnpController
{
	public PilotDefinition Skill { get; private set; }
	public BuildDefinition Build { get; private set; }

	public Vector2 Move { get; private set; }

#if TOOLS
	/// <summary>
	/// Why it moved as it did at its latest decision, in a line a person can read. A testing aid for the scenario
	/// harness's explain option, so it is editor-only, and written only while <see cref="Explaining"/> is on: building
	/// it at every decision was the pilot's largest garbage. Nothing in the game reads it.
	/// </summary>
	public string Reasoning { get; private set; } = "";

	/// <summary>Whether to write <see cref="Reasoning"/> at each decision. The harness turns it on for explain=.</summary>
	public bool Explaining { get; set; }
#endif

	/// <summary>How many decisions it has made, so a reader can tell when there is a new one.</summary>
	public int Decisions { get; private set; }

	private Fight _fight;
	private Vnp _vnp;
	private DroneSwarm _drones;
	private Vector2 _wanted;
	private float _decisionTimer;

	private readonly int[] _enemies = new int[512];

	// How quickly the pilot's "stick" moves to a new direction, in full turns of the stick a second, so its
	// movement is smooth rather than snapping between decisions.
	private const float StickSpeed = 6f;

	// Its choices draw from the fight's random numbers, so a seed plays the same every time.
	private sealed class GameRandom : Arbiter.IRandom
	{
		public float Value() => Rng.Value();
	}

	private static readonly GameRandom Random = new();

	/// <summary>Has a new pilot fly a VNP: it steers the VNP and is added to the fight to run each frame.</summary>
	public static Pilot Fly(Fight fight, Vnp vnp, DroneSwarm drones, PilotDefinition skill, BuildDefinition build)
	{
		if (skill.Mind == null)
			GD.PushError($"Pilot: skill level {skill.Id} has no mind (pilots/mind/); it can't fly.");
		var pilot = new Pilot
		{
			Name = $"Pilot_{skill.Id}_{build.Id}",
			Skill = skill,
			Build = build,
			_fight = fight,
			_vnp = vnp,
			_drones = drones,
			ProcessPriority = UpdateOrder.Pilots,
		};
		vnp.Controller = pilot;
		fight.AddChild(pilot);
		return pilot;
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (_vnp.IsDestroyed || Skill.Mind == null)
		{
			Move = Vector2.Zero;
			return;
		}

		_decisionTimer -= dt;
		if (_decisionTimer <= 0f)
		{
			DecideByMind();
			_decisionTimer = Skill.ReactionSeconds * Rng.Range(0.8f, 1.2f);
		}
		Move = Move.MoveToward(_wanted, StickSpeed * dt);
	}

	/// <summary>How far the farthest point on screen is from the VNP: the most it could see in any direction.
	/// What it actually sees is then narrowed to what is on screen.</summary>
	private float ScreenReach(Vector2 me)
	{
		CameraRig camera = _fight.Camera;
		return camera == null ? Skill.AwarenessRadius : Mathf.Max(5f, camera.FarthestOnScreen(me));
	}

	// ───────────── Choosing upgrades ─────────────

	// Upgrade picks are a choice on Arbiter's decision core (docs/dev/PILOT_SPEC.md): the offered upgrades are the
	// options, and the build's weights are three terms on them.
	private Arbiter.Decision _pick;
	private int _tLiking, _tOwned, _tNewWeapon;
	private IReadOnlyList<UpgradeDefinition> _offer;

	private void SetUpPicking()
	{
		_pick = new Arbiter.Decision("upgrade");
		// How much the build wants this upgrade: its own weight, or its category's. Weighted 1, since the build's
		// weights are already on the scale the other terms and the randomness use.
		_tLiking = _pick.AddTerm("liking", o => Liking(_offer[o]));
		// It improves something the VNP already has: an equipped weapon, or its drones' attack.
		_tOwned = _pick.AddTerm("owned", o => ImprovesOwned(_offer[o]) ? 1f : 0f);
		// It gives a new VNP Weapon or Drone Weapon.
		_tNewWeapon = _pick.AddTerm("new weapon",
			o => _offer[o].Effect is UpgradeEffect.EquipWeapon or UpgradeEffect.SwitchDroneWeapon ? 1f : 0f);
	}

	/// <summary>
	/// Picks from a level-up offer by the build's weights, with some randomness. Returns the index of the option to
	/// take, or -1 to reroll: when nothing scores well enough, a reroll is left, and it hasn't rerolled this offer yet.
	/// </summary>
	public int ChooseUpgrade(IReadOnlyList<UpgradeDefinition> options, int rerollsLeft, bool alreadyRerolled)
	{
		if (_pick == null)
			SetUpPicking();
		_offer = options;
		_pick.SetWeight(_tLiking, 1f);
		_pick.SetWeight(_tOwned, Build.FavourOwned);
		_pick.SetWeight(_tNewWeapon, Build.NewWeaponWeight);
		int best = _pick.Choose(options.Count, Build.Randomness + Skill.PickNoise, Random);
#if TOOLS
		if (Explaining)
			UpgradeReasoning = _pick.Explain(options.Count, o => options[o].Id);
#endif
		_offer = null;
		if (best >= 0 && rerollsLeft > 0 && !alreadyRerolled && Build.RerollBelow > 0f && _pick.TotalOf(best) < Build.RerollBelow)
			return -1;
		return best;
	}

#if TOOLS
	/// <summary>Why it picked as it did at its latest level-up offer, each option with the terms that scored it.
	/// Written only while <see cref="Explaining"/> is on; the harness prints it with explain=.</summary>
	public string UpgradeReasoning { get; private set; } = "";
#endif

	/// <summary>The build's weight for an upgrade: its own, if the build names it, or its category's.</summary>
	private float Liking(UpgradeDefinition upgrade) =>
		Build.UpgradeWeights.TryGetValue(upgrade.Id, out float own)
			? own
			: upgrade.Category switch
			{
				UpgradeCategory.VnpWeapon => Build.VnpWeaponWeight,
				UpgradeCategory.DroneWeapon => Build.DroneWeaponWeight,
				UpgradeCategory.Stats => Build.StatsWeight,
				_ => Build.DronesWeight,
			};

	/// <summary>Whether an upgrade improves something the VNP already has: an equipped weapon, or its drones.</summary>
	private bool ImprovesOwned(UpgradeDefinition upgrade) => upgrade.Effect switch
	{
		UpgradeEffect.ScaleWeaponStat or UpgradeEffect.AddWeaponStat or UpgradeEffect.UnlockWeaponFeature
			=> _fight.FindWeapon(upgrade.Weapon) != null,
		UpgradeEffect.ScaleStat or UpgradeEffect.AddStat
			=> upgrade.Stat is PlayerStat.DroneDamage or PlayerStat.DroneAttackRate or PlayerStat.DroneHealth && _drones.Count > 0,
		_ => false,
	};
}
