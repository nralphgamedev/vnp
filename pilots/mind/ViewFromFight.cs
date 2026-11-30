using Godot;

/// <summary>
/// Fills the rebuilt pilot's view (PilotView) from the live fight: the same things, gathered the same way, as a
/// whole-fight recording keeps (ReviewRecorder.Snapshot), so the view rebuilt from a recorded moment matches.
/// Everything is gathered out to its awareness and the view keeps what it sees.
/// </summary>
public static class ViewFromFight
{
	public static void Fill(PilotView view, Fight fight, Vnp vnp, DroneSwarm drones, Vector2 control, float awareness,
		int[] scratch, Arbiter.Situation declared)
	{
		view.Clear();
		Vector2 me = vnp.PlanePosition;
		view.Position = me.ToArbiter();
		view.Velocity = vnp.Velocity.ToArbiter();
		view.Control = control.ToArbiter();
		view.Health = vnp.Health;
		view.MaxHealth = vnp.MaxHealth;
		view.MoveSpeed = vnp.MoveSpeed;
		view.Level = fight.Level;
		view.Time = (float)fight.Elapsed;
		view.Drones = drones.Count;
		view.DroneCap = drones.Cap;
		view.HarvestRate = drones.HarvestRate;
		view.DebrisValue = fight.DebrisExperience;
		view.BeamRange = fight.Harvestables.BeamRange;
		view.Awareness = awareness;
		CameraRig camera = fight.Camera;
		if (camera != null)
		{
			view.SetScreen(camera.SteadyCorner(0).ToArbiter(), camera.SteadyCorner(1).ToArbiter(),
				camera.SteadyCorner(2).ToArbiter(), camera.SteadyCorner(3).ToArbiter());
		}

		EnemySwarm enemies = fight.Enemies;
		int count = enemies.CollectNear(me, awareness, scratch);
		for (int c = 0; c < count; c++)
		{
			int e = scratch[c];
			view.Add(new PilotView.Enemy
			{
				Id = enemies.IdOf(e),
				Position = enemies.PositionOf(e).ToArbiter(),
				Velocity = enemies.VelocityOf(e).ToArbiter(),
				Radius = enemies.RadiusOf(e),
				Chasing = enemies.IsChasingOf(e),
				AbsorbsDrones = enemies.AbsorbsDronesOf(e),
				DamagesByTouch = enemies.DamagesByTouchOf(e),
			});
		}

		Harvestables harvestables = fight.Harvestables;
		count = harvestables.CollectNear(me, awareness, scratch);
		for (int c = 0; c < count; c++)
		{
			int m = scratch[c];
			view.Add(new PilotView.Material
			{
				Id = harvestables.IdOf(m),
				Position = harvestables.PositionOf(m).ToArbiter(),
				Radius = harvestables.RadiusOf(m),
				Mass = harvestables.MassOf(m),
				IsAsteroid = harvestables.IsAsteroidOf(m),
			});
		}

		for (int i = 0; i < drones.Count; i++)
			view.AddDrone(drones.PositionOf(i).ToArbiter(), drones.TargetIdOf(i) != 0);

		// What enemies, shots and its weapons declare, as a recording takes it; the view keeps what it sees.
		declared.Clear();
		enemies.DeclareThreats(declared, me, awareness);
		fight.Projectiles.DeclareThreats(declared, me, awareness);
		fight.FragileShots.DeclareThreats(declared, me, awareness);
		for (int w = 0; w < fight.Weapons.Count; w++)
			fight.Weapons[w].DeclareZones(declared, w);
		foreach (Arbiter.Hazard hazard in declared.Hazards)
			view.Add(hazard);
		foreach (Arbiter.Zone zone in declared.Zones)
			view.Add(zone);
	}
}
