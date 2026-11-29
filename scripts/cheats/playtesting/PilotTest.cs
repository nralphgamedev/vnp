#if TOOLS
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

/// <summary>
/// A behaviour test for the pilot rebuild (docs/dev/calibration/PILOT_REBUILD_PLAN.md): a situation set up from a
/// test file in tools/pilot_tests/tests/, played by the scenario harness (test=PATH), and measured. The harness
/// prints the measures as one TEST line of JSON when the fight ends or reaches its cap; tools/pilot_tests/run_tests.py
/// runs each test on many seeds and judges each run by the test's pass mark.
///
/// Setting up empties the arena: the Fight Director sends nothing, and there are no asteroids and no enemies. Then
/// the test's enemies and material are placed around the VNP, the whole layout turned by an angle and each piece
/// moved a little, both drawn from the seed (by a generator of its own, so the fight's random numbers are untouched).
///
/// The file, JSON:
///   name, about       what it tests, in a line each
///   seconds           how long it runs (the runner passes it as maxtime=)
///   rotate            true to turn the whole layout by an angle from the seed (default true)
///   jitter            how far each piece may be moved from where it is listed, in units (default 0)
///   enemies           a list of {type, at: [x, y], tag, health, idle, hunting, count, spread, group}: an enemy type's
///                     ID, where from the VNP, a name for the measures, health in place of its type's (to keep it alive
///                     through the test), idle to start it unaware of the VNP (default: coming for it), hunting to
///                     chase from any distance as a wave does, count of them placed within spread of the point, and
///                     a group name shared by enemies that flock together, as a spawned group does (default: the entry)
///   material          a list of {at: [x, y], mass, asteroid, tag}: debris unless asteroid is true
///   drones            how many drones it starts with (default: the fight's own)
///   vnpHealth         the VNP's starting health as a share of its maximum (default 1)
///   rebuildTo         a drone count: rebuiltAt is the fight time its drones first reach it (999 if never)
///   pass              the pass mark, judged by the runner: a list of [measure, op, value], all of which must hold
///
/// Measures: seconds, died, health, damage (by enemy type ID), drones, dronesLost, reached (material tags in the
/// order the VNP first had them within beam reach), reachedAt (by tag, fight time), harvested (by tag, mass taken
/// by anything) and harvestedTotal, closest (by enemy tag, the nearest the VNP's edge came to its edge). Over the
/// fight's unpaused frames, as compare_behaviour.py measures recorded fights: inReach (chasing enemies within the
/// drones' engage range, on average), surrounded (the share of frames with two or more of those not all on one
/// side of the VNP, so its drones can't meet only the front), nearest (the median distance from the VNP's edge to
/// the nearest chasing enemy's edge, within 48), fullSpeed (the share at 80% of its move speed or more) and
/// harvestMoving (the share within beam reach of material while moving at half its speed or more), rebuiltAt (see
/// rebuildTo), and fromDrones
/// (the median distance from the VNP to the middle of its fighting drones, when three or more fight; 0 if never).
/// Editor only, like every cheat.
/// </summary>
public sealed class PilotTest
{
	private sealed class Piece
	{
		public string Tag;
		public int Id;
		public float StartMass;
		public float Closest = float.PositiveInfinity;
	}

	public string Name { get; private set; }
	public float Seconds { get; private set; }

	private JsonElement _root;
	private readonly List<Piece> _enemies = new();
	private readonly List<Piece> _material = new();
	private readonly List<(string Tag, double Time)> _reached = new();
	private readonly int[] _near = new int[512];
	private readonly int[] _nearEnemies = new int[512];
	private readonly List<float> _angles = new();
	private readonly List<float> _nearest = new();
	private double _lastTracked = -1;
	private int _frames, _surroundedFrames, _fullSpeedFrames, _harvestMovingFrames;
	private long _inReachSum;
	private int _rebuildTo;
	private double _rebuiltAt = 999;
	private readonly List<float> _fromDrones = new();

