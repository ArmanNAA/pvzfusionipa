using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    public class EntityManager : Singleton<EntityManager>
    {
        private static readonly int almanacIdle = Animator.StringToHash("idle");
        private static readonly int almanacSpeed = Animator.StringToHash("Speed");

        public Dictionary<PlantType, GameObject> plantPrefabs;
        public Dictionary<PlantType, Sprite> plantPreviews;
        public Dictionary<PlantType, PlantDataAsset> plantDatas = new Dictionary<PlantType, PlantDataAsset>();
        public Dictionary<ZombieType, GameObject> zombiePrefabs;
        public Dictionary<ZombieType, Sprite> zombiePreviews;
        public Dictionary<ZombieType, ZombieDataAsset> zombieDatas = new Dictionary<ZombieType, ZombieDataAsset>();
        public Dictionary<BulletType, GameObject> bulletPrefabs;
        private readonly Dictionary<(PlantType incoming, PlantType existing), PlantType> fusionRecipes =
            new Dictionary<(PlantType, PlantType), PlantType>();

        public EntityManager()
        {
            plantPrefabs = Lawnf.GetDict<PlantType, GameObject>("gameentity/plant/_prefabs/", false);
            plantPreviews = Lawnf.GetDict<PlantType, Sprite>("gameentity/plant/_previews/", false);
            zombiePrefabs = Lawnf.GetDict<ZombieType, GameObject>("gameentity/zombie/prefabs/", false);
            zombiePreviews = Lawnf.GetDict<ZombieType, Sprite>("gameentity/zombie/previews/", false);
            bulletPrefabs = Lawnf.GetDict<BulletType, GameObject>("gameentity/bullet/prefabs/", false,
                type => type == BulletType.Bullet_Pea ? "Bullet_pea" : null);

            InitPlantData();
            InitZombieData();

            PlantFusionRecipes recipes = Resources.Load<PlantFusionRecipes>("second/data/PlantFusionRecipes");
            if (recipes != null && recipes.recipes != null)
            {
                foreach (PlantFusionRecipes.Recipe r in recipes.recipes)
                {
                    fusionRecipes[(r.incoming, r.existing)] = r.result;
                    if (r.unordered)
                        fusionRecipes[(r.existing, r.incoming)] = r.result;
                }
            }
        }

        private void InitPlantData()
        {
            PlantDataAsset[] assets = Resources.LoadAll<PlantDataAsset>("second/data/entitydata/plantdata");
            if (assets != null)
            {
                foreach (PlantDataAsset a in assets)
                {
                    if (a != null)
                        plantDatas[a.thePlantType] = a;
                }
            }
        }

        private void InitZombieData()
        {
            ZombieDataAsset[] assets = Resources.LoadAll<ZombieDataAsset>("second/data/entitydata/zombiedata");
            if (assets != null)
            {
                foreach (ZombieDataAsset a in assets)
                {
                    if (a != null)
                        zombieDatas[a.theZombieType] = a;
                }
            }
        }

        internal bool TryGetFusionResult(PlantType incoming, PlantType existing, out PlantType result)
        {
            return fusionRecipes.TryGetValue((incoming, existing), out result);
        }

        internal bool HasPlantDefinition(PlantType plantType)
        {
            return plantPrefabs != null &&
                   plantPrefabs.TryGetValue(plantType, out GameObject prefab) &&
                   prefab != null &&
                   prefab.TryGetComponent<PlantEntity>(out _);
        }

        public Vector3 GetPlantPosition(int column, int row)
        {
            return GridManager.Instance != null
                ? GridManager.Instance.GetPositionFromGrid(column, row).Add(y: -0.30f)
                : Vector3.zero;
        }

        public Vector3 GetZombiePosition(float x, int row)
        {
            float y = GridManager.Instance != null ? GridManager.Instance.GetYFromRow(row) : 0f;
            return new Vector3(x, y - 0.40f, 0f);
        }

        public PlantEntity CreatePlant(Board board, PlantType thePlantType, int theColumn, int theRow)
        {
            if (board == null || !board.TryGetGrid(theColumn, theRow, out Grid grid))
                return null;
            if (!grid.TryResolvePlantPlacement(thePlantType, out PlantType resolved, out PlantEntity replaced, null))
                return null;
            return CreateResolvedPlant(board, resolved, theColumn, theRow, replaced, null);
        }

        internal bool CanMovePlant(PlantEntity plant)
        {
            if (plant == null || !plant.isActiveAndEnabled || plant.IsDead || plant.board == null)
                return false;
            if (!plant.board.TryGetGrid(plant.theColumn, plant.theRow, out Grid grid) ||
                grid.plants == null || !grid.plants.Contains(plant))
                return false;

            PlaceLayer layer = PlantPlacementRules.GetPlaceLayer(plant.thePlantType);
            if (layer == PlaceLayer.Pot || layer == PlaceLayer.LilyPad)
            {
                foreach (PlantEntity other in grid.plants)
                {
                    if (other != null && other != plant && !other.IsDead && !other.isBeingGrabbed)
                        return false;
                }
            }
            return true;
        }

        internal bool TryResolvePlantMove(PlantEntity plant, int column, int row, out PlantType result, out PlantEntity replaced)
        {
            result = default;
            replaced = null;
            if (!CanMovePlant(plant) || plant.board == null || !plant.board.TryGetGrid(column, row, out Grid targetGrid))
                return false;
            return targetGrid.TryResolvePlantPlacement(plant.thePlantType, out result, out replaced, plant);
        }

        public PlantEntity MovePlant(PlantEntity plant, int column, int row)
        {
            if (!CanMovePlant(plant) || plant.board == null || !plant.board.TryGetGrid(column, row, out Grid targetGrid))
                return null;
            if (!targetGrid.TryResolvePlantPlacement(plant.thePlantType, out PlantType result, out PlantEntity replaced, plant))
                return null;

            if (result != plant.thePlantType || replaced != null)
            {
                PlantEntity created = CreateResolvedPlant(plant.board, result, column, row, replaced, plant);
                if (created != null)
                    return created;
                return null;
            }

            Vector3 oldPos = plant.transform.position;
            Vector3 newPos = GetPlantPosition(column, row);
            plant.board.UnregisterPlant(plant);
            plant.theColumn = column;
            plant.theRow = row;
            plant.transform.position = newPos;
            if (plant.TryGetComponent(out Rigidbody2D rb))
                rb.position = newPos;
            plant.board.RegisterPlant(plant);
            plant.Visual?.SetSortingOrder();
            plant.NotifyMoved(newPos - oldPos);
            ParticleManager.Instance?.CreateParticle(plant.board, ParticleType.PlantDirt, row, newPos);
            GameAPP.audioManager?.PlaySound(SoundType.SetPlant, 0.5f);
            return plant;
        }

        internal PlantEntity CreateResolvedPlant(Board board, PlantType result, int theColumn, int theRow, PlantEntity replaced, PlantEntity moving = null)
        {
            if (plantPrefabs == null || !plantPrefabs.TryGetValue(result, out GameObject prefab) || prefab == null)
                throw new InvalidOperationException($"Missing plant prefab for {result}");
            if (!prefab.TryGetComponent<PlantEntity>(out _))
                throw new InvalidOperationException($"Plant prefab for {result} missing PlantEntity");

            Vector3 pos = GetPlantPosition(theColumn, theRow);
            if (replaced != null && replaced.thePlantType == result &&
                (result == PlantType.Wallnut || result == PlantPlacementRules.Tallnut || result == PlantPlacementRules.Pumpkin))
            {
                if (replaced.TryGetEntityComponent(out HealthComponent repHealth))
                    repHealth.Recover(repHealth.MaxHealth);
                ParticleManager.Instance?.CreateParticle(board, ParticleType.PlantDirt, theRow, pos);
                GameAPP.audioManager?.PlaySound(SoundType.SetPlant, 0.5f);
                return replaced;
            }

            GameObject instance = UnityEngine.Object.Instantiate(prefab, board.transform);
            PlantEntity plant = instance.GetComponent<PlantEntity>();
            plant.thePlantType = result;
            plant.board = board;
            plant.theColumn = theColumn;
            plant.theRow = theRow;
            plant.team = Team.Player;
            plant.transform.position = pos;
            if (plant.Visual != null)
            {
                Vector3 localPos = plant.Visual.transform.localPosition;
                plant.Visual.transform.localPosition = localPos;
                plant.Visual.SetSortingOrder();
            }

            plant.Speed = UnityEngine.Random.Range(0.95f, 1.05f);
            if (plantDatas.TryGetValue(result, out PlantDataAsset data) && data != null)
                data.CreateRunTimeData(plant);

            bool shouldSleep = PlantPlacementRules.IsMushroom(result) && !board.IsNight;
            if (replaced != null && PlantPlacementRules.IsMushroom(replaced.thePlantType))
                shouldSleep = replaced.isAsleep;
            plant.SetSleeping(shouldSleep);

            if (moving != null && moving != replaced)
                moving.Die();
            if (replaced != null)
                replaced.Die();

            board.RegisterPlant(plant);
            plant.InitText();
            plant.OnRegister();
            plant.Notice(NoticeType.PlantPlaced);

            ParticleManager.Instance?.CreateParticle(board, ParticleType.PlantDirt, theRow, pos);
            GameAPP.audioManager?.PlaySound(SoundType.SetPlant, 0.5f);
            return plant;
        }

        public ZombieEntity CreateZombie(Board board, ZombieType zombieType, int theColumn, int theRow)
        {
            float x = GridManager.Instance != null ? GridManager.Instance.GetXFromColumn(theColumn) : 0f;
            return CreateZombie(board, zombieType, x, theRow);
        }

        public ZombieEntity CreateZombie(Board board, ZombieType theZombieType, float x, int theRow)
        {
            if (board == null || zombiePrefabs == null || !zombiePrefabs.TryGetValue(theZombieType, out GameObject prefab) || prefab == null)
                throw new InvalidOperationException($"Missing zombie prefab for {theZombieType}");

            Vector3 pos = GetZombiePosition(x, theRow);
            GameObject go = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity, board.transform);
            if (!go.TryGetComponent(out ZombieEntity zombie))
                throw new InvalidOperationException($"Zombie prefab {theZombieType} missing ZombieEntity");

            zombie.theZombieType = theZombieType;
            zombie.board = board;
            zombie.theRow = theRow;
            zombie.theColumn = GridManager.Instance != null ? GridManager.Instance.GetColumnFromX(x) : 0;
            zombie.team = Team.AI;
            zombie.Speed = UnityEngine.Random.Range(1f, 1.5f);

            Animator zAnim = zombie.Animator;
            if (zAnim != null && zAnim.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter p in zAnim.parameters)
                {
                    if (p.name == "WalkVariant")
                    {
                        int v = UnityEngine.Random.Range(0, 2);
                        if (p.type == AnimatorControllerParameterType.Int) zAnim.SetInteger(p.nameHash, v);
                        else zAnim.SetFloat(p.nameHash, v);
                    }
                    else if (p.name == "IdleVariant")
                    {
                        int v = UnityEngine.Random.Range(0, 4);
                        if (p.type == AnimatorControllerParameterType.Int) zAnim.SetInteger(p.nameHash, v);
                        else zAnim.SetFloat(p.nameHash, v);
                    }
                }
            }
            if (zombie.Visual != null)
                zombie.Visual.transform.localPosition = Vector3.zero;

            if (zombieDatas.TryGetValue(theZombieType, out ZombieDataAsset data) && data != null)
                data.CreateRunTimeData(zombie);

            board.zombies.Add(zombie);
            zombie.InitHealth();
            zombie.OnRegister();
            zombie.Visual?.SetSortingOrder();
            return zombie;
        }

        public BulletEntity CreateBullet(Board board, BulletType bulletType, int theRow, Vector3 position)
        {
            if (board == null || board.bulletPoolManager == null ||
                board.bulletPoolManager.pools == null ||
                !board.bulletPoolManager.pools.TryGetValue(bulletType, out UnityEngine.Pool.ObjectPool<BulletEntity> pool))
            {
                throw new InvalidOperationException($"Missing bullet pool for {bulletType}");
            }

            BulletEntity bullet = pool.Get();
            bullet.pool = pool;
            bullet.bulletType = bulletType;
            bullet.board = board;
            bullet.theRow = theRow;
            bullet.theColumn = GridManager.Instance != null ? GridManager.Instance.GetColumnFromX(position.x) : 0;
            bullet.team = Team.Player;
            bullet.transform.position = position;
            if (bullet.rb != null)
                bullet.rb.position = position;
            bullet.InitData();
            bullet.Visual?.SetSortingOrder();
            if (!board.bullets.Contains(bullet))
                board.bullets.Add(bullet);
            bullet.OnRegister();
            return bullet;
        }

        public GameObject SetPlantInAlmanac(PlantType type, RectTransform anchor)
        {
            if (plantPrefabs != null && plantPrefabs.TryGetValue(type, out GameObject prefab) && prefab != null)
                return SetEntityInAlmanac(prefab, anchor);
            return null;
        }

        public GameObject SetZombieInAlmanac(ZombieType type, RectTransform anchor)
        {
            if (zombiePrefabs != null && zombiePrefabs.TryGetValue(type, out GameObject prefab) && prefab != null)
                return SetEntityInAlmanac(prefab, anchor);
            return null;
        }

        internal GameObject SetZombieInAlmanac(ZombieType type, Transform parent, Vector3 position, int sortingOrder)
        {
            if (zombiePrefabs == null || !zombiePrefabs.TryGetValue(type, out GameObject prefab) || prefab == null)
                return null;
            int layerId = SortingLayer.NameToID("Default");
            GameObject preview = SetEntityInAlmanac(prefab, parent, layerId, sortingOrder);
            if (preview != null)
                preview.transform.position = position;
            return preview;
        }

        private static GameObject SetEntityInAlmanac(GameObject prefab, RectTransform anchor)
        {
            if (prefab == null || anchor == null) return null;
            Canvas canvas = anchor.GetComponentInParent<Canvas>();
            Canvas rootCanvas = canvas != null ? canvas.rootCanvas : null;
            int sortingLayerId = rootCanvas != null ? rootCanvas.sortingLayerID : 0;
            int sortingOrder = rootCanvas != null ? rootCanvas.sortingOrder + 5 : 5;
            return SetEntityInAlmanac(prefab, anchor, sortingLayerId, sortingOrder);
        }

        private static GameObject SetEntityInAlmanac(GameObject prefab, Transform parent, int sortingLayerId, int sortingOrder)
        {
            GameObject root = new GameObject(prefab.name + "_Preview", typeof(SortingGroup));
            if (parent != null)
            {
                root.transform.SetParent(parent, false);
                root.layer = parent.gameObject.layer;
            }
            root.transform.localPosition = Vector3.zero;

            SortingGroup sg = root.GetComponent<SortingGroup>();
            sg.sortingLayerID = sortingLayerId;
            sg.sortingOrder = sortingOrder;
            sg.sortAtRoot = true;

            GameObject model = UnityEngine.Object.Instantiate(prefab, root.transform, false);
            model.name = "Preview";
            model.transform.localPosition = Vector3.zero;
            SetLayerRecursively(model, root.layer);

            foreach (MonoBehaviour mb in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb is GameEntity || mb is EntityVisual)
                    UnityEngine.Object.Destroy(mb);
            }
            foreach (Collider2D col in model.GetComponentsInChildren<Collider2D>(true))
                UnityEngine.Object.Destroy(col);
            foreach (Rigidbody2D rb in model.GetComponentsInChildren<Rigidbody2D>(true))
                rb.simulated = false;

            ShowAlmanacEntity(root, model).Forget();
            return root;
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            Transform t = obj.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }

        private static async UniTask ShowAlmanacEntity(GameObject root, GameObject model)
        {
            if (model == null) return;
            foreach (Animator anim in model.GetComponentsInChildren<Animator>(true))
            {
                if (anim == null || anim.runtimeAnimatorController == null || !anim.isActiveAndEnabled) continue;
                anim.applyRootMotion = false;
                anim.fireEvents = false;
                anim.updateMode = AnimatorUpdateMode.UnscaledTime;
                foreach (AnimatorControllerParameter p in anim.parameters)
                {
                    if (p.nameHash == almanacSpeed)
                        anim.SetFloat(almanacSpeed, 1f);
                }
                if (anim.HasState(0, almanacIdle))
                    anim.Play(almanacIdle, 0, 0f);
                anim.Update(0f);
            }
            await UniTask.NextFrame(CancellationToken.None);
            if (root != null) root.SetActive(true);
        }
    }
}
