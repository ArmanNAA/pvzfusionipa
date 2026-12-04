using UnityEngine;
using NewPVZ.Game.BoardInput;

namespace NewPVZ
{
    public sealed class Fertilizer : InGameTool
    {
        [SerializeField] private RectTransform icon;
        [Min(0f)]
        [SerializeField] private float maxCooldown = 15f;
        [SerializeField] private FertilizerEffect effectPrefab;
        private FertilizerEffect activeEffect;

        public override KeyCode FastKey => KeyCode.Alpha3;
        public override RectTransform Icon => icon;
        protected override bool IsBusy => activeEffect != null;
        public override float MaxCooldown => maxCooldown;
        internal override InputType ToolInputType => InputType.Fertilizer;

        internal bool CanFertilize(PlantEntity plant)
        {
            return plant != null && plant.isActiveAndEnabled && !plant.IsDead &&
                   plant.board == OwnerBoard && plant.TryGetEntityComponent<HealthComponent>(out _);
        }

        internal void Use(PlantEntity plant)
        {
            if (!CanPick() || !CanFertilize(plant) || effectPrefab == null || OwnerBoard == null)
                return;
            activeEffect = Instantiate(effectPrefab, OwnerBoard.transform);
            HealthComponent health = plant.GetEntityComponent<HealthComponent>();
            activeEffect.Begin(this, plant, health);
            GameAPP.audioManager?.PlaySound(SoundType.Fertilizer, 0.5f);
        }

        internal void FinishUse(FertilizerEffect effect, bool applied)
        {
            if (activeEffect == effect)
                activeEffect = null;
            if (applied)
                StartCooldown();
        }

        private void OnDestroy()
        {
            if (activeEffect != null)
                activeEffect.Cancel();
        }
    }
}
