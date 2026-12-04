using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using PlantType = MixData.PlantType;
using ZenGarden;

[Serializable]
public class BoardEntity
{
    [NonSerialized] public Board board;
    public List<Plant> plantArray = new List<Plant>();
    public List<Plant> hiddenPlants = new List<Plant>();
    public List<Plant> plantHead = new List<Plant>();
    public Dictionary<PlantType, List<Plant>> plantHeads = new Dictionary<PlantType, List<Plant>>();
    public List<GardenPlant> gardenPlants = new List<GardenPlant>();
    public List<Bullet> bulletArray = new List<Bullet>();
    public Dictionary<int, List<Zombie>> waveZombies = new Dictionary<int, List<Zombie>>();
    public List<GameObject> zombiePreviews = new List<GameObject>();
    public List<Plantwalker> walkers = new List<Plantwalker>();

    private readonly HashSet<Plant> detachedPlants = new HashSet<Plant>();
    private readonly HashSet<Plant> tickingPlantSet = new HashSet<Plant>();
    private readonly List<Plant> tickingPlants = new List<Plant>();
    private readonly List<Zombie> tickingZombies = new List<Zombie>();
    private readonly List<Bullet> tickingBullets = new List<Bullet>();
    private static readonly Dictionary<Type, bool> defaultTick = new Dictionary<Type, bool>();

    public void AddWaveZombie(int wave, Zombie zombie)
    {
        if (zombie == null) return;
        if (!waveZombies.TryGetValue(wave, out var list) || list == null)
        {
            list = new List<Zombie>();
            waveZombies[wave] = list;
        }
        if (!list.Contains(zombie)) list.Add(zombie);
    }

    internal void TrackDetachedPlant(Plant plant)
    {
        if (plant != null) detachedPlants.Add(plant);
    }

    internal void ForgetDetachedPlant(Plant plant)
    {
        detachedPlants.Remove(plant);
    }

    private void AddTickingPlant(Plant plant)
    {
        if (plant != null && tickingPlantSet.Add(plant))
            tickingPlants.Add(plant);
    }

    public void Tick(float dt)
    {
        tickingPlants.Clear();
        tickingPlantSet.Clear();
        foreach (var plant in plantArray) AddTickingPlant(plant);
        if (board != null && board.plantArray != null)
        {
            foreach (var entry in board.plantArray)
                if (entry != null && entry.TryGetComponent(out Plant plant)) AddTickingPlant(plant);
        }
        detachedPlants.RemoveWhere(plant => plant == null);
        foreach (var plant in detachedPlants) AddTickingPlant(plant);

        tickingZombies.Clear();
        if (board != null && board.zombieArray != null)
        {
            foreach (var entry in board.zombieArray)
                if (entry != null && entry.TryGetComponent(out Zombie zombie)) tickingZombies.Add(zombie);
        }
        tickingBullets.Clear();
        tickingBullets.AddRange(board != null ? board.bulletArray : bulletArray);

        foreach (var plant in tickingPlants)
        {
            if (plant == null || !plant.isActiveAndEnabled || !UsesBaseUpdate(plant, typeof(Plant))) continue;
            if (plant.IsPlantActive()) plant.Tick(dt);
            else plant.TickInactive(dt);
        }
        foreach (var zombie in tickingZombies)
            if (zombie != null && zombie.isActiveAndEnabled && UsesBaseUpdate(zombie, typeof(Zombie))) zombie.Tick(dt);
        foreach (var bullet in tickingBullets)
            if (bullet != null && bullet.isActiveAndEnabled && UsesBaseUpdate(bullet, typeof(Bullet))) bullet.Tick(dt);

        if (board != null && board.TryGetComponent(out ParticleManager particles)) particles.Tick(dt);
    }

    private static bool UsesBaseUpdate(MonoBehaviour actor, Type actorBase)
    {
        var type = actor.GetType();
        if (!defaultTick.TryGetValue(type, out bool useBoardTick))
        {
            // Legacy subclasses can own the update loop and call the base update themselves.
            var update = type.GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                null, Type.EmptyTypes, null);
            useBoardTick = update?.DeclaringType == actorBase;
            // A zombie override can advance its own timers after base.Tick's frame guard.
            if (useBoardTick && actor is Zombie)
                useBoardTick = type.GetMethod(nameof(Zombie.Tick))?.DeclaringType == typeof(Zombie);
            defaultTick.Add(type, useBoardTick);
        }
        return useBoardTick;
    }
}
