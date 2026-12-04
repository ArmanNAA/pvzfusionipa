using System.Collections.Generic;
using UnityEngine;

public class LuckyBlover : Plant
{
    private static Board luckyBoard;
    private bool blown;

    internal static bool TryConsumeLuck(Board sourceBoard)
    {
        if (sourceBoard == null || luckyBoard != sourceBoard) return false;
        luckyBoard = null;
        return true;
    }

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
        anim?.Play("blow");
        Invoke(nameof(AnimBlow), 0.9f);
    }

    public virtual void AnimBlow()
    {
        if (blown || board == null) return;

        blown = true;
        luckyBoard = board;
        GameAPP.PlaySound(87, 0.5f, 1f);
        InGameText.Instance?.EnableText("下一份礼盒有稀有植物卡片", 1.5f);
        Invoke(nameof(DelayDie), 1.1f);
    }

    public virtual void DelayDie()
    {
        Die();
    }
}
