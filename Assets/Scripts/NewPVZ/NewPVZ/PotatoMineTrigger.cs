using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    [DisallowMultipleComponent]
    public sealed class PotatoMineTrigger : MonoBehaviour
    {
        private PlantEntity plant;
        private Collider2D contactCollider;

        private void Awake()
        {
            plant = GetComponent<PlantEntity>();
            contactCollider = GetComponent<Collider2D>();
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isActiveAndEnabled || plant == null) return;
            if (plant.TryGetEntityComponent(out PotatoMineComponent mine) && mine != null)
                mine.TryTrigger(other);
        }

        internal void WakeOverlaps()
        {
            if (contactCollider == null || !contactCollider.enabled)
                return;

            List<Collider2D> overlaps = new List<Collider2D>();
            contactCollider.OverlapCollider(new ContactFilter2D().NoFilter(), overlaps);
            for (int i = 0; i < overlaps.Count; i++)
            {
                Collider2D c = overlaps[i];
                if (c == null) continue;
                Rigidbody2D rb = c.attachedRigidbody;
                if (rb != null && rb.IsSleeping())
                    rb.WakeUp();
                if (plant != null && plant.TryGetEntityComponent(out PotatoMineComponent mine) && mine != null)
                    mine.TryTrigger(c);
            }
        }
    }
}
