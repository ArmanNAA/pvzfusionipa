using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "ZombieData", menuName = "配置文件/僵尸数据")]
    public class ZombieDataAsset : ScriptableObject
    {
        public ZombieType theZombieType;
        [Header("图鉴")]
        public string displayName;
        [TextArea]
        public string almanacDescription;
        [Header("刷怪配置")]
        [Min(1)]
        public int summonLevel = 1;
        [Min(0)]
        public int summonWeight = 1000;
        [SerializeReference]
        public List<EntityComponent> entityComponents = new List<EntityComponent> { new HealthComponent { Health = 270f } };

        public void CreateRunTimeData(ZombieEntity zombie)
        {
            if (zombie == null) return;
            EatComponent configuredEat = null;
            if (entityComponents != null)
            {
                foreach (EntityComponent config in entityComponents)
                {
                    if (config == null) continue;
                    object clone = Activator.CreateInstance(config.GetType());
                    if (clone is EntityComponent comp)
                    {
                        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(config), comp);
                        if (comp is EatComponent eat)
                            configuredEat = eat;
                        else
                            zombie.AddEntityComponent(comp);
                    }
                }
            }
            if (!zombie.TryGetEntityComponent<MovementComponent>(out _))
                zombie.AddEntityComponent(new MovementComponent());
            if (configuredEat != null)
                zombie.AddEntityComponent(configuredEat);
            else if (!zombie.TryGetEntityComponent<EatComponent>(out _))
                zombie.AddEntityComponent(new EatComponent());
            if (!zombie.TryGetEntityComponent<AnimComponent>(out _))
                zombie.AddEntityComponent(new AnimComponent());
        }
    }
}
