using System.Collections.Generic;
using UnityEngine;

public partial class TypeMgr : MonoBehaviour
{
	public static readonly HashSet<int> ExtraFlyingZombieIds = new HashSet<int> { 25, 26, 29, 53 };
	public static readonly HashSet<int> ExtraVehicleZombieIds = new HashSet<int> { 16, 18, 31, 40 };
	internal const int AirborneZombieStatus = 7;

	[UnityEngine.Scripting.Preserve]
	public static bool IsAirborneZombie(Zombie z)
	{
		if (z == null || z.theStatus == 1 || z.theStatus == 3 || z.theStatus == 9)
			return false;

		// Status 7 is also used for submerged snorkels. Zombonis are ground vehicles.
		if (z.theZombieType == 17 || z.theZombieType == 16)
			return false;

		bool flying = z.theStatus is AirborneZombieStatus or (int)ZombieStatus.Flying;
		// Balloon prefabs explicitly leave the flying state when their balloon bursts.
		if (z is BalloonZombie)
			return flying;

		return ExtraFlyingZombieIds.Contains(z.theZombieType) || flying
			|| TypeConfiguration.HasZombieCategory(z.theZombieType, ZombieCategory.IsAirZombie);
	}

	public static bool IsVehicleZombie(Zombie z)
	{
		return z != null && (ExtraVehicleZombieIds.Contains(z.theZombieType)
			|| TypeConfiguration.HasZombieCategory(z.theZombieType, ZombieCategory.IsDriverZombie));
	}

