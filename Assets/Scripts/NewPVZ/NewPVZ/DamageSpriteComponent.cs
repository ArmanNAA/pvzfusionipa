using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class DamageSpriteComponent : EntityComponent
    {
        public string rendererPath;
        public bool useEntityHealth;
        [Tooltip("仅在低于临界血量时进入下一阶段。")]
        public bool strictThresholds;
        public Sprite intactSprite;
        public DamageSpriteStage[] stages = new DamageSpriteStage[0];

        private SpriteRenderer targetRenderer;
        private float currentThreshold = 1f;

        public override string Name => "损伤贴图组件";
        internal SpriteRenderer TargetRenderer => targetRenderer;

        public override void InitComponent()
        {
            Transform target = null;
            if (Entity != null && Entity.Visual != null && !string.IsNullOrEmpty(rendererPath))
                target = Entity.Visual.transform.Find(rendererPath);

            if (target == null || !target.TryGetComponent(out targetRenderer) || targetRenderer == null)
                return;

            if (useEntityHealth)
            {
                Entity.RegisterNotice(NoticeType.TakeDamage, this);
                Entity.RegisterNotice(NoticeType.Recover, this);
                RefreshFromEntityHealth();
            }
            else if (intactSprite != null)
            {
                targetRenderer.sprite = intactSprite;
            }
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            RefreshFromEntityHealth();
        }

        private void RefreshFromEntityHealth()
        {
            if (Entity != null && Entity.TryGetEntityComponent(out HealthComponent health) && health != null)
                ApplyHealth(health.Health, health.MaxHealth);
        }

        public void ApplyHealth(float currentHealth, float maxHealth)
        {
            if (targetRenderer == null || maxHealth <= 0f)
                return;

            float ratio = Mathf.Clamp01(currentHealth / maxHealth);
            float prevThreshold = currentThreshold;
            Sprite chosenSprite = intactSprite;
            float nextThreshold = 1f;
            DamageSpriteStage crossedStage = default;
            bool hasStage = false;

            if (stages != null)
            {
                for (int i = 0; i < stages.Length; i++)
                {
                    DamageSpriteStage st = stages[i];
                    bool hit = strictThresholds ? ratio < st.maxHealthRatio : ratio <= st.maxHealthRatio;
                    if (hit && st.maxHealthRatio <= nextThreshold)
                    {
                        nextThreshold = st.maxHealthRatio;
                        chosenSprite = st.sprite;
                        crossedStage = st;
                        hasStage = true;
                    }
                }
            }

            if (chosenSprite != null && targetRenderer.sprite != chosenSprite)
                targetRenderer.sprite = chosenSprite;

            if (hasStage && nextThreshold < prevThreshold && Entity != null && crossedStage.particle != null)
            {
                Vector3 pos = Entity.Visual != null
                    ? Entity.Visual.transform.TransformPoint(crossedStage.particleOffset)
                    : Entity.transform.TransformPoint(crossedStage.particleOffset);
                ParticleManager.Instance?.CreateParticle(Entity.board, crossedStage.particle.particleType, Entity.theRow, pos);
            }

            currentThreshold = nextThreshold;
        }
    }
}
