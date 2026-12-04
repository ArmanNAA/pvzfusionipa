using UnityEngine;

public class MagnetBlover : Magnetshroom
{
    private float life = 10f;
    protected override bool UsesRegularAttraction => false;

    protected override void Start()
    {
        base.Start();
        this.SetAttributeCountdown(1f);
        anim?.SetTrigger("blow");
        foreach (var neighbor in MagnetSystem.GetPlants(this))
        {
            if (neighbor is HypnoMagnet magnet) magnet.Summon(BucketType.Bucket);
            else if (neighbor is UltimateHypno hypno) hypno.UseItem(BucketType.Bucket, null);
        }
    }

    public void AnimBlow()
    {
        GameAPP.PlaySound(87, .5f, 1f);
        Blover.BlowAllAirborne();
        if (FogMgr.Instance != null || board?.SceneLayout?.HasFog == true) FogMgr.Blown();
    }

    protected override void OnUpdate()
    {
        life -= Time.deltaTime;
        if (life <= 0f) DelayDie();
    }

    public void DelayDie() => Die();

    public override void AttributeEvent()
    {
        if (board == null) return;
        SearchZombieWithIron();
        ConsumeIron();
        this.SetAttributeCountdown(1f);
    }

    protected override void SearchZombieWithIron()
    {
        foreach (var target in Lawnf.GetAllZombies(board))
        {
            if (target == null || target.beforeDying || target.isMindControlled || target.theStatus == 1) continue;
            if (target.theSecondArmorType == 2 && target.theSecondArmorHealth > 0)
            {
                var armor = target.theSecondArmor;
                attrackType = armor != null && armor.TryGetComponent<Bucket>(out var bucket) ? bucket.theBucketType
                    : target is LadderZombie ? BucketType.Ladder : BucketType.Door;
                target.TakeDamage((int)DamageType.Normal, target.theSecondArmorHealth);
            }
            else if (target.theFirstArmorType == 2 && target.theFirstArmorHealth > 0)
            {
                var armor = target.theFirstArmor;
                attrackType = armor != null && armor.TryGetComponent<Bucket>(out var bucket) ? bucket.theBucketType
                    : target is ZombieFootball ? BucketType.Helmet : BucketType.Bucket;
                target.TakeDamage((int)DamageType.Shieldless, target.theFirstArmorHealth);
            }
            else continue;

            targetItem = ItemManager.Instance?.SetBucket(board, attrackType, target.shadow.transform.position)?.gameObject;
            MoveIronItem();
            return;
        }
    }

    protected override void MoveIronItem()
    {
        if (targetItem != null) targetItem.transform.position = (shoot != null ? shoot.position : transform.position);
    }

    private void ConsumeIron()
    {
        if (targetItem != null && targetItem.TryGetComponent<Bucket>(out var bucket)) bucket.DropFromMagnet();
        targetItem = null;
    }
}
