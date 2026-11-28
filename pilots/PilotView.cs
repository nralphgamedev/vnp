using Godot;

/// <summary>
/// What a pilot perceives at one decision, gathered in one place: itself, the enemies, material and drones it can
/// see, the screen it sees within, and the hazards and zones declared to Arbiter. A mind (PilotMind) decides from
/// this alone, so the same code can decide from a recorded moment of a designer's fight as from the live fight
/// (the pilot rebuild, docs/dev/calibration/PILOT_REBUILD_PLAN.md).
///
/// Fair sight: it holds only what is on screen and within the pilot's awareness, as a player would see it. Its arrays
/// are reused from decision to decision, so filling it allocates nothing once they have grown.
/// </summary>
public sealed class PilotView
{
	public struct Enemy
	{
		public Vector2 Position, Velocity;
		public float Radius;
		/// <summary>Coming for something rather than idle, which a player sees: idle enemies are drawn darker.</summary>
		public bool Chasing;
		/// <summary>Drains and absorbs drones that touch it.</summary>
		public bool AbsorbsDrones;
		public int Id;
	}

	public struct Material
	{
		public Vector2 Position;
		public float Radius, Mass;
		public bool Asteroid;
		public int Id;
	}

	public struct Drone
	{
		public Vector2 Position;
		/// <summary>Attacking an enemy, as its shots, beam or charge show.</summary>
		public bool Attacking;
	}

	// ───────────── Itself ─────────────

	public double Time;
	public Vector2 Position, Velocity;
	public float Health, MaxHealth, MoveSpeed;
	public int Level, DroneCount, DroneCap;
	/// <summary>Mass a drone's beam draws a second, with Harvest rate upgrades.</summary>
	public float DroneHarvestRate;
	/// <summary>Fight experience from a unit of debris against a unit of asteroid, with Debris reward upgrades.</summary>
	public float DebrisValue = 1f;

	// ───────────── The game's rules it knows ─────────────

	public float Acceleration, Deceleration, HitRadius;
	public float BeamRange, DroneEngageRange, DroneFlockRadius, BaseDroneHarvestRate;

	// ───────────── What it sees ─────────────

	/// <summary>How far it sees: its awareness, within the screen's reach.</summary>
	public float Awareness;

	/// <summary>The steady view's corners on the plane, in order round it. It sees only inside them.</summary>
	public readonly Vector2[] Screen = new Vector2[4];

	public Enemy[] Enemies = new Enemy[256];
	public int EnemyCount;
	public Material[] Materials = new Material[512];
	public int MaterialCount;
	public Drone[] Drones = new Drone[128];
	public int DroneDotCount;

	/// <summary>The hazards enemies and shots declare, and the zones its weapons work in.</summary>
	public readonly Arbiter.Situation Situation = new();

	/// <summary>Its drones as a share of the cap: how much it can rely on them.</summary>
	public float DroneReliance => DroneCap > 0 ? Mathf.Clamp((float)DroneCount / DroneCap, 0f, 1f) : 0f;

	/// <summary>Whether a point is on screen: inside the four corners.</summary>
	public bool OnScreen(Vector2 point)
	{
		float side = 0f;
		for (int i = 0; i < 4; i++)
		{
			Vector2 a = Screen[i];
			Vector2 b = Screen[(i + 1) % 4];
			float cross = (b - a).Cross(point - a);
			if (side == 0f)
				side = Mathf.Sign(cross);
			else if (cross != 0f && Mathf.Sign(cross) != side)
				return false;
		}
		return true;
	}

	/// <summary>How far the farthest point on screen is from it: the most it could see in any direction.</summary>
	public float ScreenReach()
	{
		float farthest = 0f;
		foreach (Vector2 corner in Screen)
			farthest = Mathf.Max(farthest, corner.DistanceTo(Position));
		return farthest;
	}

	// ───────────── Filling it from the live fight ─────────────

	private readonly int[] _found = new int[2048];
	private System.Func<Vector2, bool> _onScreen;

