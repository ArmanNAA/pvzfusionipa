using UnityEngine;

public class HypnoPot : Pot
{
    private float healElapsed;

    protected override void Awake()
    {
        base.Awake();
        isPot = true;
        isShort = true;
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
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (!this.IsPlantActive() || board == null || board != Board.Instance || GameAPP.theGameStatus != 0) return;

        const float healInterval = 0.04f;
        healElapsed += Time.fixedDeltaTime;
        if (healElapsed < healInterval) return;
        int points = Mathf.FloorToInt(healElapsed / healInterval);
        healElapsed -= points * healInterval;

        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target != null && target.board == board && target.isMindControlled && target.theStatus != 1
                && target.theHealth > 0f && target.theZombieRow == thePlantRow
                && Vector2.Distance(target.transform.position, transform.position) <= 1f)
                target.Recover(points);
        }
    }
}
