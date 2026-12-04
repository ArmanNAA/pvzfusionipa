using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    [RequireComponent(typeof(SortingGroup))]
    public sealed class FertilizerEffect : MonoBehaviour
    {
        private PlantEntity target;
        private Fertilizer tool;
        private HealthComponent health;
        private SortingGroup sortingGroup;
        private Vector3 positionOffset;

        internal void Begin(Fertilizer owner, PlantEntity plant, HealthComponent targetHealth)
        {
            tool = owner;
            target = plant;
            health = targetHealth;
            sortingGroup = GetComponent<SortingGroup>();

            if (plant == null)
            {
                Complete(false);
                return;
            }

            plant.Moved += OnTargetMoved;
            plant.Removed += OnTargetRemoved;
            float maxTopY = float.NegativeInfinity;
            SpriteRenderer[] renderers = plant.GetComponentsInChildren<SpriteRenderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr != null && sr.enabled && !sr.forceRenderingOff && sr.sprite != null && sr.color.a > 0f)
                {
                    float topY = sr.bounds.max.y;
                    if (topY > maxTopY)
                        maxTopY = topY;
                }
            }
            Vector3 plantPos = plant.transform.position;
            Vector3 spawnPos = float.IsNegativeInfinity(maxTopY) ? plantPos : new Vector3(plantPos.x, maxTopY + 0.25f, plantPos.z);
            positionOffset = spawnPos - plantPos;
            transform.position = spawnPos;
            UpdateSortingOrder();

            if (GridManager.Instance != null)
            {
                Bounds cell = GridManager.Instance.GetBoundsFromGrid(plant.theColumn, plant.theRow);
                transform.localScale = transform.localScale * (Mathf.Max(0.5f, cell.size.x) * 0.6f);
            }
        }

        public void AnimApplyFertilizer()
        {
            if (target != null && !target.IsDead)
            {
                if (health != null)
                    health.Recover(health.MaxHealth);
                if (target.components != null)
                {
                    for (int i = 0; i < target.components.Count; i++)
                        target.components[i]?.OnFertizer();
                }
            }
            Complete(true);
        }

        internal void Cancel() => Complete(false);

        private void OnTargetMoved(Vector3 _)
        {
            if (target != null)
            {
                transform.position = target.transform.position + positionOffset;
                UpdateSortingOrder();
            }
        }

        private void OnTargetRemoved(PlantEntity _) => Complete(false);

        private void UpdateSortingOrder()
        {
            if (sortingGroup == null || target == null || GridManager.Instance == null) return;
            sortingGroup.sortingLayerName = "up1";
            sortingGroup.sortingOrder = GridManager.Instance.GetPlantSortingOrder(target.theColumn, target.theRow, 50);
        }

        private void Complete(bool applied)
        {
            Release(applied);
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private void OnDisable() => Release(false);

        private void Release(bool applied)
        {
            if (target != null)
            {
                target.Removed -= OnTargetRemoved;
                target.Moved -= OnTargetMoved;
                target = null;
            }
            if (tool != null)
            {
                Fertilizer owner = tool;
                tool = null;
                owner.FinishUse(this, applied);
            }
        }
    }
}