	/// <summary>Fills the view from the live fight, as the pilot flying <paramref name="vnp"/> would see it now.</summary>
	public void Fill(Fight fight, Vnp vnp, DroneSwarm drones, float awarenessRadius, double time)
	{
		_onScreen ??= OnScreen;
		Time = time;
		Position = vnp.PlanePosition;
		Velocity = vnp.Velocity;
		Health = vnp.Health;
		MaxHealth = vnp.MaxHealth;
		MoveSpeed = vnp.MoveSpeed;
		Level = fight.Level;
		DroneCount = drones.Count;
		DroneCap = drones.Cap;
		DroneHarvestRate = drones.HarvestRate;
		DebrisValue = fight.DebrisExperience;

		Acceleration = Tuning.Vnp.Acceleration;
		Deceleration = Tuning.Vnp.Deceleration;
		HitRadius = Tuning.Vnp.HitRadius;
		BeamRange = fight.Harvestables.BeamRange;
		DroneEngageRange = Tuning.Drones.EngageRange;
		DroneFlockRadius = Tuning.Drones.FlockRadius;
		BaseDroneHarvestRate = Tuning.Harvesting.DroneRate;

		CameraRig camera = fight.Camera;
		for (int i = 0; i < 4; i++)
		{
			// Without a camera, a square of its awareness stands in for the screen.
			Vector2 corner = new((i == 1 || i == 2) ? 1f : -1f, i >= 2 ? 1f : -1f);
			Screen[i] = camera != null ? camera.SteadyCorner(i) : Position + corner * awarenessRadius;
		}
		Awareness = Mathf.Min(awarenessRadius, Mathf.Max(5f, ScreenReach()));

		EnemySwarm enemies = fight.Enemies;
		int count = enemies.CollectNear(Position, Awareness, _found);
		EnemyCount = 0;
		for (int c = 0; c < count; c++)
		{
			int e = _found[c];
			Vector2 p = enemies.PositionOf(e);
			if (!OnScreen(p))
				continue;
			if (EnemyCount == Enemies.Length)
				System.Array.Resize(ref Enemies, Enemies.Length * 2);
			Enemies[EnemyCount++] = new Enemy
			{
				Position = p, Velocity = enemies.VelocityOf(e), Radius = enemies.RadiusOf(e),
				Chasing = enemies.IsChasingOf(e), AbsorbsDrones = enemies.AbsorbsDronesOf(e), Id = enemies.IdOf(e),
			};
		}

		Harvestables harvestables = fight.Harvestables;
		count = harvestables.CollectNear(Position, Awareness, _found);
		MaterialCount = 0;
		for (int c = 0; c < count; c++)
		{
			int m = _found[c];
			Vector2 p = harvestables.PositionOf(m);
			if (!OnScreen(p))
				continue;
			if (MaterialCount == Materials.Length)
				System.Array.Resize(ref Materials, Materials.Length * 2);
			Materials[MaterialCount++] = new Material
			{
				Position = p, Radius = harvestables.RadiusOf(m), Mass = harvestables.MassOf(m),
				Asteroid = harvestables.IsAsteroidOf(m), Id = harvestables.IdOf(m),
			};
		}

		DroneDotCount = 0;
		for (int i = 0; i < drones.Count; i++)
		{
			if (DroneDotCount == Drones.Length)
				System.Array.Resize(ref Drones, Drones.Length * 2);
			Drones[DroneDotCount++] = new Drone { Position = drones.PositionOf(i), Attacking = drones.IsAttacking(i) };
		}

		Situation.Clear();
		enemies.DeclareThreats(Situation, Position, Awareness, _onScreen);
		fight.Projectiles.DeclareThreats(Situation, Position, Awareness, _onScreen);
		fight.FragileShots.DeclareThreats(Situation, Position, Awareness, _onScreen);
		for (int w = 0; w < fight.Weapons.Count; w++)
			fight.Weapons[w].DeclareZones(Situation, w);
	}
}