	public static bool IsPotatoMine(int theSeedType)
	{
		switch (theSeedType)
		{
		case 4:
		case 1007:
		case 1009:
		case 1010:
		case 1015:
			return true;
		default:
			return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PotatoPlants);
		}
	}

	public static bool IsNut(int theSeedType)
	{
		if (IsTallNut(theSeedType))
		{
			return true;
		}
		switch (theSeedType)
		{
		case 3:
		case 255:
		case 903:
		case 905:
		case 1003:
		case 1004:
		case 1006:
		case 1010:
		case 1012:
		case 1013:
		case 1021:
		case 1029:
			return true;
		default:
			return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.WallNutPlants)
				|| TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.BigNutPlants)
				|| TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PumpkinPlants);
		}
	}

	public static bool IsNut(MixData.PlantType theSeedType) => IsNut((int)theSeedType);

	public static bool IsPlantern(int theSeedType)
	{
		return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PlanternPlants);
	}

	public static bool IsPlantern(MixData.PlantType theSeedType) => IsPlantern((int)theSeedType);

	public static bool IsCaltrop(int theSeedType)
	{
		switch (theSeedType)
		{
		case 17:
		case 906:
		case 1060:
		case 1061:
		case 1062:
		case 1063:
		case 1064:
		case 1074:
		case 1075:
			return true;
		default:
			return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.CaltropPlants)
				|| TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.SpikeRockPlants);
		}
	}

	public static bool IsTallNut(int theSeedType)
	{
		switch (theSeedType)
		{
		case 903:
		case 1027:
		case 1028:
		case 1039:
		case 1073:
			return true;
		default:
			return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.TallNutPlants);
		}
	}

	public static bool IsTangkelp(int theSeedType)
	{
		switch (theSeedType)
		{
		case 15:
		case 1049:
		case 1050:
		case 1051:
		case 1056:
		case 1066:
			return true;
		default:
			return TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.KelpPlants);
		}
	}

	public static bool IsWaterPlant(int theSeedType)
	{
		return IsTangkelp(theSeedType) || IsLily(theSeedType)
			|| TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.WaterPlants);
	}

	public static bool IsWaterPlant(MixData.PlantType theSeedType) => IsWaterPlant((int)theSeedType);

	public static bool IsLily(int theSeedType) => theSeedType == 12 || TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.LilyPlants);
	public static bool IsLily(MixData.PlantType theSeedType) => IsLily((int)theSeedType);
	public static bool IsLily(Plant plant) => plant != null && (plant.isLily || IsLily(plant.thePlantType));
	public static bool IsPot(int theSeedType) => TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PotPlants);
	public static bool IsPot(MixData.PlantType theSeedType) => IsPot((int)theSeedType);
	public static bool IsPot(Plant plant) => plant != null && (plant.isPot || IsPot(plant.thePlantType));
	public static HashSet<MixData.PlantType> RedPlant => new HashSet<MixData.PlantType>(System.Linq.Enumerable.Select(TypeConfiguration.GetPlants(PlantCategory.RedPlant), id => (MixData.PlantType)id));

	public static bool IsBossZombie(int zombieType) => TypeConfiguration.IsBossZombie(zombieType);
	public static bool IsBossZombie(ZombieType zombieType) => TypeConfiguration.IsBossZombie((int)zombieType);
	public static HashSet<ZombieType> LeaderZombies
	{
		get
		{
			var set = new HashSet<ZombieType>();
			foreach (int id in TypeConfiguration.GetZombies(ZombieCategory.LeaderZombies))
				set.Add((ZombieType)id);
			return set;
		}
	}
	public static bool IsPickaxeStar(int seedType) => seedType == 1095 || TypeConfiguration.HasPlantCategory(seedType, PlantCategory.PickaxeStars);
	public static bool IsPickaxeStar(MixData.PlantType seedType) => IsPickaxeStar((int)seedType);
	public static bool IsGargantuar(int zombieType) => zombieType == 23 || zombieType == 38
		|| IsBossZombie(zombieType) || TypeConfiguration.HasZombieCategory(zombieType, ZombieCategory.IsGargantuar);
	public static bool IsGargantuar(ZombieType zombieType) => IsGargantuar((int)zombieType);
	public static bool IsLeaderZombie(int zombieType) => TypeConfiguration.HasZombieCategory(zombieType, ZombieCategory.LeaderZombies);
	public static bool IsLeaderZombie(ZombieType zombieType) => IsLeaderZombie((int)zombieType);
	public static bool UltimateZombie(int zombieType) => TypeConfiguration.HasZombieType(zombieType)
		? TypeConfiguration.HasZombieCategory(zombieType, ZombieCategory.UltimateZombie)
		: zombieType >= 200;
	public static bool UltimateZombie(ZombieType zombieType) => TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.UltimateZombie);
	public static bool BannedInRandomZombies(ZombieType zombieType)
	{
		int id = (int)zombieType;
		if (TypeConfiguration.HasZombieCategory(id, ZombieCategory.IsAirZombie)) return true;
		var board = Board.Instance;
		if (board == null) return false;
		return IsBossZombie(id) || TypeConfiguration.HasZombieCategory(id, ZombieCategory.BannedInRandomZombies)
			|| (TypeConfiguration.HasZombieCategory(id, ZombieCategory.SnowMapOnly) && !MapData_cs.SnowMaps.Contains(board.sceneType));
	}
	public static bool UltiZombie_level(ZombieType zombieType) => TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.UltiZombie_level_a)
		|| TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.UltiZombie_level_b)
		|| TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.UltiZombie_level_c);
	public static bool WaterZombie(ZombieType zombieType) => TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.WaterZombie);
	public static bool IsAirZombie(ZombieType zombieType) => ExtraFlyingZombieIds.Contains((int)zombieType) || TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.IsAirZombie);
	public static bool IsDriverZombie(ZombieType zombieType) => ExtraVehicleZombieIds.Contains((int)zombieType) || TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.IsDriverZombie);
	public static Dictionary<int, int> AmphibiousZombieToWater => TypeConfiguration.ToWater;
	public static Dictionary<int, int> AmphibiousZombieToLand => TypeConfiguration.ToLand;

    public static bool IsBigZombie(ZombieType type) => IsGargantuar(type)
        || TypeConfiguration.HasZombieCategory((int)type, ZombieCategory.IsDriverZombie)
        || TypeConfiguration.HasZombieCategory((int)type, ZombieCategory.BigZombie);

    public static string GetZombieName(ZombieType type)
    {
        return type.ToString();
    }

}

