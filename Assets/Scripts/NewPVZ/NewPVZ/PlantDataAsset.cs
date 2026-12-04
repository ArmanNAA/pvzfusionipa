using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [CreateAssetMenu(fileName = "PlantData", menuName = "配置文件/植物数据")]
    public class PlantDataAsset : ScriptableObject
    {
        public PlantType thePlantType;
        [Header("展示与资源")]
        public string displayName;
        [TextArea]
        public string almanacDescription;
        public float cd;
        public int cost;
        [SerializeReference]
        public List<EntityComponent> entityComponents = new List<EntityComponent> { new HealthComponent { Health = 300f } };
        [Header("条件组件")]
        public List<ConditionalPlantComponent> conditionalComponents = new List<ConditionalPlantComponent>();

        private static void AddRuntimeComponent(PlantEntity plant, EntityComponent config)
        {
            if (config == null || plant == null) return;
            object clone = Activator.CreateInstance(config.GetType());
            if (clone is EntityComponent comp)
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(config), comp);
                plant.AddEntityComponent(comp);
            }
        }

        public void CreateRunTimeData(PlantEntity plant)
        {
            if (plant == null) return;
            plant.AddEntityComponent(new AnimComponent());
            if (entityComponents != null)
            {
                foreach (EntityComponent config in entityComponents)
                    AddRuntimeComponent(plant, config);
            }
            if (conditionalComponents != null)
            {
                foreach (ConditionalPlantComponent cond in conditionalComponents)
                {
                    if (cond != null && cond.component != null && (cond.condition == null || cond.condition.IsMet(plant)))
                        AddRuntimeComponent(plant, cond.component);
                }
            }
        }
    }
}
