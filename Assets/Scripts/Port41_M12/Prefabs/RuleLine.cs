using System.Collections.Generic;
using UnityEngine;

namespace PVPScaryPot
{
    public class RuleLine : MonoBehaviour
    {
        private readonly HashSet<Zombie> tracked = new HashSet<Zombie>();
        private readonly List<Zombie> processed = new List<Zombie>();

        private void Awake()
        {
            if (TryGetComponent<SpriteRenderer>(out var renderer))
                renderer.color = new Color(1f, 0.3f, 0.3f, 0.85f);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            var zombie = collision != null ? collision.GetComponentInParent<Zombie>() : null;
            if (zombie != null) tracked.Add(zombie);
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            var zombie = collision != null ? collision.GetComponentInParent<Zombie>() : null;
            if (zombie != null) tracked.Remove(zombie);
        }

        private void FixedUpdate()
        {
            var manager = PVPScareyPot.Instance;
            if (GameAPP.theGameStatus != 0 || manager == null) return;
            float x = transform.position.x;
            foreach (var zombie in tracked)
            {
                if (zombie == null || zombie.theStatus == 1
                    || (GetCrossingX(zombie) < x && manager.OnZombieNearLine(zombie)))
                    processed.Add(zombie);
            }
            foreach (var zombie in processed) tracked.Remove(zombie);
            processed.Clear();
        }

        private static float GetCrossingX(Zombie zombie) =>
            zombie.shadow != null ? zombie.shadow.transform.position.x : zombie.transform.position.x;
    }
}
