using System.Collections.Generic;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// Everything the rebuilt pilot reads at one decision, and nothing else (docs/dev/calibration/PILOT_REBUILD_PLAN.md).
/// It is filled afresh at each decision, from the live fight (ViewFromFight) or, for the replay, from a recorded
/// moment, so one mind decides from either and its choice can be set beside the designer's. So it holds only what a
/// whole-fight recording carries, and what counts as seen is decided here, by one rule for both: a thing is seen when
/// its position is on screen, by the steady view's four corners, and within the pilot's awareness. A hazard counts
/// by its area's position, which is where its source is (an enemy, a shot).
/// Plain .NET types, as Arbiter's, so a recorded moment needs no Godot objects to rebuild it.
/// </summary>
public sealed class PilotView
{
	public struct Enemy
	{
		public int Id;
		public NVector2 Position, Velocity;
		public float Radius;
		/// <summary>Coming for the VNP rather than idle; a player sees idle enemies drawn darker.</summary>
		public bool Chasing;
		public bool AbsorbsDrones, DamagesByTouch;
	}

	public struct Material
	{
		public int Id;
		public NVector2 Position;
		public float Radius, Mass;
		public bool IsAsteroid;
	}

	// The VNP itself.
	public NVector2 Position, Velocity;
	/// <summary>Where its stick is now, which the paths start from.</summary>
	public NVector2 Control;
	public float Health, MaxHealth, MoveSpeed;
	public int Level;
	/// <summary>Fight time, in seconds, for how long ago it saw remembered material.</summary>
	public float Time;

	// Its drones.
	public int Drones, DroneCap;
	public float HarvestRate;

	/// <summary>A unit of debris's mass against an asteroid's, as Debris reward upgrades raise it.</summary>
	public float DebrisValue = 1f;
	public float BeamRange;

	/// <summary>How far it sees, at most: its awareness, or the farthest point on screen if nearer.</summary>
	public float Awareness;

	/// <summary>The hazards and zones it sees.</summary>
	public readonly Arbiter.Situation Threats = new();
	public readonly List<Enemy> Enemies = new();
	public readonly List<Material> Materials = new();
	public readonly List<NVector2> DronePositions = new();
	/// <summary>For each of DronePositions, whether that drone is attacking an enemy.</summary>
	public readonly List<bool> DroneFighting = new();

	private readonly NVector2[] _corners = new NVector2[4];
	private bool _hasScreen;

	/// <summary>Empties it for a new decision.</summary>
	public void Clear()
	{
		Threats.Clear();
		Enemies.Clear();
		Materials.Clear();
		DronePositions.Clear();
		DroneFighting.Clear();
		_hasScreen = false;
	}

	/// <summary>The steady view's four corners on the plane, in order round it. Without them, everything within its
	/// awareness is seen.</summary>
	public void SetScreen(NVector2 a, NVector2 b, NVector2 c, NVector2 d)
	{
		_corners[0] = a;
		_corners[1] = b;
		_corners[2] = c;
		_corners[3] = d;
		_hasScreen = true;
	}

	/// <summary>How far the farthest corner of the screen is from a point: the most it could see from there.</summary>
	public float FarthestOnScreen(NVector2 from)
	{
		float farthest = 0f;
		foreach (NVector2 corner in _corners)
			farthest = System.Math.Max(farthest, NVector2.Distance(corner, from));
		return farthest;
	}

	/// <summary>Whether a point is on screen and within its awareness. The same test as CameraRig.IsOnScreen.</summary>
	public bool Sees(NVector2 point)
	{
		if (NVector2.DistanceSquared(point, Position) > Awareness * Awareness)
			return false;
		if (!_hasScreen)
			return true;
		float side = 0f;
		for (int i = 0; i < 4; i++)
		{
			NVector2 a = _corners[i];
			NVector2 b = _corners[(i + 1) % 4];
			NVector2 edge = b - a, toPoint = point - a;
			float cross = edge.X * toPoint.Y - edge.Y * toPoint.X;
			if (side == 0f)
				side = System.MathF.Sign(cross);
			else if (cross != 0f && System.MathF.Sign(cross) != side)
				return false;
		}
		return true;
	}

	/// <summary>A hazard's position for seeing it: where its area is, unless it is out of sight, in which case
	/// nothing. Hazards a source declares are seen when the source is.</summary>
	public void Add(in Arbiter.Hazard hazard)
	{
		if (Sees(hazard.Area.Position))
			Threats.Add(hazard);
	}

	/// <summary>Its own weapons' zones, which it always knows.</summary>
	public void Add(in Arbiter.Zone zone) => Threats.Add(zone);

	public void Add(in Enemy enemy)
	{
		if (Sees(enemy.Position))
			Enemies.Add(enemy);
	}

	public void Add(in Material material)
	{
		if (Sees(material.Position))
			Materials.Add(material);
	}

	/// <summary>Its drones, within its awareness (a recording keeps only those near the VNP).</summary>
	public void AddDrone(NVector2 position, bool fighting)
	{
		if (NVector2.DistanceSquared(position, Position) > Awareness * Awareness)
			return;
		DronePositions.Add(position);
		DroneFighting.Add(fighting);
	}
}
