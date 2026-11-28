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
///   enemies           a list of {type, at: [x, y], tag, health, idle}: an enemy type's ID, where from the VNP,
///                     a name for the measures, health in place of its type's (to keep it alive through the test),
///                     and idle to start it unaware of the VNP (default: coming for it)
///   material          a list of {at: [x, y], mass, asteroid, tag}: debris unless asteroid is true
///   pass              the pass mark, judged by the runner: a list of [measure, op, value], all of which must hold
///
/// Measures: seconds, died, health, damage (by enemy type ID), drones, dronesLost, reached (material tags in the
/// order the VNP first had them within beam reach), reachedAt (by tag, fight time), harvested (by tag, mass taken
/// by anything), closest (by enemy tag, the nearest the VNP's edge came to its edge).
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
			foreach (JsonElement e in enemyList.EnumerateArray())
			{
				string type = e.GetProperty("type").GetString();
				EnemyDefinition definition = swarm.Types.Select(t => t.Definition).FirstOrDefault(d => d.Id == type);
				if (definition == null || !swarm.SpawnAwake(definition, Place(e.GetProperty("at"))))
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
				_enemies.Add(new Piece { Tag = e.TryGetProperty("tag", out JsonElement tag) ? tag.GetString() : $"{type}{_enemies.Count}", Id = added.Id });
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
			["closest"] = _enemies.ToDictionary(p => p.Tag, p => float.IsPositiveInfinity(p.Closest) ? 999f : MathF.Round(p.Closest, 2)),
		};
		return JsonSerializer.Serialize(result);
	}
}
#endif
