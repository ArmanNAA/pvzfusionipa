using System;

namespace NewPVZ.GameLevel
{
    [Serializable]
    public class SavedPlantData
    {
        public PlantType thePlantType;
        public int theColumn;
        public int theRow;
        public float theHealth;

        public void SavePlant(PlantEntity plantEntity)
        {
            if (plantEntity == null) return;
            thePlantType = plantEntity.thePlantType;
            theColumn = plantEntity.theColumn;
            theRow = plantEntity.theRow;
            HealthComponent hp = plantEntity.GetEntityComponent<HealthComponent>();
            theHealth = hp != null ? hp.Health : 0f;
        }

        public PlantEntity CreatePlant(Board board)
        {
            if (EntityManager.Instance == null)
                throw new InvalidOperationException("EntityManager 未初始化，无法恢复植物。");

            PlantEntity plant = EntityManager.Instance.CreatePlant(board, thePlantType, theColumn, theRow);
            if (plant == null)
                throw new InvalidOperationException($"无法恢复植物 {thePlantType} 于 ({theColumn}, {theRow})。");

            HealthComponent hp = plant.GetEntityComponent<HealthComponent>();
            if (hp != null)
            {
                hp.Health = theHealth;
                DamageSpriteComponent dmgSprite = plant.GetEntityComponent<DamageSpriteComponent>();
                dmgSprite?.ApplyHealth(theHealth, hp.MaxHealth);
            }

            return plant;
        }
    }
}
