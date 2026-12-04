using UnityEngine;

public class Bullet_seaShroom : Bullet_squash
{
    private Transform spriteObject;

    protected override void Awake()
    {
        base.Awake();
        if (transform.childCount > 0) spriteObject = transform.GetChild(0);
    }

    public override void HitLand() => JumpLand();

    public override void JumpLand()
    {
        if (IsDestructionRequested) return;
        Die();
        GameAPP.PlaySound(24, 0.5f, 1f);
        Lawnf.SetWaterSplat(transform.position, theBulletRow);
        var field = Board.Instance;
        if (field != null && field.plantArray != null)
        {
            foreach (var pGo in field.plantArray)
            {
                if (pGo != null && pGo.TryGetComponent<UltimateSeaShroom>(out var uss) && Vector2.Distance(uss.transform.position, transform.position) <= 1.2f)
                {
                    uss.EatSeaShroom(1);
                    break;
                }
            }
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (spriteObject != null)
            spriteObject.Rotate(0f, 0f, -360f * Time.fixedDeltaTime);
    }
}
