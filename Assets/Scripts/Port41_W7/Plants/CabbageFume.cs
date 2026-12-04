using UnityEngine;

public class CabbageFume : Plant
{
    private const float RelayTravelTime = 0.5f;
    private const float RelayGravity = 9.8f;
    private const float ReleaseRadius = 0.5f;
    private static readonly int ShootTrigger = Animator.StringToHash("shoot");

    private Transform muzzle;
    private Bullet relay;
    private Vector3 relayOrigin;
    private Vector2 launchVelocity;
    private float relayElapsed;

    protected override void Awake()
    {
        base.Awake();
        muzzle = transform.Find("Shoot") ?? transform.Find("shoot") ?? transform;
    }

    internal static void RelayLobImpact(Bullet incoming, Board field)
    {
        if (field == null || Board.Instance != field || GameAPP.theGameStatus != 0
            || incoming.isZombieBullet || (incoming.theMovingWay != (int)BulletMoveWay.Throw
                && !incoming.TryGetComponent<Port41LobbedBulletMover>(out _))) return;

        int impactColumn = Lawnf.GetColumnFromX(incoming.transform.position.x);
        CabbageFume receiver = null;
        foreach (Plant plant in Lawnf.GetAllPlants(field))
        {
            if (!(plant is CabbageFume fume) || fume.thePlantRow != incoming.theBulletRow
                || fume.thePlantColumn >= impactColumn || fume.GetPlantStatus() != PlantStatus.Default
                || !fume.isActiveAndEnabled || !fume.IsPlantActive()) continue;
            if (receiver == null || fume.thePlantColumn < receiver.thePlantColumn)
                receiver = fume;
        }
        if (receiver != null) receiver.Receive(incoming);
    }

    private void Receive(Bullet incoming)
    {
        if (CreateBullet.Instance == null || GameAPP.bulletPrefab[incoming.theBulletType] == null) return;
        relayOrigin = incoming.transform.position;
        GameObject projectile = CreateBullet.Instance.SetBullet(relayOrigin.x, relayOrigin.y,
            thePlantRow, incoming.theBulletType, -1);
        if (projectile == null || !projectile.TryGetComponent(out relay)) return;

        relay.theBulletDamage = incoming.theBulletDamage;
        if (relay is Bullet_melon melon && incoming is Bullet_melon incomingMelon)
            melon.MelonPotAtLaunch = incomingMelon.MelonPotAtLaunch;
        relay.parentPlant = gameObject;
        foreach (Collider2D collider in projectile.GetComponentsInChildren<Collider2D>()) collider.enabled = false;

        this.SetPlantStatus(PlantStatus.Raised);
        relayElapsed = 0f;
        launchVelocity = Lawnf.CalculateProjectileWithGravity(relayOrigin, muzzle.position, RelayTravelTime, RelayGravity);
        if (anim != null && anim.runtimeAnimatorController != null)
            anim.SetTrigger(ShootTrigger);
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus != 0) return;
        if (relay == null)
        {
            if (this.GetPlantStatus() == PlantStatus.Raised) ClearRelay();
            return;
        }
        if (this.GetPlantStatus() != PlantStatus.Raised || !this.IsPlantActive())
        {
            ClearRelay();
            return;
        }

        relayElapsed += Time.deltaTime;
        float travel = Mathf.Min(relayElapsed, RelayTravelTime);
        Vector2 offset = launchVelocity * travel + Vector2.down * (0.5f * RelayGravity * travel * travel);
        relay.transform.position = relayOrigin + (Vector3)offset;
        if (relay.shadow != null)
        {
            Vector3 shadowPosition = relay.shadow.transform.position;
            shadowPosition.x = relay.transform.position.x;
            shadowPosition.y = Mouse.Instance != null ? Mouse.Instance.GetLandY(shadowPosition.x, thePlantRow)
                : Lawnf.GetBoxYFromRow(thePlantRow);
            relay.shadow.transform.position = shadowPosition;
        }
        if (relayElapsed >= RelayTravelTime && (anim == null || anim.runtimeAnimatorController == null))
            AnimShoot();
        else if (relayElapsed > 1.5f)
            ClearRelay();
    }

    protected virtual void AnimShoot()
    {
        if (relay == null || GameAPP.theGameStatus != 0 || !this.IsPlantActive()) return;
        if (Vector2.Distance(muzzle.position, relay.transform.position) > ReleaseRadius) return;

        Bullet projectile = relay;
        relay = null;
        this.SetPlantStatus(PlantStatus.Default);
        projectile.parentPlant = null;
        projectile.fromType = (MixData.PlantType)thePlantType;
        projectile.hitTimes = 0;
        projectile.FreeAim = true;
        Vector2 returnVelocity = -(launchVelocity + Vector2.down * (RelayGravity * RelayTravelTime));
        projectile.gameObject.AddComponent<Port41LobbedBulletMover>().InitFragmentFlight(
            projectile, returnVelocity, Vector2.down * RelayGravity);
    }

    private void OnDisable()
    {
        ClearRelay();
    }

    private void ClearRelay()
    {
        Bullet projectile = relay;
        relay = null;
        if (this.GetPlantStatus() == PlantStatus.Raised) this.SetPlantStatus(PlantStatus.Default);
        if (projectile != null) projectile.Die();
    }
}
