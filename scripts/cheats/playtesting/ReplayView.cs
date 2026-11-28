#if TOOLS
using System.Text.Json;
using Godot;

/// <summary>
/// Fills a PilotView from one picture of a whole-fight recording (ReviewRecorder), so a pilot's mind can be asked
/// what it would have done at that moment of a designer's fight (Replay, docs/dev/calibration/PILOT_REBUILD_PLAN.md).
///
/// Recordings from 2026-11-28 on carry everything the view needs. Older ones lack a few things, which are
/// estimated and counted in <see cref="Estimated"/>: which enemies were chasing (from whether they moved toward
/// the VNP), material's mass (from its size) and ID (from its position), the VNP's maximum health and move speed
/// (the most seen in the recording), the drone cap, and the screen (a square of the old strip view's reach).
/// Editor-only testing tool.
/// </summary>
public static class ReplayView
{
	/// <summary>How far older recordings reached around the VNP: the strip view's 64 units, times 0.75.</summary>
	public const float OldReach = 48f;

	/// <summary>What a whole recording says that one picture of an older one doesn't.</summary>
	public struct Fallbacks
	{
		public float MaxHealth, MoveSpeed;
		public int DroneCap;
	}

	/// <summary>A whole number from a recording, which may have written it as 3 or as 3.0.</summary>
	private static int Int(this JsonElement e) => (int)System.Math.Round(e.GetDouble());

	/// <summary>Whether the latest picture filled needed estimates.</summary>
	public static bool Estimated { get; private set; }

	/// <summary>What an older recording's pictures can't say, taken from the whole recording.</summary>
	public static Fallbacks FallbacksFor(JsonElement frames)
	{
		var f = new Fallbacks { DroneCap = Tuning.Drones.Cap };
		foreach (JsonElement frame in frames.EnumerateArray())
		{
			JsonElement v = frame.GetProperty("vnp");
			f.MoveSpeed = Mathf.Max(f.MoveSpeed, new Vector2(v[2].GetSingle(), v[3].GetSingle()).Length());
			f.MaxHealth = Mathf.Max(f.MaxHealth, frame.GetProperty("health").GetSingle());
			f.DroneCap = Mathf.Max(f.DroneCap, frame.GetProperty("drones").Int());
		}
		if (f.MaxHealth <= 0f)
			f.MaxHealth = Tuning.Vnp.MaxHealth;
		if (f.MoveSpeed <= 0f)
			f.MoveSpeed = Tuning.Vnp.MoveSpeed;
		return f;
	}

