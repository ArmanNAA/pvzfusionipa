using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class CattailLour : CattailPlant
{
    private const int DefaultBullet = 91;
    private const int AlternateBullet = 185;
    private const int TrackMovement = 6;
    private const int FlyShotLimit = 60;
    private const float FlyVolleyInterval = 0.15f;
    private readonly HashSet<GameObject> supplyFlies = new HashSet<GameObject>();

    public GameObject flyPrefab;
    public Transform flyPos;
    public bool skin;
    public int flyCount;

    protected override GameObject FireShot() => Shoot1()?.gameObject;

    protected override Bullet Shoot2() => Shoot1();

    public override void AttributeEvent() => Supply(true);

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        foreach (GameObject fly in supplyFlies)
        {
            if (fly != null) Destroy(fly);
        }
        supplyFlies.Clear();
        flyCount = 0;
    }

    public new virtual Bullet Shoot1()
    {
        if (board == null || GameAPP.theGameStatus != 0) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, transform.Find("Shoot"),
            new Vector3(0.35f, 0.4f, 0f));
        Bullet_lourCactus bullet = SpawnShot(origin, TrackMovement, Lawnf.TravelAdvanced(17) ? 5 : 1);
        if (bullet != null) GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return bullet;
    }

    public virtual void ShootUpdate(GameObject fly, ref float timer, ref int shootCount, bool onion)
    {
        if (fly == null || shootCount >= FlyShotLimit) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer += FlyVolleyInterval;
        Transform muzzle = fly.transform.childCount > 0 ? fly.transform.GetChild(0) : fly.transform;
        int multiplier = Lawnf.TravelAdvanced(16) ? 3 : 1;
        SpawnShot(muzzle.position, 0, multiplier);
        SpawnShot(muzzle.position, (int)BulletMoveWay.Stable, multiplier)?.LaunchFromSupply(1f);
        SpawnShot(muzzle.position, (int)BulletMoveWay.Stable, multiplier)?.LaunchFromSupply(-1f);
        shootCount += 3;
    }

    private Bullet_lourCactus SpawnShot(Vector3 origin, int movement, int multiplier)
    {
        int damage = (int)System.Math.Min((long)attackDamage * multiplier, int.MaxValue);
        GameObject shot = Port41BulletHelper.SpawnBullet(origin.x, origin.y, thePlantRow,
            skin ? AlternateBullet : DefaultBullet, movement, damage);
        if (shot == null || !shot.TryGetComponent<Bullet_lourCactus>(out var bullet)) return null;

        bullet.BindOwner(this);
        bullet.FreeAim = movement == TrackMovement;
        return bullet;
    }

    public void Supply(bool onion = false)
    {
        if (GameAPP.theGameStatus != 0 || thePlantHealth <= 0 || flyCount >= 100
            || flyPrefab == null || board == null)
            return;

        Vector3 origin = flyPos != null ? flyPos.position : transform.position + Vector3.up;
        GameObject fly = Instantiate(flyPrefab, origin, Quaternion.identity, board.transform);
        supplyFlies.Add(fly);
        flyCount++;
        FlyUpdate(fly, onion);
    }

    public virtual void Supply() => Supply(false);

    public virtual async void FlyUpdate(GameObject fly, bool onion)
    {
        var token = this.GetCancellationTokenOnDestroy();
        float timer = FlyVolleyInterval;
        int shootCount = 0;
        Vector3 hoverPosition = transform.position
            + new Vector3(Random.Range(-1f, 1f), Random.Range(0.8f, 1.5f), 0f);
        try
        {
            while (fly != null && !token.IsCancellationRequested && thePlantHealth > 0 && shootCount < FlyShotLimit)
            {
                if (GameAPP.theGameStatus == 0)
                {
                    fly.transform.position = Vector3.Lerp(fly.transform.position, hoverPosition, Time.deltaTime * 4f);
                    ShootUpdate(fly, ref timer, ref shootCount, onion);
                }
                if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) break;
            }
        }
        finally
        {
            if (supplyFlies.Remove(fly)) flyCount = Mathf.Max(0, flyCount - 1);
            if (fly != null) Destroy(fly);
        }
    }
}