	/// <summary>Reads a test file, or gives the reason it can't.</summary>
	public static PilotTest Load(string path, out string error)
	{
		error = null;
		string full = path.StartsWith("res://") ? ProjectSettings.GlobalizePath(path)
			: Path.IsPathRooted(path) ? path : Path.Combine(ProjectSettings.GlobalizePath("res://"), path);
		if (!File.Exists(full))
		{
			error = $"no test file {path}";
			return null;
		}
		try
		{
			JsonElement root = JsonDocument.Parse(File.ReadAllText(full)).RootElement;
			return new PilotTest
			{
				_root = root,
				Name = root.TryGetProperty("name", out JsonElement name) ? name.GetString() : Path.GetFileNameWithoutExtension(full),
				Seconds = root.TryGetProperty("seconds", out JsonElement seconds) ? seconds.GetSingle() : 20f,
			};
		}
		catch (JsonException e)
		{
			error = $"test file {path} isn't valid JSON: {e.Message}";
			return null;
		}
	}

	/// <summary>Empties the arena and places the test's enemies and material around the VNP.</summary>
	public void SetUp(Fight fight)
	{
		// Nothing more from the director, and nothing it already sent.
		fight.Director.Plan.Definition = null;
		EnemySwarm swarm = fight.Enemies;
		typeof(EnemySwarm).GetProperty("Count").SetValue(swarm, 0);
		fight.Harvestables.PlaceAgain(new AsteroidAmountDefinition { Id = "none", FieldScale = 0f, LoneScale = 0f });
		if (_root.TryGetProperty("drones", out JsonElement startDrones))
		{
			DroneSwarm drones = fight.Drones;
			int wanted = startDrones.GetInt32();
			if (wanted < drones.Count)
				typeof(DroneSwarm).GetProperty("Count").SetValue(drones, Math.Max(0, wanted));
			else if (wanted > drones.Count)
			{
				drones.Cap = Math.Max(drones.Cap, wanted);
				drones.Add(wanted - drones.Count, fight.Vnp.PlanePosition);
			}
		}
		if (_root.TryGetProperty("vnpHealth", out JsonElement vnpHealth))
			typeof(Vnp).GetProperty("Health").SetValue(fight.Vnp, fight.Vnp.MaxHealth * Math.Clamp(vnpHealth.GetSingle(), 0.01f, 1f));
		_rebuildTo = _root.TryGetProperty("rebuildTo", out JsonElement rebuild) ? rebuild.GetInt32() : 0;

		var random = new System.Random(fight.Seed * 7919 + 101);
		bool rotate = !_root.TryGetProperty("rotate", out JsonElement r) || r.GetBoolean();
		float jitter = _root.TryGetProperty("jitter", out JsonElement j) ? j.GetSingle() : 0f;
		float angle = rotate ? (float)(random.NextDouble() * Mathf.Tau) : 0f;
		Vector2 me = fight.Vnp.PlanePosition;
		Vector2 Place(JsonElement at)
		{
			var offset = new Vector2(at[0].GetSingle(), at[1].GetSingle()).Rotated(angle);
			float a = (float)(random.NextDouble() * Mathf.Tau), d = jitter * Mathf.Sqrt((float)random.NextDouble());
			return me + offset + Vector2.FromAngle(a) * d;
		}

		var enemies = (EnemySwarm.Enemy[])typeof(EnemySwarm).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(swarm);
		if (_root.TryGetProperty("enemies", out JsonElement enemyList))
		{
			var groups = new Dictionary<string, int>();
			int entry = 0;
			foreach (JsonElement e in enemyList.EnumerateArray())
			{
				entry++;
				int copies = e.TryGetProperty("count", out JsonElement c) ? c.GetInt32() : 1;
				float spread = e.TryGetProperty("spread", out JsonElement sp) ? sp.GetSingle() : 0f;
				string groupName = e.TryGetProperty("group", out JsonElement g) ? g.GetString() : $"entry{entry}";
				Vector2 centre = Place(e.GetProperty("at"));
				for (int copy = 0; copy < copies; copy++)
				{
				string type = e.GetProperty("type").GetString();
				EnemyDefinition definition = swarm.Types.Select(t => t.Definition).FirstOrDefault(d => d.Id == type);
				Vector2 at = centre + Vector2.FromAngle((float)(random.NextDouble() * Mathf.Tau)) * spread * Mathf.Sqrt((float)random.NextDouble());
				if (definition == null || !swarm.SpawnAwake(definition, at))
				{
					GD.PushError($"Pilot test {Name}: no enemy type {type}");
					continue;
				}
				// SpawnAwake may have grown the array.
				enemies = (EnemySwarm.Enemy[])typeof(EnemySwarm).GetField("_enemies", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(swarm);
				ref EnemySwarm.Enemy added = ref enemies[swarm.Count - 1];
				if (e.TryGetProperty("health", out JsonElement health))
					added.Health = health.GetSingle();
				if (e.TryGetProperty("idle", out JsonElement idle) && idle.GetBoolean())
					added.Aggro = false;
				if (e.TryGetProperty("hunting", out JsonElement hunting) && hunting.GetBoolean())
					added.Hunting = true;
				if (groups.TryGetValue(groupName, out int group))
					added.Group = group;
				else
					groups[groupName] = added.Group;
				string tagName = e.TryGetProperty("tag", out JsonElement tag) ? tag.GetString() : type;
				_enemies.Add(new Piece { Tag = copies > 1 || !e.TryGetProperty("tag", out _) ? $"{tagName}{_enemies.Count}" : tagName, Id = added.Id });
				}
			}
		}

		Harvestables harvestables = fight.Harvestables;
		MethodInfo add = typeof(Harvestables).GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Instance);
		FieldInfo count = typeof(Harvestables).GetField("_count", BindingFlags.NonPublic | BindingFlags.Instance);
		if (_root.TryGetProperty("material", out JsonElement materialList))
		{
			foreach (JsonElement m in materialList.EnumerateArray())
			{
				float mass = m.GetProperty("mass").GetSingle();
				bool asteroid = m.TryGetProperty("asteroid", out JsonElement a) && a.GetBoolean();
				Vector2 at = Place(m.GetProperty("at"));
				if (asteroid)
					add.Invoke(harvestables, new object[] { at, mass, true, -1, Vector2.Zero });
				else
					harvestables.AddDebris(at, mass);
				int index = (int)count.GetValue(harvestables) - 1;
				_material.Add(new Piece
				{
					Tag = m.TryGetProperty("tag", out JsonElement tag) ? tag.GetString() : $"m{_material.Count}",
					Id = harvestables.IdOf(index),
					StartMass = mass,
				});
			}
		}
	}

