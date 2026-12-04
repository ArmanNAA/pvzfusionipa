using UnityEngine;

public class Kirov_c : Kirov_b
{
    public Transform shoot2;
    public GameObject bombPrefab;

    protected override float CrashNeedCount => 40f;

    public override void AnimShoot()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || beforeDying) return;
        DropBomb(bombPrefab, shoot, 300, DamageType.Normal);
        DropBomb(bombPrefab, shoot2, 300, DamageType.Normal);
    }

    public override void AttributeEvent() { }
}
