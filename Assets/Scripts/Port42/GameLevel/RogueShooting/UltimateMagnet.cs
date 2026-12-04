using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using UI;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class UltimateMagnet : BaseConfig
    {
        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)944;
            public override string Title => "质变：万磁王";
            public override string Description => "吸引范围内的僵尸即使没有铁器，也能提供额外铁桶。";
            public override Quality Rarity => Quality.diamond;
            public override int MaxCount => 1;
            public override float AppearWeight => 0.05f;

            public override void OnGet()
            {
                TravelMgr.Instance?.GetNormalBuff(AdvBuff.Shooting_万磁王质变);
            }
        }

        private class UniqueBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)944;
            public override string Title => "强化：吸引";
            public override string Description => "自生成的铁器数量+1";
            public override Quality Rarity => Quality.gold;
            public override float AppearWeight => 0.33f;

            public override void OnGet()
            {
                SafeModify(p => p.AddShootingLevel(1));
            }
        }

        private static readonly MethodInfo AttractItemMethod =
            typeof(global::UltimateMagnet).GetMethod("AttrackItem", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public override PlantType PlantType => (PlantType)944;

        public override string Role => "输出/辅助";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new DamageBuff(PlantType),
            new SpeedBuff(PlantType),
            new UniqueBuff(),
            new SuperBuff()
        };

        public override async void ReinforcePlant(Plant plant)
        {
            if (plant is not global::UltimateMagnet magnet) return;

            plant.ModifyDamage(14, 9f, false, null);
            var prefab = Resources.Load<GameObject>("items/Bucket");
            if (AttractItemMethod == null || prefab == null || !prefab.TryGetComponent(out Bucket bucketPrefab))
                return;
            CancellationToken token = plant.GetCancellationTokenOnDestroy();
            float timer = 1f;

            while (plant != null && !token.IsCancellationRequested)
            {
                try
                {
                    await UniTask.Yield(token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (plant == null || token.IsCancellationRequested)
                {
                    break;
                }

                if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || !plant.IsPlantActive())
                    continue;

                timer -= Time.deltaTime * plant.GetAttributeSpeed();
                if (timer <= 0f)
                {
                    timer = 1.5f;
                    ShootingAttrackVoid(magnet, bucketPrefab, token).Forget();
                }
            }
        }

        private static async UniTask ShootingAttrackVoid(global::UltimateMagnet magnet, Bucket prefab, CancellationToken token)
        {
            if (magnet == null || magnet.board == null) return;

            if (Lawnf.TravelAdvanced(AdvBuff.Shooting_万磁王质变) && FindAttractionTarget(magnet) is Zombie zombie)
                AttractBucket(magnet, prefab, zombie.transform.position, zombie.theZombieRow);

            for (int i = 0; i <= magnet.GetShootingLevel(); i++)
            {
                if (i > 0 && await UniTask.Delay(200, cancellationToken: token).SuppressCancellationThrow())
                    return;
                if (magnet == null || magnet.board == null || token.IsCancellationRequested ||
                    GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame || !magnet.IsPlantActive())
                    return;

                AttractBucket(magnet, prefab, magnet.transform.position + Vector3.up, magnet.thePlantRow);
            }
        }

        private static Zombie FindAttractionTarget(global::UltimateMagnet magnet)
        {
            int light = magnet.GetLightLevel();
            float range = Lawnf.TravelAdvanced(27) ? 7.5f : light switch { >= 3 => 7f, 2 => 6f, 1 => 5f, _ => 2f };
            int rows = light >= 3 ? 5 : light == 2 ? 4 : 3;
            Vector2 origin = magnet.transform.position + Vector3.up * .5f;
            Zombie closest = null;
            float nearestDistance = range * range;
            foreach (Zombie zombie in Lawnf.GetAllZombies(magnet.board))
            {
                if (zombie == null || !zombie.Alive || zombie.isMindControlled ||
                    Mathf.Abs(zombie.theZombieRow - magnet.thePlantRow) > rows)
                    continue;
                float distance = ((Vector2)zombie.transform.position - origin).sqrMagnitude;
                if (distance > nearestDistance) continue;
                closest = zombie;
                nearestDistance = distance;
            }
            return closest;
        }

        private static void AttractBucket(global::UltimateMagnet magnet, Bucket prefab, Vector3 position, int row)
        {
            var bucket = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity, magnet.board.transform);
            bucket.theBucketType = BucketType.Bucket;
            bucket.ultimag = true;
            bucket.magnetShroom = magnet;
            float previousCountdown = magnet.attributeCountdown;
            bool attracted = false;
            try
            {
                attracted = AttractItemMethod.Invoke(magnet, new object[] { bucket.gameObject, row }) is Bucket result &&
                    result == bucket;
            }
            finally
            {
                magnet.SetAttributeCountdown(previousCountdown);
                if (!attracted) UnityEngine.Object.Destroy(bucket.gameObject);
            }
        }
    }
}