	/// <summary>Measures this frame: what the VNP has reached, and how near it came to each enemy.</summary>
	public void Track(Fight fight)
	{
		Vnp vnp = fight.Vnp;
		if (vnp.IsDestroyed)
			return;
		Vector2 me = vnp.PlanePosition;
		Harvestables harvestables = fight.Harvestables;
		foreach (Piece piece in _material)
		{
			if (_reached.Any(r => r.Tag == piece.Tag))
				continue;
			int index = IndexOfMaterial(harvestables, piece.Id, me);
			if (index >= 0 && harvestables.EdgeDistance(index, me) <= harvestables.BeamRange)
				_reached.Add((piece.Tag, fight.Elapsed));
		}
		if (fight.Elapsed > _lastTracked)
		{
			_lastTracked = fight.Elapsed;
			TrackFrame(fight, me);
		}
		EnemySwarm enemies = fight.Enemies;
		foreach (Piece piece in _enemies)
		{
			int index = enemies.IndexOfId(piece.Id);
			if (index < 0)
				continue;
			float edge = me.DistanceTo(enemies.PositionOf(index)) - enemies.RadiusOf(index) - Tuning.Vnp.HitRadius;
			piece.Closest = Mathf.Min(piece.Closest, edge);
		}
	}

	/// <summary>This frame's share of the measures over the fight, as compare_behaviour.py measures recordings.</summary>
	private void TrackFrame(Fight fight, Vector2 me)
	{
		Vnp vnp = fight.Vnp;
		EnemySwarm enemies = fight.Enemies;
		float engage = Tuning.Drones.EngageRange;
		int count = enemies.CollectNear(me, 48f + enemies.MaxRadius, _nearEnemies);
		_angles.Clear();
		float nearest = float.PositiveInfinity;
		for (int c = 0; c < count; c++)
		{
			int e = _nearEnemies[c];
			if (!enemies.IsChasingOf(e))
				continue;
			Vector2 offset = enemies.PositionOf(e) - me;
			float edge = offset.Length() - enemies.RadiusOf(e);
			if (edge <= 48f)
				nearest = Mathf.Min(nearest, edge - Tuning.Vnp.HitRadius);
			if (edge <= engage)
				_angles.Add(Mathf.Atan2(offset.Y, offset.X));
		}
		_frames++;
		_inReachSum += _angles.Count;
		if (_rebuildTo > 0 && _rebuiltAt >= 999 && fight.Drones.Count >= _rebuildTo)
			_rebuiltAt = fight.Elapsed;
		if (_angles.Count >= 2 && LargestGap(_angles) < Mathf.Pi)
			_surroundedFrames++;
		if (!float.IsPositiveInfinity(nearest))
			_nearest.Add(nearest);
		DroneSwarm drones = fight.Drones;
		Vector2 sum = Vector2.Zero;
		int fighting = 0;
		for (int i = 0; i < drones.Count; i++)
		{
			if (drones.TargetIdOf(i) == 0)
				continue;
			sum += drones.PositionOf(i);
			fighting++;
		}
		if (fighting >= 3)
			_fromDrones.Add(me.DistanceTo(sum / fighting));
		float speed = vnp.Velocity.Length() / Mathf.Max(0.01f, vnp.MoveSpeed);
		if (speed >= 0.8f)
			_fullSpeedFrames++;
		if (speed >= 0.5f)
		{
			Harvestables harvestables = fight.Harvestables;
			int near = harvestables.CollectNear(me, harvestables.BeamRange, _near);
			for (int c = 0; c < near; c++)
			{
				if (harvestables.EdgeDistance(_near[c], me) <= harvestables.BeamRange)
				{
					_harvestMovingFrames++;
					break;
				}
			}
		}
	}

