using UnityEngine;
using PlantType = MixData.PlantType;

public partial class TypeMgr : MonoBehaviour
{
    public static bool BigNut(PlantType theSeedType) => BigNut((int)theSeedType);
    public static bool BigNut(int theSeedType) => TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.BigNutPlants);
    public static bool BigZombie(ZombieType theZombieType) => IsBigZombie(theZombieType);
    public static bool IsDriverZombie(int zombieType) => IsDriverZombie((ZombieType)zombieType);
    public static bool WaterZombie(int zombieType) => WaterZombie((ZombieType)zombieType);
    public static bool UncrashablePlant(int plantType) => TypeConfiguration.HasPlantCategory(plantType, PlantCategory.UncrashablePlants);
    public static bool IsCaltrop(PlantType theSeedType) => IsCaltrop((int)theSeedType);
    public static bool DoubleBoxPlants(PlantType thePlantType) => DoubleBoxPlants((int)thePlantType);
    public static bool DoubleBoxPlants(int thePlantType) => TypeConfiguration.HasPlantCategory(thePlantType, PlantCategory.DoubleBoxPlants);
    public static bool EliteZombie(ZombieType theZombieType) => TypeConfiguration.HasZombieCategory((int)theZombieType, ZombieCategory.EliteZombie);
    public static bool FlyingPlants(PlantType thePlantType) => FlyingPlants((int)thePlantType);
    public static bool FlyingPlants(int thePlantType) => TypeConfiguration.HasPlantCategory(thePlantType, PlantCategory.FlyingPlants);

    public static void GetPlantTag(Plant plant)
    {
        if (plant == null) return;
        plant.isPot = IsPot(plant.thePlantType);
        plant.isLily = IsLily(plant.thePlantType);
        plant.isPumpkin = IsPumpkin(plant.thePlantType);
        plant.isFly = FlyingPlants(plant.thePlantType);
    }

    public static bool IsAirShipZombie(ZombieType theZombieType) => TypeConfiguration.HasZombieCategory((int)theZombieType, ZombieCategory.IsAirShipZombie);
    public static bool IsClassicPlant(PlantType thePlantType) => TypeConfiguration.HasPlantCategory((int)thePlantType, PlantCategory.ClassicPlant);
    public static bool IsFirePlant(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.FirePlants);
    public static bool IsIcePlant(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.IcePlants);
    public static bool IsMagnetPlants(PlantType thePlantType) => TypeConfiguration.HasPlantCategory((int)thePlantType, PlantCategory.MagnetPlants);
    public static bool IsPuff(PlantType theSeedType) => IsPuff((int)theSeedType);
    public static bool IsPuff(int theSeedType) => TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PuffPlants);
    public static bool IsPumpkin(PlantType theSeedType) => IsPumpkin((int)theSeedType);
    public static bool IsPumpkin(int theSeedType) => TypeConfiguration.HasPlantCategory(theSeedType, PlantCategory.PumpkinPlants);
    public static bool IsPurplePlant(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.PurplePlants);
    public static bool IsSmallRangeLantern(PlantType theSeedType) => IsTorch(theSeedType)
        || TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.SmallPlanternPlants);
    public static bool IsSnowPlant(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.SnowSources) || TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.SnowExtras);
    public static bool IsSpickRock(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.SpikeRockPlants);
    public static bool IsTorch(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.TorchPlants);
    public static bool IsVirtualPlant(PlantType theSeedType) => TypeConfiguration.HasPlantCategory((int)theSeedType, PlantCategory.VirtualPlants);
    public static bool NotRandomBungiZombie(ZombieType theZombieType) => TypeConfiguration.HasZombieCategory((int)theZombieType, ZombieCategory.NotRandomBungiZombie);
    public static bool UltiZombie_level_water(ZombieType zombieType) => TypeConfiguration.HasZombieCategory((int)zombieType, ZombieCategory.UltieZombie_level_water);
    public static bool UmbrellaPlants(PlantType thePlantType) => TypeConfiguration.HasPlantCategory((int)thePlantType, PlantCategory.UmbrellaPlants);
    public static bool UncrashablePlant(Plant plant) => plant != null && TypeConfiguration.HasPlantCategory(plant.thePlantType, PlantCategory.UncrashablePlants);
    public static bool UselessHypnoZombie(ZombieType theZombieType) => TypeConfiguration.HasZombieCategory((int)theZombieType, ZombieCategory.UselessHypnoZombie);
    public static bool IsSquash(PlantType theSeedType) => IsSquash((int)theSeedType);
    public static bool IsSquash(int theSeedType) => theSeedType is 13 or 248 or 902 or 965 or 1054 or 1057 or 1059 or 1228 or 1229 or 1250 or 1253 or 1343 or 1344 or 1345 or 1351 or 1354 or 1363 or 1366 or 1378 or 1390 or 1441 or 1463 or 1494 or 1495 or 1501 or 1502 or 1503 or 1520 or 5008;
    public static bool IsWheat(int theSeedType) => theSeedType == 253;
}