	/// <summary>Fills <paramref name="view"/> from one recorded picture, as the pilot with this awareness would
	/// have seen it.</summary>
	public static void Fill(PilotView view, JsonElement frame, float awarenessRadius, in Fallbacks fallbacks)
	{
		bool estimated = false;
		view.Time = frame.GetProperty("time").GetDouble();
		JsonElement vnp = frame.GetProperty("vnp");
		view.Position = new Vector2(vnp[0].GetSingle(), vnp[1].GetSingle());
		view.Velocity = new Vector2(vnp[2].GetSingle(), vnp[3].GetSingle());
		view.Health = frame.GetProperty("health").GetSingle();
		view.DroneCount = frame.GetProperty("drones").Int();
		view.Level = frame.GetProperty("level").Int();

		if (frame.TryGetProperty("self", out JsonElement self) && self.GetArrayLength() >= 5)
		{
			view.MaxHealth = self[0].GetSingle();
			view.MoveSpeed = self[1].GetSingle();
			view.DroneCap = self[2].Int();
			view.DroneHarvestRate = self[3].GetSingle();
			view.DebrisValue = self[4].GetSingle();
		}
		else
		{
			estimated = true;
			view.MaxHealth = fallbacks.MaxHealth;
			view.MoveSpeed = fallbacks.MoveSpeed;
			view.DroneCap = fallbacks.DroneCap;
			view.DroneHarvestRate = Tuning.Harvesting.DroneRate;
			view.DebrisValue = 1f;
		}

		view.Acceleration = Tuning.Vnp.Acceleration;
		view.Deceleration = Tuning.Vnp.Deceleration;
		view.HitRadius = Tuning.Vnp.HitRadius;
		view.BeamRange = Tuning.Harvesting.BeamRange;
		view.DroneEngageRange = Tuning.Drones.EngageRange;
		view.DroneFlockRadius = Tuning.Drones.FlockRadius;
		view.BaseDroneHarvestRate = Tuning.Harvesting.DroneRate;

		float reach = awarenessRadius;
		if (frame.TryGetProperty("screen", out JsonElement screen) && screen.GetArrayLength() == 8)
		{
			for (int i = 0; i < 4; i++)
				view.Screen[i] = new Vector2(screen[i * 2].GetSingle(), screen[i * 2 + 1].GetSingle());
		}
		else
		{
			estimated = true;
			reach = Mathf.Min(reach, OldReach);
			for (int i = 0; i < 4; i++)
				view.Screen[i] = view.Position + new Vector2((i == 1 || i == 2) ? reach : -reach, i >= 2 ? reach : -reach);
		}
		view.Awareness = Mathf.Min(reach, Mathf.Max(5f, view.ScreenReach()));

		view.EnemyCount = 0;
		foreach (JsonElement e in frame.GetProperty("enemies").EnumerateArray())
		{
			var p = new Vector2(e[0].GetSingle(), e[1].GetSingle());
			if (p.DistanceTo(view.Position) > view.Awareness || !view.OnScreen(p))
				continue;
			var velocity = new Vector2(e[4].GetSingle(), e[5].GetSingle());
			bool chasing;
			if (e.GetArrayLength() >= 9)
				chasing = e[8].GetSingle() > 0.5f;
			else
			{
				estimated = true;
				chasing = velocity.LengthSquared() > 0.25f && velocity.Dot(view.Position - p) > 0f;
			}
			if (view.EnemyCount == view.Enemies.Length)
				System.Array.Resize(ref view.Enemies, view.Enemies.Length * 2);
			view.Enemies[view.EnemyCount++] = new PilotView.Enemy
			{
				Position = p, Velocity = velocity, Radius = e[2].GetSingle(), Chasing = chasing,
				AbsorbsDrones = e[7].GetSingle() > 0f, Id = (int)e[6].GetSingle(),
			};
		}

		view.MaterialCount = 0;
		foreach (JsonElement m in frame.GetProperty("material").EnumerateArray())
		{
			var p = new Vector2(m[0].GetSingle(), m[1].GetSingle());
			if (p.DistanceTo(view.Position) > view.Awareness || !view.OnScreen(p))
				continue;
			bool asteroid = m[3].GetSingle() > 0.5f;
			float radius = m[2].GetSingle();
			float mass;
			int id;
			if (m.GetArrayLength() >= 6)
			{
				mass = m[4].GetSingle();
				id = (int)m[5].GetSingle();
			}
			else
			{
				estimated = true;
				mass = Harvestables.MassForRadius(asteroid, radius);
				id = Mathf.RoundToInt(p.X * 2f) * 100003 + Mathf.RoundToInt(p.Y * 2f);
			}
			if (view.MaterialCount == view.Materials.Length)
				System.Array.Resize(ref view.Materials, view.Materials.Length * 2);
			view.Materials[view.MaterialCount++] = new PilotView.Material { Position = p, Radius = radius, Mass = mass, Asteroid = asteroid, Id = id };
		}

		view.DroneDotCount = 0;
		foreach (JsonElement d in frame.GetProperty("droneDots").EnumerateArray())
		{
			if (view.DroneDotCount == view.Drones.Length)
				System.Array.Resize(ref view.Drones, view.Drones.Length * 2);
			view.Drones[view.DroneDotCount++] = new PilotView.Drone
			{
				Position = new Vector2(d[0].GetSingle(), d[1].GetSingle()), Attacking = d[3].GetSingle() != 0f,
			};
		}

		// The hazards and zones as they were declared: shape, position, velocity, extent, radius, inner, when it
		// lands, how long it lasts (-1 for as long as it exists), harm and flags (1 the VNP, 2 drones, 4 per second).
		view.Situation.Clear();
		foreach (JsonElement h in frame.GetProperty("hazards").EnumerateArray())
		{
			var area = new Arbiter.Area
			{
				Shape = (Arbiter.AreaShape)h[0].Int(),
				Position = new System.Numerics.Vector2(h[1].GetSingle(), h[2].GetSingle()),
				Velocity = new System.Numerics.Vector2(h[3].GetSingle(), h[4].GetSingle()),
				Extent = new System.Numerics.Vector2(h[5].GetSingle(), h[6].GetSingle()),
				Radius = h[7].GetSingle(),
				Inner = h[8].GetSingle(),
			};
			var at = new Vector2(area.Position.X, area.Position.Y);
			if (at.DistanceTo(view.Position) > view.Awareness + area.Radius || !view.OnScreen(at))
				continue;
			int flags = h[12].Int();
			float lasts = h[10].GetSingle();
			view.Situation.Add(new Arbiter.Hazard
			{
				Area = area,
				LandsIn = h[9].GetSingle(),
				Lasts = lasts < 0f ? float.PositiveInfinity : lasts,
				Harm = h[11].GetSingle(),
				PerSecond = (flags & 4) != 0,
				Endangers = ((flags & 1) != 0 ? Arbiter.Endangers.Agent : 0) | ((flags & 2) != 0 ? Arbiter.Endangers.Allies : 0),
			});
		}
		foreach (JsonElement z in frame.GetProperty("zones").EnumerateArray())
		{
			view.Situation.Add(new Arbiter.Zone
			{
				Kind = (Arbiter.ZoneKind)z[0].Int(),
				Area = new Arbiter.Area
				{
					Shape = (Arbiter.AreaShape)z[1].Int(),
					Position = new System.Numerics.Vector2(z[2].GetSingle(), z[3].GetSingle()),
					Radius = z[4].GetSingle(),
					Inner = z[5].GetSingle(),
				},
				FollowsAgent = z[6].GetSingle() > 0.5f,
				Source = (int)z[7].GetSingle(),
			});
		}
		Estimated = estimated;
	}
}
#endif