	/// <summary>The widest gap, in radians, between neighbouring directions round the circle.</summary>
	private static float LargestGap(List<float> angles)
	{
		angles.Sort();
		float gap = angles[0] + Mathf.Tau - angles[^1];
		for (int i = 1; i < angles.Count; i++)
			gap = Mathf.Max(gap, angles[i] - angles[i - 1]);
		return gap;
	}

	private int IndexOfMaterial(Harvestables harvestables, int id, Vector2 me)
	{
		int count = harvestables.CollectNear(me, 200f, _near);
		for (int c = 0; c < count; c++)
		{
			if (harvestables.IdOf(_near[c]) == id)
				return _near[c];
		}
		return -1;
	}

	/// <summary>The measures, as one line of JSON.</summary>
	public string Result(Fight fight)
	{
		Vector2 me = fight.Vnp.PlanePosition;
		var harvested = new Dictionary<string, float>();
		foreach (Piece piece in _material)
		{
			int index = IndexOfMaterial(fight.Harvestables, piece.Id, me);
			float left = index >= 0 ? fight.Harvestables.MassOf(index) : 0f;
			harvested[piece.Tag] = MathF.Round(piece.StartMass - left, 2);
		}
		var result = new Dictionary<string, object>
		{
			["test"] = Name,
			["seed"] = fight.Seed,
			["seconds"] = Math.Round(fight.Elapsed, 2),
			["died"] = fight.Vnp.IsDestroyed,
			["health"] = MathF.Round(fight.Vnp.Health, 1),
			["damage"] = fight.Stats.DamageTaken.ToDictionary(p => p.Key, p => MathF.Round(p.Value, 1)),
			["drones"] = fight.Drones.Count,
			["dronesLost"] = fight.Stats.DronesDestroyedTotal + fight.Stats.DronesAbsorbedTotal,
			["reached"] = _reached.Select(r => r.Tag).ToArray(),
			["reachedAt"] = _reached.ToDictionary(r => r.Tag, r => Math.Round(r.Time, 2)),
			["harvested"] = harvested,
			["harvestedTotal"] = MathF.Round(harvested.Values.Sum(), 2),
			["inReach"] = _frames > 0 ? Math.Round((double)_inReachSum / _frames, 2) : 0,
			["surrounded"] = _frames > 0 ? Math.Round((double)_surroundedFrames / _frames, 3) : 0,
			["nearest"] = _nearest.Count > 0 ? Math.Round(_nearest.OrderBy(x => x).ElementAt(_nearest.Count / 2), 2) : 999,
			["fullSpeed"] = _frames > 0 ? Math.Round((double)_fullSpeedFrames / _frames, 3) : 0,
			["harvestMoving"] = _frames > 0 ? Math.Round((double)_harvestMovingFrames / _frames, 3) : 0,
			["rebuiltAt"] = Math.Round(_rebuiltAt, 2),
			["fromDrones"] = _fromDrones.Count > 0 ? Math.Round(_fromDrones.OrderBy(x => x).ElementAt(_fromDrones.Count / 2), 2) : 0,
			["closest"] = _enemies.ToDictionary(p => p.Tag, p => float.IsPositiveInfinity(p.Closest) ? 999f : MathF.Round(p.Closest, 2)),
		};
		return JsonSerializer.Serialize(result);
	}
}
#endif
