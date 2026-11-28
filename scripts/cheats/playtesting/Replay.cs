#if TOOLS
using Godot;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// The replay (docs/dev/calibration/PILOT_REBUILD_PLAN.md): asks the rebuilt pilot what it would do at each moment of a
/// whole-fight recording, the designer's or a pilot's, from the view rebuilt from that moment (ViewFromRecording).
/// Writes a moments file and prints a REPLAY line. Run headless, from the project folder:
///
///   godot --headless --path . res://scripts/cheats/playtesting/replay.tscn -- replay=PATH [pilot=ID] [out=PATH] [values=no]
///
///   replay=PATH   a .recording.json.gz, with its fight log beside it (for the enemy types' traits)
///   pilot=ID      a skill level with a mind (default rebuilt)
///   out=PATH      the moments file (default: beside the recording, NAME.moments.ID.json.gz)
///   values=no     leave each path's term values out of the moments file, when only the picks are wanted
///   variant=NAME  apply a tuning variant from tools/variants/ first, such as a candidate weight (default none)
///
/// Moments: every recorded frame (10 a second), and, in a rebuilt pilot's recorded fight, every decision it made
/// (the recording's decisions). For each: the fight time, the replayed pick, the recorded pick (decisions only), the
/// path that comes closest to where the VNP actually went over the look-ahead ("went", from the frames), and each
/// path's term values, for fitting weights. Fidelity is how often the replayed pick matches the recorded one;
/// agreement is how often it matches "went".
/// Editor only, like every cheat; tools/pilot_tests/replay.py runs it on many recordings.
/// </summary>
public partial class Replay : Node
{
	public override void _Ready()
	{
		int code;
		try
		{
			code = Run();
		}
		catch (Exception e)
		{
			GD.PrintErr($"REPLAY ERROR: {e.Message}");
			code = 1;
		}
		GetTree().Quit(code);
	}

