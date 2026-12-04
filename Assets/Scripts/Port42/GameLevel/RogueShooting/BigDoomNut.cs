using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UI;
using UnityEngine;
using PlantType = MixData.PlantType;

namespace GameLevel.RogueShooting
{
    public class BigDoomNut : BaseConfig
    {
        private class InfoBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)0x1391;
            public override string Title => PlantName;
            public override string Description => "该植物仅有6个质变词条以及1个超质变词条，质变可多选";
            public override Quality Rarity => Quality.Default;

            public override void OnGet()
            {
            }
        }

        private class SpawnStone : BaseBuff
        {
            public override PlantType ShowType => (PlantType)0x1391;
            public override string Title => "质变：空间";
            public override string Description => "获得空间宝石的力量，定期将最左侧僵尸击退至底线";
            public override Quality Rarity => Quality.diamond;
            public override int MaxCount => 1;
            public override float AppearWeight => 0.05f;

            public override async void OnGet()
            {
                Plant plant = Plant;
                if (plant == null)
                {
                    return;
                }

                CancellationToken token = plant.GetCancellationTokenOnDestroy();
                while (plant != null && !token.IsCancellationRequested)
                {
                    try
                    {
                        await UniTask.Delay(1000, cancellationToken: token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    if (plant == null || token.IsCancellationRequested)
                    {
                        break;
                    }

                    Zombie target = Lawnf.GetAllZombies()
                        .Where(z => z != null && z.theStatus != 1 && !z.isMindControlled && !TypeMgr.IsBossZombie(z.theZombieType))
                        .OrderBy(z => z.transform.position.x)
                        .FirstOrDefault();

                    if (target != null)
                    {
                        CreateParticle.SetParticle(11, target.transform.position + Vector3.up * 0.5f, target.theZombieRow);
                        target.KnockBack(100f);
                    }
                }
            }
        }

        private class MindStone : SpawnStone
        {
            public override string Title => "质变：心灵";
            public override string Description => "获得心灵宝石的力量，定期魅惑3x3范围内的至多10个僵尸";

            public override async void OnGet()
            {
                Plant plant = Plant;
                if (plant == null)
                {
                    return;
                }

                CancellationToken token = plant.GetCancellationTokenOnDestroy();
                int zombieLayer = LayerMask.GetMask("Zombie");

                while (plant != null && !token.IsCancellationRequested)
                {
                    try
                    {
                        await UniTask.Delay(5000, cancellationToken: token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    if (plant == null || token.IsCancellationRequested)
                    {
                        break;
                    }

                    Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)(plant.transform.position + Vector3.up * 0.5f), 2.5f, zombieLayer);
                    int charmed = 0;
                    for (int i = 0; i < hits.Length && charmed < 10; i++)
                    {
                        if (hits[i] != null && hits[i].TryGetComponent<Zombie>(out Zombie z)
                            && z.theStatus != 1 && !z.isMindControlled && !TypeMgr.IsBossZombie(z.theZombieType))
                        {
                            z.SetMindControl();
                            charmed++;
                        }
                    }
                }
            }
        }

        private class RealityStone : SpawnStone
        {
            public override string Title => "质变：现实";
            public override string Description => "获得现实宝石的力量，获得已有幸运值30%的幸运值及上限";
            public override bool Passive => true;

            public override void OnGet()
            {
                ShootingManager sm = ShootingManager.Instance;
                if (sm != null)
                {
                    float delta = sm.Lucky * 0.3f;
                    sm.maxLucky += delta;
                    sm.Lucky += delta;
                }
            }
        }

        private class PowerStone : SpawnStone
        {
            public override string Title => "质变：力量";
            public override string Description => "获得力量宝石的力量，" + PlantName + "的独立伤害增幅提高1000%";
            public override bool Passive => true;

            public override void OnGet()
            {
                TravelMgr.Instance?.data?.AddDamage((PlantType)0x1391, 10f);
            }
        }

        private class TimeStone : SpawnStone
        {
            public override string Title => "质变：时间";
            public override string Description => "获得时间宝石的力量，定期使3x3范围内的僵尸进入传送状态";

            public override async void OnGet()
            {
                Plant plant = Plant;
                if (plant == null)
                {
                    return;
                }

                CancellationToken token = plant.GetCancellationTokenOnDestroy();
                int zombieLayer = LayerMask.GetMask("Zombie");

                while (plant != null && !token.IsCancellationRequested)
                {
                    try
                    {
                        await UniTask.Delay(3000, cancellationToken: token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    if (plant == null || token.IsCancellationRequested)
                    {
                        break;
                    }

                    Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)(plant.transform.position + Vector3.up * 0.5f), 2.5f, zombieLayer);
                    for (int i = 0; i < hits.Length; i++)
                    {
                        if (hits[i] != null && hits[i].TryGetComponent<Zombie>(out Zombie z)
                            && z.theStatus != 1 && !z.isMindControlled)
                        {
                            z.SetPortaled(1.5f);
                        }
                    }
                }
            }
        }

        private class SoulStone : SpawnStone
        {
            private int cnt;

            public override string Title => "质变：灵魂";
            public override string Description => "获得灵魂宝石的力量，每只僵尸死亡都会永久增加0.01%点全体伤害增幅，最多叠加10000次";
            public override bool Passive => true;

            public override void OnGet()
            {
                cnt = 0;
                EventManager.RemoveListener(GameEvent.ZombieDeath, OnZombieDeath);
                EventManager.AddListener_obj(GameEvent.ZombieDeath, OnZombieDeath);
            }

            private void OnZombieDeath(object obj)
            {
                if (cnt < 10000)
                {
                    cnt++;
                    if (TravelMgr.Instance != null)
                    {
                        TravelMgr.Instance.damageAmplification += 0.0001f;
                    }
                }
            }
        }

        private class SuperBuff : BaseBuff
        {
            public override PlantType ShowType => (PlantType)0x1391;
            public override string Title => "超质变：无限";
            public override string Description => PlantName + "集齐了他的全部力量，在场时每过3秒，令全场非boss类僵尸有50%概率立即死亡";
            public override Quality Rarity => Quality.iridescent;
            public override int MaxCount => 1;
            public override float AppearWeight => 1f;

            public override bool CanAppear
            {
                get
                {
                    ShootingManager sm = ShootingManager.Instance;
                    if (sm == null || !sm.plantBuffRecords.TryGetValue(ShowType, out Dictionary<string, int> choices) || choices == null)
                    {
                        return false;
                    }

                    return HasChoice(choices, "质变：空间")
                        && HasChoice(choices, "质变：心灵")
                        && HasChoice(choices, "质变：现实")
                        && HasChoice(choices, "质变：力量")
                        && HasChoice(choices, "质变：时间")
                        && HasChoice(choices, "质变：灵魂");
                }
            }

            private static bool HasChoice(Dictionary<string, int> choices, string key)
            {
                return choices.TryGetValue(key, out int count) && count > 0;
            }

            public override async void OnGet()
            {
                Plant plant = Plant;
                if (plant == null)
                {
                    return;
                }

                CancellationToken token = plant.GetCancellationTokenOnDestroy();
                while (plant != null && !token.IsCancellationRequested)
                {
                    try
                    {
                        await UniTask.Delay(3000, cancellationToken: token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    if (plant == null || token.IsCancellationRequested)
                    {
                        break;
                    }

                    List<Zombie> zombies = Lawnf.GetAllZombies();
                    for (int i = 0; i < zombies.Count; i++)
                    {
                        Zombie z = zombies[i];
                        if (z != null && z.theStatus != 1 && !z.isMindControlled && !TypeMgr.IsBossZombie(z.theZombieType)
                            && UnityEngine.Random.value < 0.5f)
                        {
                            long remainingHp = z.CurrentAllHealth;
                            DamageReporter reporter = z.board != null ? z.board.EnsureDamageReporter() : null;
                            Vector2 pos = z.transform.position;
                            z.isDoom = true;
                            z.Die(1);
                            reporter?.Report((PlantType)plant.thePlantType, remainingHp, pos);
                        }
                    }
                }
            }
        }

        public override PlantType PlantType => (PlantType)0x1391;

        public override string Role => "辅助";

        public override List<BaseBuff> Buffs => new List<BaseBuff>
        {
            new InfoBuff(),
            new SpawnStone(),
            new MindStone(),
            new RealityStone(),
            new PowerStone(),
            new TimeStone(),
            new SoulStone(),
            new SuperBuff()
        };

        public override void ReinforcePlant(Plant plant)
        {
            if (plant != null)
            {
                plant.ModifyDamage(14, -0.9f, false, null);
            }
        }
    }
}
