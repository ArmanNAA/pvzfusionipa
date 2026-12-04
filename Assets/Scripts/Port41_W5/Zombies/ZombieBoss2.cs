using UnityEngine;

public class ZombieBoss2 : ZombieBoss
{
    public override void AnimRv()
    {
        base.AnimRv();
        ConveyManager.Instance?.DropCardsForBoss();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;

        int firstThreshold = theMaxHealth * 2 / 3;
        int secondThreshold = theMaxHealth / 3;
        if (theHealth > firstThreshold) return;

        bool severeDamage = theHealth < secondThreshold;
        SetChildActive(head, 0, false);
        SetChildActive(head, 1, !severeDamage);
        SetChildActive(head, 2, severeDamage);
        ShowDamageSprites(thumb, severeDamage);
        ShowDamageSprites(jaw, severeDamage);
        ShowDamageSprites(hand, severeDamage);
        if (severeDamage)
        {
            HideRenderer(foot_outter);
            SetChildActive(foot_outter, 0, true);
            SetChildActive(head, 3, true);
            SetChildActive(head, 4, true);
            if (Glove.Instance != null)
            {
                if (!Glove.Instance.gameObject.activeSelf)
                    InGameText.Instance?.ShowText("手套已解锁", 3f, -400f);
                Glove.Instance.gameObject.SetActive(true);
            }
        }
        else
        {
            SetChildActive(foot_inner, 0, false);
            SetChildActive(foot_inner, 1, true);
        }

        if (Hammer.Instance != null)
        {
            if (!severeDamage && !Hammer.Instance.gameObject.activeSelf)
                InGameText.Instance?.ShowText("锤子已解锁", 3f, -400f);
            Hammer.Instance.gameObject.SetActive(true);
        }
    }

    private static void ShowDamageSprites(GameObject part, bool severeDamage)
    {
        HideRenderer(part);
        SetChildActive(part, 0, !severeDamage);
        SetChildActive(part, 1, severeDamage);
    }

    private static void HideRenderer(GameObject part)
    {
        if (part != null && part.TryGetComponent<SpriteRenderer>(out var sprite)) sprite.enabled = false;
    }

    private static void SetChildActive(GameObject part, int child, bool active)
    {
        if (part != null && part.transform.childCount > child)
            part.transform.GetChild(child).gameObject.SetActive(active);
    }
}
