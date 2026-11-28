#if TOOLS
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Godot;

/// <summary>
/// Asks a rebuilt pilot's mind (PilotMind) what it would do at each moment of a recorded fight, and compares that
/// with what was actually done: the stick a moment later, the designer's or a pilot's own. Writes a moments file,
/// one line a moment with every path's term values, the mind's pick and the path closest to what was done, for
/// fitting; and prints how often the two agree (docs/dev/calibration/PILOT_REBUILD_PLAN.md).
///
/// The mind notices every hazard and doesn't wander here, so its pick is its best judgement, not a roll. Run by the
/// scenario harness's replay= option. Editor-only testing tool.
/// </summary>
public static class Replay
{
	/// <summary>Within this angle, a pick and what was done count as the same way: half the gap between two of
	/// the planner's 16 directions either side, so neighbouring directions don't count.</summary>
	private const float AgreeDegrees = 11.25f;

	/// <summary>A stick shorter than this is standing still.</summary>
	private const float StillStick = 0.2f;

	private sealed class Steady : Arbiter.IRandom
	{
		public float Value() => 0.5f;
	}

	/// <summary>Replays one recording through the skill level's mind, every <paramref name="every"/> seconds,
	/// comparing with the stick <paramref name="reactSeconds"/> later. Returns an exit code.</summary>
	public static int Run(string recordingPath, PilotDefinition skill, string outFolder, float every, float reactSeconds)
	{
		const string suffix = ".recording.json.gz";
		if (!recordingPath.EndsWith(suffix) || !File.Exists(recordingPath))
		{
			GD.PrintErr($"REPLAY ERROR: no recording at {recordingPath}");
			return 2;
		}
		string logPath = recordingPath[..^suffix.Length] + ".json";
		if (!File.Exists(logPath))
		{
			GD.PrintErr($"REPLAY ERROR: no fight log beside the recording ({logPath})");
			return 2;
		}

		JsonDocument recording;
		using (var gz = new GZipStream(File.OpenRead(recordingPath), CompressionMode.Decompress))
			recording = JsonDocument.Parse(gz);
		using JsonDocument log = JsonDocument.Parse(File.ReadAllText(logPath));
		var input = new List<(double Time, Vector2 Stick)>();
		foreach (JsonElement s in log.RootElement.GetProperty("input").GetProperty("samples").EnumerateArray())
			input.Add((s[0].GetDouble(), new Vector2(s[1].GetSingle(), s[2].GetSingle())));
		JsonElement frames = recording.RootElement.GetProperty("frames");
		ReplayView.Fallbacks fallbacks = ReplayView.FallbacksFor(frames);

		// Its best judgement: every hazard noticed, no wander, and a steady roll where it would draw.
		var judging = (PilotDefinition)skill.Duplicate();
		judging.WanderDegrees = 0f;
		judging.DodgeChance = 1f;
		var mind = new PilotMind(skill.Mind, judging, new Steady(), Vector2.Up);
		var view = new PilotView();

		Directory.CreateDirectory(outFolder);
		string name = Path.GetFileName(recordingPath)[..^suffix.Length];
		string variant = FightLog.NextVariant;
		string outPath = Path.Combine(outFolder, $"{name}_{skill.Id}{(string.IsNullOrEmpty(variant) ? "" : "_" + variant)}.moments.jsonl");
		using var writer = new StreamWriter(outPath, false, new UTF8Encoding(false));
		var culture = CultureInfo.InvariantCulture;
		string F(float v) => v.ToString("0.###", culture);

		int moments = 0, estimated = 0, agree = 0, exact = 0;
		double angleSum = 0;
		int angleCount = 0;
		var byGoal = new Dictionary<string, (int Moments, int Agree)>();
		bool headerWritten = false;
		double next = 0;
		foreach (JsonElement frame in frames.EnumerateArray())
		{
			double t = frame.GetProperty("time").GetDouble();
			if (t < next || t + reactSeconds > input[^1].Time)
				continue;
			next = t + every;

			ReplayView.Fill(view, frame, skill.AwarenessRadius, fallbacks);
			Vector2 stick = StickAt(input, t);
			mind.Decide(view, stick, Pilot.StickSpeed);
			Arbiter.Decision moves = mind.Moves;
			Arbiter.PathPlanner paths = mind.Paths;
			int pick = moves.Chosen;
			if (pick < 0)
				continue;

			if (!headerWritten)
			{
				var names = new List<string>();
				for (int term = 0; term < moves.TermCount; term++)
					names.Add($"\"{moves.TermName(term)}\"");
				writer.WriteLine($"{{\"recording\":\"{name}\",\"pilot\":\"{skill.Id}\",\"mind\":\"{skill.Mind.Id}\"," +
					$"\"every\":{F(every)},\"react\":{F(reactSeconds)},\"terms\":[{string.Join(",", names)}]}}");
				headerWritten = true;
			}

			// What was done: the stick a moment later, after reacting. The path whose control is nearest it.
			Vector2 after = StickAt(input, t + reactSeconds);
			int taken = 0;
			float nearest = float.MaxValue;
			for (int o = 0; o < moves.OptionCount; o++)
			{
				float d = paths.Control(o).ToGodot().DistanceTo(after);
				if (d < nearest)
				{
					nearest = d;
					taken = o;
				}
			}

			Vector2 picked = paths.Control(pick).ToGodot();
			bool stillPick = picked.Length() < StillStick, stillAfter = after.Length() < StillStick;
			float angle = -1f;
			bool same;
			if (stillPick || stillAfter)
				same = stillPick == stillAfter;
			else
			{
				angle = Mathf.RadToDeg(Mathf.Abs(picked.AngleTo(after)));
				same = angle <= AgreeDegrees;
				angleSum += angle;
				angleCount++;
			}

			moments++;
			if (ReplayView.Estimated)
				estimated++;
			if (same)
				agree++;
			if (pick == taken)
				exact++;
			byGoal.TryGetValue(mind.Goal, out var g);
			byGoal[mind.Goal] = (g.Moments + 1, g.Agree + (same ? 1 : 0));

			var line = new StringBuilder();
			line.Append($"{{\"t\":{t.ToString("0.##", culture)},\"goal\":\"{mind.Goal}\",\"pick\":{pick},\"taken\":{taken},");
			line.Append($"\"same\":{(same ? "true" : "false")},\"angle\":{F(angle)},\"estimated\":{(ReplayView.Estimated ? "true" : "false")},");
			line.Append($"\"pc\":[{F(picked.X)},{F(picked.Y)}],\"pd\":\"{paths.Describe(pick)}\",\"w\":[");
			for (int term = 0; term < moves.TermCount; term++)
				line.Append(term > 0 ? "," : "").Append(F(moves.WeightOf(term)));
			line.Append("],\"values\":[");
			for (int o = 0; o < moves.OptionCount; o++)
			{
				line.Append(o > 0 ? ",[" : "[");
				for (int term = 0; term < moves.TermCount; term++)
					line.Append(term > 0 ? "," : "").Append(F(moves.ValueOf(o, term)));
				line.Append(']');
			}
			line.Append("]}");
			writer.WriteLine(line.ToString());
		}
		recording.Dispose();

		if (moments == 0)
		{
			GD.PrintErr("REPLAY ERROR: no moments to replay");
			return 1;
		}
		var goals = new List<string>();
		foreach ((string goal, (int n, int a)) in byGoal)
			goals.Add($"{goal} {100.0 * a / n:0}% of {n}");
		GD.Print($"REPLAY: {name}, pilot {skill.Id}: {moments} moments ({estimated} with estimates); the same way as what was done " +
			$"{100.0 * agree / moments:0.0}%, the very path {100.0 * exact / moments:0.0}%, " +
			$"{(angleCount > 0 ? angleSum / angleCount : 0):0} degrees apart on average when both moved; by goal: {string.Join(", ", goals)}");
		GD.Print($"REPLAY: moments written to {outPath}");
		return 0;
	}

	/// <summary>The stick at a fight time: the latest sample at or before it.</summary>
	private static Vector2 StickAt(List<(double Time, Vector2 Stick)> input, double t)
	{
		int lo = 0, hi = input.Count - 1;
		while (lo < hi)
		{
			int mid = (lo + hi + 1) / 2;
			if (input[mid].Time <= t)
				lo = mid;
			else
				hi = mid - 1;
		}
		return input[lo].Stick;
	}
}
#endif