	private static int Run()
	{
		var args = OS.GetCmdlineUserArgs().Select(a => a.Split('=', 2)).ToDictionary(a => a[0], a => a.Length > 1 ? a[1] : "");
		if (!args.TryGetValue("replay", out string path) || !File.Exists(path))
		{
			GD.PrintErr("REPLAY ERROR: replay=PATH to a .recording.json.gz is needed");
			return 2;
		}
		string variant = args.GetValueOrDefault("variant", "");
		if (variant != "" && variant != "base" && TuningVariant.Apply(variant) == null)
		{
			GD.PrintErr($"REPLAY ERROR: tuning variant {variant} couldn't be applied");
			return 2;
		}
		string pilotId = args.GetValueOrDefault("pilot", "rebuilt");
		var skill = GD.Load<PilotDefinition>($"res://pilots/skill_levels/{pilotId}.tres");
		if (skill?.Mind == null)
		{
			GD.PrintErr($"REPLAY ERROR: no skill level {pilotId} with a mind in res://pilots/skill_levels/");
			return 2;
		}
		string stem = path.EndsWith(".recording.json.gz") ? path[..^".recording.json.gz".Length] : Path.ChangeExtension(path, null);
		string outPath = args.GetValueOrDefault("out", $"{stem}.moments.{pilotId}{(variant != "" ? "." + variant : "")}.json.gz");
		bool values = args.GetValueOrDefault("values", "yes") != "no";

		JsonElement recording;
		using (var file = File.OpenRead(path))
		using (var gzip = new GZipStream(file, CompressionMode.Decompress))
			recording = JsonDocument.Parse(gzip).RootElement;
		var traits = Array.Empty<(bool, bool)>();
		string logPath = stem + ".json";
		if (File.Exists(logPath))
		{
			JsonElement log = JsonDocument.Parse(File.ReadAllText(logPath)).RootElement;
			if (log.TryGetProperty("maps", out JsonElement maps) && maps.ValueKind == JsonValueKind.Object
				&& maps.TryGetProperty("enemyTypes", out JsonElement types))
			{
				traits = types.EnumerateArray().Select(t => (
					t.TryGetProperty("absorbsDrones", out JsonElement a) && a.GetBoolean(),
					t.TryGetProperty("damagesByTouch", out JsonElement d) && d.GetBoolean())).ToArray();
			}
		}

		List<JsonElement> frames = recording.GetProperty("frames").EnumerateArray().ToList();
		List<JsonElement> decisions = recording.TryGetProperty("decisions", out JsonElement ds)
			? ds.EnumerateArray().ToList() : new List<JsonElement>();
		// Where the VNP was over the fight, to find the path closest to where it actually went.
		double[] times = frames.Select(f => f.GetProperty("time").GetDouble()).ToArray();
		NVector2[] positions = frames.Select(f => new NVector2(f.GetProperty("vnp")[0].GetSingle(), f.GetProperty("vnp")[1].GetSingle())).ToArray();

		var view = new PilotView();
		var mind = new PilotMind();
		PilotMind.Planning planning = Pilot.PlanningOf(skill);
		Arbiter.Decision move = mind.Move;
		var moments = new List<Dictionary<string, object>>();
		int skipped = 0, decided = 0, faithful = 0, wentKnown = 0, agreed = 0;

		void Ask(JsonElement frame, bool decision)
		{
			if (!ViewFromRecording.CanRebuild(frame))
			{
				skipped++;
				return;
			}
			ViewFromRecording.Fill(view, frame, traits, skill.AwarenessRadius, Tuning.Harvesting.BeamRange);
			int pick = mind.Decide(view, skill.Mind, planning);
			double time = frame.GetProperty("time").GetDouble();
			int recorded = decision && frame.TryGetProperty("path", out JsonElement p) ? p.GetInt32() : -1;
			int went = ClosestToWhereItWent(mind.Planner, time, times, positions);
			if (decision)
			{
				decided++;
				if (pick == recorded)
					faithful++;
			}
			else if (went >= 0)
			{
				wentKnown++;
				if (pick == went)
					agreed++;
			}
			var moment = new Dictionary<string, object> { ["t"] = time, ["d"] = decision ? 1 : 0, ["pick"] = pick, ["rec"] = recorded, ["went"] = went };
			if (values)
			{
				var table = new float[mind.Planner.Count][];
				for (int o = 0; o < table.Length; o++)
				{
					table[o] = new float[move.TermCount];
					for (int t = 0; t < move.TermCount; t++)
						table[o][t] = MathF.Round(move.ValueOf(o, t), 4);
				}
				moment["v"] = table;
			}
			moments.Add(moment);
		}

		foreach (JsonElement frame in frames)
			Ask(frame, decision: false);
		foreach (JsonElement frame in decisions)
			Ask(frame, decision: true);

		var output = new Dictionary<string, object>
		{
			["recording"] = path,
			["pilot"] = pilotId,
			["terms"] = Enumerable.Range(0, move.TermCount).Select(move.TermName).ToArray(),
			["weights"] = Enumerable.Range(0, move.TermCount).Select(move.WeightOf).ToArray(),
			["paths"] = mind.Planner.Count,
			["lookAhead"] = mind.Planner.Horizon,
			["moments"] = moments,
		};
		using (var file = File.Create(outPath))
		using (var gzip = new GZipStream(file, CompressionLevel.Fastest))
			JsonSerializer.Serialize(gzip, output);
		GD.Print($"REPLAY {JsonSerializer.Serialize(new { recording = path, moments = moments.Count, skipped, decisions = decided, faithful, wentKnown, agreed, @out = outPath })}");
		return 0;
	}

	/// <summary>The path whose points come closest, on average over the look-ahead, to where the VNP was at the same
	/// times, from the recorded frames; -1 if the recording ends before the look-ahead does.</summary>
	private static int ClosestToWhereItWent(Arbiter.PathPlanner planner, double time, double[] times, NVector2[] positions)
	{
		double end = time + planner.Horizon;
		if (times.Length == 0 || end > times[^1] + 1e-6)
			return -1;
		int best = -1;
		float bestDistance = float.MaxValue;
		var actual = new NVector2[planner.Steps];
		for (int k = 0; k < planner.Steps; k++)
			actual[k] = PositionAt(time + (k + 1) * planner.StepSeconds, times, positions);
		for (int p = 0; p < planner.Count; p++)
		{
			float sum = 0f;
			for (int k = 0; k < planner.Steps; k++)
				sum += NVector2.Distance(planner.Point(p, k), actual[k]);
			if (sum < bestDistance)
			{
				bestDistance = sum;
				best = p;
			}
		}
		return best;
	}

	private static NVector2 PositionAt(double time, double[] times, NVector2[] positions)
	{
		int i = Array.BinarySearch(times, time);
		if (i >= 0)
			return positions[i];
		i = ~i;
		if (i <= 0)
			return positions[0];
		if (i >= times.Length)
			return positions[^1];
		double span = times[i] - times[i - 1];
		float share = span > 0 ? (float)((time - times[i - 1]) / span) : 0f;
		return NVector2.Lerp(positions[i - 1], positions[i], share);
	}
}
#endif
