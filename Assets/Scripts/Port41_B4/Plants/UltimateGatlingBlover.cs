using UnityEngine;

public class UltimateGatlingBlover : Shooter
{
    private const float DefaultInterval = 1.5f;

    private float coordination;
    private bool shotPending;
    private bool deathStarted;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
    }

    protected override void Start()
    {
        base.Start();
        if (Lawnf.TravelUltimate(3)) AddSpeed(1f);
        if (board == null || Lawnf.GetPlantCount((MixData.PlantType)thePlantType, board) <= board.roadNum * 2)
            return;

        Lawnf.SetDroppedCard(GetShotOrigin(), MixData.PlantType.UltimateGatling);
        InGameText.Instance?.EnableText("究极浮空樱桃机枪数量已达上限", 3f);
        Die();
    }

    protected override void PlantShootUpdate()
    {
        if (coordination > 0f)
            coordination = Mathf.Max(0f, coordination - Time.deltaTime * 0.3f);

        thePlantAttackCountDown -= Time.deltaTime;
        if (thePlantAttackCountDown > 0f || shotPending || !Shootable()) return;

        UpdateInterval();
        thePlantAttackCountDown = thePlantAttackInterval * Random.Range(0.9f, 1.1f);
        attributeCountdown = thePlantAttackCountDown * 0.3f;
        shotPending = true;
        anim?.SetTrigger("shoot");
        EventManager.TriggerEvent(GameEvent.OnPlantShoot, this);
    }

    protected override GameObject FireShot() => null;

    public override void AttributeEvent()
    {
        if (board == null || GameAPP.theGameStatus != 0) return;

        shotPending = false;
        Vector3 origin = GetShotOrigin();
        int damage = attackDamage;
        if (!LaunchCherry(origin, damage)) return;
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);

        if (!Lawnf.TravelAdvanced(AdvBuff.无限火力) || !HasDoomScaredyOnTile()) return;
        int extraShots = Mathf.Min(7, Mathf.FloorToInt(coordination));
        for (int i = 0; i < extraShots; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
            int bonus = i == 6 ? (int)(100f * Mathf.Max(0f, coordination - 7f)) : 0;
            LaunchCherry(origin + offset, damage + bonus);
        }
        coordination += 0.05f;
    }

    private bool HasDoomScaredyOnTile()
    {
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant.thePlantType == (int)MixData.PlantType.UltimateDoomScaredy)
                return true;
        return false;
    }

    private bool LaunchCherry(Vector3 origin, int damage)
    {
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow,
            (int)CreateBullet.BulletType.SuperCherry, 0, damage);
        if (shot == null || !shot.TryGetComponent(out Bullet projectile)) return false;
        projectile.fromType = (MixData.PlantType)thePlantType;
        return true;
    }

    private Vector3 GetShotOrigin()
    {
        Transform muzzle = Port41BulletHelper.FindChildRecursive(transform, "Shoot");
        return Port41BulletHelper.GetShootOrigin(transform, muzzle, new Vector3(0.5f, 0.6f, 0f));
    }

    protected virtual void UpdateInterval()
    {
        float interval = DefaultInterval;
        foreach (var plant in Lawnf.Get1x1Plants(thePlantColumn, thePlantRow))
            if (plant != null && plant != this && plant.thePlantAttackInterval > 0f)
                interval = Mathf.Min(interval, plant.thePlantAttackInterval);

        thePlantAttackInterval = interval;
        anim?.SetFloat("shootSpeed", 1f / Mathf.Max(0.1f, interval));
    }

    public override void Die(int reason = 0)
    {
        if (deathStarted) return;
        deathStarted = true;
        if (reason == (int)DieReason.ByShovel && board != null)
            Lawnf.SetDroppedCard(GetShotOrigin(), MixData.PlantType.UltimateGatling);
        base.Die(reason);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        EvolutionFogSystem.UnregisterLightPlant(this);
    }
}
