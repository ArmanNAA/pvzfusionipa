using UnityEngine;

public class TierTwoBulletAppearance : MonoBehaviour
{
    private SpriteRenderer target;
    private Sprite original;

    internal static void Apply(Bullet bullet, string palette)
    {
        if (bullet == null || string.IsNullOrEmpty(palette)) return;

        TierTwoBulletAppearance appearance = bullet.GetComponent<TierTwoBulletAppearance>();
        if (appearance == null)
            appearance = bullet.gameObject.AddComponent<TierTwoBulletAppearance>();
        if (appearance == null) return;

        if (appearance.target == null)
        {
            foreach (SpriteRenderer sr in bullet.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr != null && !sr.name.StartsWith("Shadow") && sr.sprite != null)
                {
                    appearance.target = sr;
                    break;
                }
            }
        }

        if (appearance.target == null) return;
        if (appearance.original == null)
            appearance.original = appearance.target.sprite;

        Sprite sprite = Resources.Load<Sprite>("bullet/tiertwo/" + palette);
        if (sprite != null)
            appearance.target.sprite = sprite;
    }

    private void OnDisable()
    {
        if (target != null && original != null)
            target.sprite = original;
        original = null;
    }
}
