using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using UnityEngine;
using UnityEngine.U2D.Animation;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round7ClimateTests
{
    public static void Run()
    {
        Require(RegisteredPlant(35).TryGetComponent<PineFurnace>(out _)
            && RegisteredPlant(36).TryGetComponent<SpruceShooter>(out _)
            && RegisteredPlant(38).TryGetComponent<WaterAloes>(out _)
            && RegisteredPlant(993).TryGetComponent<HypnoCattailGirl>(out _),
            "E11 NightSnow and Spine plant IDs must resolve to their authored prefabs.");
        Require(RegisteredPlant(35).GetComponent<Animator>().runtimeAnimatorController != null
            && RegisteredPlant(36).GetComponent<Animator>().runtimeAnimatorController != null,
            "E11 Pine Furnace and Spruce Shooter need their authored animation controllers.");
        Require(RegisteredPlant(38).GetComponentsInChildren<SpriteSkin>(true).Any(skin =>
            skin.rootBone != null && skin.boneTransforms.Length > 0 && skin.boneTransforms.All(bone => bone != null)),
            "E11 Water Aloes needs a connected SpriteSkin rig.");
        var spine = RegisteredPlant(993).GetComponentInChildren<SkeletonAnimation>(true);
        Require(spine != null && spine.skeletonDataAsset != null,
            "E11 Hypno Cattail Girl needs authored Spine skeleton data.");
        Debug.Log("[E11 CLIMATE EDIT PASS] Real NightSnow and Spine prefabs registered with authored animation and rig bindings.");
    }

    public static IEnumerator RunLive()
    {
        using var world = new Fixture();
        var furnace = world.Place<PineFurnace>(35, 6, 2);
        var lantern = world.Place<Plantern>(20, 7, 3);
        var spruce = world.Place<SpruceShooter>(36, 1, 1);
        var aloe = world.Place<WaterAloes>(38, 2, 4);
        var cattail = world.Place<HypnoCattailGirl>(993, 1, 4);
        var warmedPlant = world.Place<Plant>(3, 7, 1);
        var coldPlant = world.Place<Plant>(3, 4, 1);
        // Let the existing runtime coordinator populate light/warmth from the live board.
        EvolutionModeDirector.SetFogEnabled(true);
        EvolutionModeDirector.SetSnowEnvironmentActive(true);
        yield return null;
        yield return null;

        Require(EvolutionFogSystem.IsFogVisuallyObscuring
            && Grid3x3(lantern.thePlantColumn, lantern.thePlantRow, EvolutionFogSystem.GetLightLevel)
            && EvolutionFogSystem.IsCellIlluminated(8, 4) && !EvolutionFogSystem.IsCellIlluminated(9, 3),
            "E11 live Plantern must light a 3x3 area in the fog.");
        Require(Grid3x3(furnace.thePlantColumn, furnace.thePlantRow, EvolutionSnowSystem.GetWarmthLevel)
            && EvolutionSnowSystem.GetWarmthLevel(4, 2) == 0,
            "E11 live Pine Furnace must provide a 3x3 warmth area.");
        EvolutionSnowSystem.Tick(20f);
        Require(EvolutionSnowSystem.GetFrostLevel(warmedPlant) == 0f
            && EvolutionSnowSystem.GetFrostLevel(spruce) == 0f
            && EvolutionSnowSystem.GetFrostLevel(aloe) == 0f,
            "E11 a warm plant and distant NightSnow plants must remain unfrosted.");
        Require(EvolutionSnowSystem.GetFrostLevel(coldPlant) >= 50f && coldPlant.thePlantSpeed == .75f,
            "E11 a cold ordinary plant must accumulate frost and slow down.");
        EvolutionSnowSystem.Tick(16f);
        Require(EvolutionSnowSystem.GetFrostLevel(coldPlant) >= 90f && coldPlant.thePlantSpeed == .5f,
            "E11 severe frost must reduce speed further.");
        EvolutionModeDirector.SetSnowEnvironmentActive(false);
        Require(EvolutionSnowSystem.GetFrostLevel(coldPlant) == 0f && coldPlant.thePlantSpeed == 1f,
            "E11 switching extreme cold off must remove frost and restore slowed movement.");

        world.Place<Blover>(22, 1, 2);
        float deadline = Time.realtimeSinceStartup + 4f;
        while (EvolutionFogSystem.IsFogVisuallyObscuring && Time.realtimeSinceStartup < deadline)
            yield return null;
        float remaining = EvolutionFogSystem.RemainingClearSeconds;
        Require(remaining > 29f && remaining <= 30f && !EvolutionFogSystem.IsFogVisuallyObscuring,
            $"E11 the real Blover animation must temporarily clear the fog for 30s, remaining={remaining:F3}.");
        EvolutionFogSystem.Tick(remaining - .1f);
        Require(!EvolutionFogSystem.IsFogVisuallyObscuring && EvolutionFogSystem.IsCellIlluminated(9, 3),
            "E11 fog must stay clear until the Blover timer expires.");
        EvolutionFogSystem.Tick(.2f);
        Require(EvolutionFogSystem.IsFogVisuallyObscuring && !EvolutionFogSystem.IsCellIlluminated(9, 3)
            && EvolutionFogSystem.IsCellIlluminated(8, 3), "E11 fog must return while Plantern stays lit.");
        EvolutionModeDirector.SetFogEnabled(false);

        world.SpawnTarget(1);
        world.SpawnTarget(4);
        spruce.thePlantAttackCountDown = -1f;
        aloe.thePlantAttackCountDown = -1f;
        cattail.thePlantAttackCountDown = -1f;
        var spine = cattail.GetComponentInChildren<SkeletonAnimation>();
        Require(spine != null && spine.valid && spine.Skeleton.Bones.Count > 0,
            "E11 real Spine skeleton must initialize in PlayMode.");
        bool spineAttacked = false;
        bool sawSpruceProjectile = false;
        bool sawAloeProjectile = false;
        bool sawCattailProjectile = false;
        deadline = Time.realtimeSinceStartup + 6f;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            spineAttacked |= spine.AnimationState.GetCurrent(0)?.Animation?.Name == "attack";
            foreach (var bullet in world.Board.bulletArray)
            {
                if (bullet == null)
                    continue;
                sawSpruceProjectile |= bullet.theBulletRow == 1 && bullet.theBulletType == 127;
                sawAloeProjectile |= bullet.theBulletRow == 4 && bullet.TryGetComponent<Port41LobbedBulletMover>(out _);
                sawCattailProjectile |= bullet.theBulletRow == 4 && bullet.theBulletType == 13;
            }
            if (spineAttacked && sawSpruceProjectile && sawAloeProjectile && sawCattailProjectile)
                break;
        }
        Require(spineAttacked && sawSpruceProjectile && sawAloeProjectile && sawCattailProjectile,
            $"E11 actual attacks: Spruce={sawSpruceProjectile}, Aloes={sawAloeProjectile}, " +
            $"Cattail={sawCattailProjectile}, Spine attack={spineAttacked}.");
        Require(aloe.GetComponentsInChildren<SpriteSkin>().Any(skin => skin.HasCurrentDeformedVertices()),
            "E11 Water Aloes' actual SpriteSkin must produce deformed vertices.");
        Require(spine.TryGetComponent<MeshFilter>(out var mesh) && mesh.sharedMesh != null
            && mesh.sharedMesh.vertexCount > 0, "E11 the live Spine visual must produce a mesh.");
        Debug.Log("[E11 CLIMATE LIVE PASS] Live Plantern, 30s Blover timer, Pine Furnace warmth, snow immunity and thaw; " +
            "real Spruce and Aloes attack events, SpriteSkin deformation and Spine attack/mesh.");
    }

    private static GameObject RegisteredPlant(int id)
    {
        var prefab = GameAPP.plantPrefab[id];
        Require(prefab != null, $"E11 missing plant prefab {id}.");
        return prefab;
    }

    private static bool Grid3x3(int column, int row, Func<int, int, int> value)
    {
        for (int x = column - 1; x <= column + 1; x++)
            for (int y = row - 1; y <= row + 1; y++)
                if (value(x, y) <= 0)
                    return false;
        return true;
    }

    private sealed class Fixture : IDisposable
    {
        private readonly GameObject root = new GameObject("E11 climate fixture");
        private readonly Board previousBoard = Board.Instance;
        private readonly GameObject previousBoardObject = GameAPP.board;
        private readonly GameObject previousGame = GameAPP.gameAPP;
        private readonly GameObject previousCanvasUp = GameAPP.canvasUp;
        private readonly Mouse previousMouse = Mouse.Instance;
        private readonly CreateZombie previousZombieFactory = CreateZombie.Instance;
        private readonly CreateBullet previousBulletFactory = CreateBullet.Instance;
        private readonly CreatePlant previousPlantFactory = CreatePlant.Instance;
        private readonly CreateCoin previousCoinFactory = CreateCoin.Instance;
        private readonly Port41RuntimeCoordinator previousCoordinator = Port41RuntimeCoordinator.Instance;
        private readonly List<SoundCtrl> previousSounds = GameAPP.sound;
        private readonly UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
        private readonly int previousStatus = GameAPP.theGameStatus;
        private readonly int previousDifficulty = GameAPP.difficulty;
        private readonly int previousBoardType = GameAPP.theBoardType;
        private readonly int previousBoardLevel = GameAPP.theBoardLevel;
        public readonly Board Board;

        public Fixture()
        {
            EvolutionFogSystem.ResetForTests();
            EvolutionSnowSystem.ResetForTests();
            GameAPP.theBoardType = 0;
            GameAPP.theBoardLevel = 1;
            GameAPP.theGameStatus = 0;
            GameAPP.difficulty = 2;
            GameAPP.sound = new List<SoundCtrl>();
            GameAPP.gameAPP = root;
            GameAPP.canvasUp = new GameObject("Dormant tutorial");
            GameAPP.canvasUp.transform.SetParent(root.transform, false);
            GameAPP.canvasUp.SetActive(false);
            GameAPP.board = new GameObject("Board");
            GameAPP.board.transform.SetParent(root.transform, false);
            Board = GameAPP.board.AddComponent<Board>();
            Board.enabled = false;
            Mouse.Instance.enabled = false;
            for (int i = 0; i < 2 + Board.roadNum; i++)
                new GameObject("Lane plane").transform.SetParent(Board.transform, false);
            for (int column = 0; column < Board.boxType.GetLength(0); column++)
                Board.boxType[column, 4] = 1;
            Board.roadType[4] = 1;
            if (previousCoordinator == null)
                root.AddComponent<Port41RuntimeCoordinator>();
        }

        public T Place<T>(int id, int column, int row) where T : Plant
        {
            var instance = Board.createPlant.SetPlant(column, row, id);
            Require(instance != null && instance.TryGetComponent<T>(out _),
                $"E11 plant factory must place {id} at ({column}, {row}).");
            var plant = instance.GetComponent<T>();
            plant.thePlantSpeed = 1f;
            if (plant is Shooter)
                plant.thePlantAttackCountDown = float.MaxValue;
            return plant;
        }

        public void SpawnTarget(int row)
        {
            var instance = Board.createZombie.SetZombie(0, row, 0, 6.8f);
            Require(instance != null, $"E11 missing live target in row {row}.");
            var zombie = instance.GetComponent<Zombie>();
            zombie.theHealth = 1500f;
            zombie.theMaxHealth = 1500;
        }

        public void Dispose()
        {
            EvolutionModeDirector.SetFogEnabled(false);
            EvolutionModeDirector.SetSnowEnvironmentActive(false);
            EvolutionFogSystem.ResetForTests();
            EvolutionSnowSystem.ResetForTests();
            foreach (var sound in GameAPP.sound.ToArray())
                if (sound != null)
                    Object.DestroyImmediate(sound.gameObject);
            Object.DestroyImmediate(root);
            Board.Instance = previousBoard;
            GameAPP.board = previousBoardObject;
            GameAPP.gameAPP = previousGame;
            GameAPP.canvasUp = previousCanvasUp;
            Mouse.Instance = previousMouse;
            CreateZombie.Instance = previousZombieFactory;
            CreateBullet.Instance = previousBulletFactory;
            CreatePlant.Instance = previousPlantFactory;
            CreateCoin.Instance = previousCoinFactory;
            Port41RuntimeCoordinator.Instance = previousCoordinator;
            GameAPP.sound = previousSounds;
            GameAPP.theGameStatus = previousStatus;
            GameAPP.difficulty = previousDifficulty;
            GameAPP.theBoardType = previousBoardType;
            GameAPP.theBoardLevel = previousBoardLevel;
            UnityEngine.Random.state = previousRandom;
        }
    }
}
