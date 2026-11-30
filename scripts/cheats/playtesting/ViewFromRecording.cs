#if TOOLS
using System;
using System.Text.Json;
using NVector2 = System.Numerics.Vector2;

/// <summary>
/// Fills the rebuilt pilot's view (PilotView) from one frame of a whole-fight recording (ReviewRecorder.Snapshot),
/// the counterpart of ViewFromFight, so the replay can ask the pilot what it would do at a recorded moment
/// (docs/dev/calibration/PILOT_REBUILD_PLAN.md). The view's own rule decides what is seen, as it does live.
/// A recording without the stick (before 2026-11-28) starts the paths from the VNP's velocity instead.
/// Editor only, like every cheat.
/// </summary>
public static class ViewFromRecording
{
	/// <summary>Whether a frame carries what a view needs: the VNP's own stats and the screen.</summary>
	public static bool CanRebuild(JsonElement frame) =>
		frame.TryGetProperty("self", out JsonElement self) && self.GetArrayLength() >= 5
		&& frame.TryGetProperty("screen", out JsonElement screen) && screen.GetArrayLength() == 8;

	/// <param name="traits">Per enemy type index in the frame: whether it absorbs drones, and damages by touch.</param>
	public static void Fill(PilotView view, JsonElement frame, (bool AbsorbsDrones, bool DamagesByTouch)[] traits,
		float awarenessRadius, float beamRange)
	{
		view.Clear();
		JsonElement vnp = frame.GetProperty("vnp");
		view.Position = new NVector2(F(vnp, 0), F(vnp, 1));
		view.Velocity = new NVector2(F(vnp, 2), F(vnp, 3));
		JsonElement self = frame.GetProperty("self");
		view.MaxHealth = F(self, 0);
		view.MoveSpeed = F(self, 1);
		view.DroneCap = (int)F(self, 2);
		view.HarvestRate = F(self, 3);
		view.DebrisValue = F(self, 4);
		view.Health = frame.GetProperty("health").GetSingle();
		view.Drones = frame.GetProperty("drones").GetInt32();
		view.Level = frame.GetProperty("level").GetInt32();
		view.Time = (float)frame.GetProperty("time").GetDouble();
		view.BeamRange = beamRange;
		if (frame.TryGetProperty("stick", out JsonElement stick))
			view.Control = new NVector2(F(stick, 0), F(stick, 1));
		else
		{
			NVector2 v = view.Velocity / Math.Max(0.01f, view.MoveSpeed);
			view.Control = v.Length() > 1f ? NVector2.Normalize(v) : v;
		}

		JsonElement screen = frame.GetProperty("screen");
		view.SetScreen(new NVector2(F(screen, 0), F(screen, 1)), new NVector2(F(screen, 2), F(screen, 3)),
			new NVector2(F(screen, 4), F(screen, 5)), new NVector2(F(screen, 6), F(screen, 7)));
		// As the live pilot: its awareness, or the farthest point on screen if nearer.
		view.Awareness = Math.Min(awarenessRadius, Math.Max(5f, view.FarthestOnScreen(view.Position)));

		foreach (JsonElement e in frame.GetProperty("enemies").EnumerateArray())
		{
			int type = (int)F(e, 3);
			(bool absorbs, bool touches) = type >= 0 && type < traits.Length ? traits[type] : (false, false);
			view.Add(new PilotView.Enemy
			{
				Position = new NVector2(F(e, 0), F(e, 1)),
				Radius = F(e, 2),
				Velocity = new NVector2(F(e, 4), F(e, 5)),
				Id = e.GetArrayLength() > 6 ? (int)F(e, 6) : 0,
				Chasing = e.GetArrayLength() < 9 || F(e, 8) > 0.5f,
				AbsorbsDrones = absorbs,
				DamagesByTouch = touches,
			});
		}
		foreach (JsonElement m in frame.GetProperty("material").EnumerateArray())
		{
			view.Add(new PilotView.Material
			{
				Position = new NVector2(F(m, 0), F(m, 1)),
				Radius = F(m, 2),
				IsAsteroid = F(m, 3) > 0.5f,
				Mass = m.GetArrayLength() > 4 ? F(m, 4) : 0f,
				Id = m.GetArrayLength() > 5 ? (int)F(m, 5) : 0,
			});
		}
		if (frame.TryGetProperty("droneDots", out JsonElement drones))
		{
			foreach (JsonElement d in drones.EnumerateArray())
				view.AddDrone(new NVector2(F(d, 0), F(d, 1)), d.GetArrayLength() > 3 && F(d, 3) != 0f);
		}
		if (frame.TryGetProperty("hazards", out JsonElement hazards))
		{
			foreach (JsonElement h in hazards.EnumerateArray())
			{
				int flags = (int)F(h, 12);
				float lasts = F(h, 10);
				view.Add(new Arbiter.Hazard
				{
					Area = new Arbiter.Area
					{
						Shape = (Arbiter.AreaShape)(int)F(h, 0),
						Position = new NVector2(F(h, 1), F(h, 2)),
						Velocity = new NVector2(F(h, 3), F(h, 4)),
						Extent = new NVector2(F(h, 5), F(h, 6)),
						Radius = F(h, 7),
						Inner = F(h, 8),
					},
					LandsIn = F(h, 9),
					Lasts = lasts < 0f ? float.PositiveInfinity : lasts,
					Harm = F(h, 11),
					PerSecond = (flags & 4) != 0,
					Endangers = ((flags & 1) != 0 ? Arbiter.Endangers.Agent : Arbiter.Endangers.None)
						| ((flags & 2) != 0 ? Arbiter.Endangers.Allies : Arbiter.Endangers.None),
				});
			}
		}
		if (frame.TryGetProperty("zones", out JsonElement zones))
		{
			foreach (JsonElement z in zones.EnumerateArray())
			{
				view.Add(new Arbiter.Zone
				{
					Kind = (Arbiter.ZoneKind)(int)F(z, 0),
					Area = new Arbiter.Area { Shape = (Arbiter.AreaShape)(int)F(z, 1), Position = new NVector2(F(z, 2), F(z, 3)),
						Radius = F(z, 4), Inner = F(z, 5) },
					FollowsAgent = F(z, 6) > 0.5f,
					Source = (int)F(z, 7),
				});
			}
		}
	}

	private static float F(JsonElement array, int index) => array[index].GetSingle();
}
#endif
