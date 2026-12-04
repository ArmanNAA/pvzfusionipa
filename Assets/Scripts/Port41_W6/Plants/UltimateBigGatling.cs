using Cysharp.Threading.Tasks;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;

public class UltimateBigGatling : BigGatling
{
    public ParticleSystem shootFire;
    public ParticleSystem shootFire2;
    public Color startColor1;
    public Color startColor2;
    public Color endColor1;
    public Color endColor2;
    private CancellationTokenSource bigShootCts;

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
        if (thePlantAttackInterval <= 0f) thePlantAttackInterval = 1.4f;
    }

    protected override GameObject FireShot()
    {
        Shoot1();
        return gameObject;
    }

    private void CheckCollidersInSector()
    {
        if (shoot == null && transform.Find("Shoot") == null)
        {
            // Fallback origin below
        }
        Vector3 origin = (shoot != null ? shoot.position : (transform.Find("Shoot") ?? transform).position);
        int dmg = attackDamage * (Lawnf.TravelUltimate(20) ? 108 : 36);
        int lv21 = Lawnf.TravelUltimateLevel(21);
        var hitZombies = new HashSet<Zombie>();
        for (int i = 0; i < 15; i++)
        {
            float deg = i * 2.142857f - 15f;
            float rad = deg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            foreach (var h in Physics2D.RaycastAll(origin, dir, 10f, zombieLayer))
            {
                if (h.collider == null || !BulletHitFilter.TryResolveZombie(h.collider, out var z)) continue;
                if (!hitZombies.Add(z) || z.isMindControlled || z.theStatus == 1) continue;
                z.TakeSourcedDamage(DamageType.NormalAll, dmg, (MixData.PlantType)thePlantType);
                if (lv21 == 2)
                {
                    int extraTrue = Mathf.FloorToInt(dmg * 0.2f);
                    if (extraTrue > 0)
                        z.TakeSourcedDamage(DamageType.RealDamage, extraTrue, (MixData.PlantType)thePlantType);
                }
            }
        }
    }
    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
    }
    public virtual void EndBigShoot()
    {
        if (this == null) return;
        if (shootFire != null) shootFire.Stop();
        if (shootFire2 != null) shootFire2.Stop();
        thePlantSpeed = 1f;
        bigShootCts?.Cancel();
        bigShootCts?.Dispose();
        bigShootCts = null;

        if (board != null && Lawnf.TravelAdvanced(AdvBuff.Shooting_炮台质变))
        {
            var action = new BoardAction(board);
            for (int r = 0; r < board.roadNum; r++)
            {
                var rowZombies = Lawnf.GetZombiesByRow(r);
                if (rowZombies != null && rowZombies.Count > 0)
                    action.CreateFireLineVision(r);
            }
            var candidates = new List<Zombie>();
            foreach (var z in Lawnf.GetAllZombies(board))
            {
                if (z != null && !z.isMindControlled && z.theStatus != (int)ZombieStatus.Dying && Lawnf.InLandStatus(z))
                    candidates.Add(z);
            }
            if (candidates.Count > 0)
            {
                int hitDmg = attackDamage * 100;
                for (int i = 0; i < 50; i++)
                {
                    Zombie target = candidates[Random.Range(0, candidates.Count)];
                    if (target != null && target.theHealth > 0)
                        target.TakeSourcedDamage(DamageType.Normal, hitDmg, (MixData.PlantType)thePlantType);
                }
            }
        }
    }
    public virtual void GetEnergy() => GetEnergy(25000);
    public virtual void GetEnergy(int value)
    {
        int next = this.GetAttributeCount() + value;
        if (next > 150000)
        {
            var a = anim;
            if (a != null)
            {
                a.SetTrigger("bigShoot");
                a.SetBool("shooting", false);
            }
            this.SetAttributeCount(Lawnf.TravelUltimate(21) ? 50000 : 0);
        }
        else
        {
            this.SetAttributeCount(next);
        }
        UpdateText();
    }
    public override void ModifyAttackSpeed()
    {
        // This variant sets its own firing speed inside Shoot1.
    }
    private async void MoreShoot(CancellationTokenSource token)
    {
        var linked = token != null ? token.Token : this.GetCancellationTokenOnDestroy();
        for (int i = 0; i < 3; i++)
        {
            if (await UniTask.Delay(100, cancellationToken: linked).SuppressCancellationThrow()) return;
            Shoot1();
        }
    }
    protected override void OnAfterInitText()
    {
        var slider = GetComponentInChildren<HealthSlider>(true);
        if (slider != null) slider.RegisterText(Color.white, () => $"{thePlantHealth}/{thePlantMaxHealth}");
    }
    public virtual void OnBigShoot()
    {
        if (shootFire != null) shootFire.Play();
        CheckCollidersInSector();
    }
    public virtual void OnPlantInjued()
    {
        GetEnergy();
    }
    public virtual void Shoot()
    {
        Shoot1();
    }
    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        int dmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 60);
        if (Lawnf.TravelUltimate(20)) dmg *= 3;
        Vector3 origin = transform.position + new Vector3(0.45f, 0.35f, 0f);
        Bullet first = null;
        for (int i = 0; i < 4; i++)
        {
            var go = Port41BulletHelper.SpawnBullet(origin.x + i * .12f, origin.y, thePlantRow, 93, 0, dmg);
            if (go != null && go.TryGetComponent<Bullet>(out var shot))
            {
                shot.fromType = (MixData.PlantType)thePlantType;
                if (i == 0) first = shot;
            }
        }
        GameAPP.PlaySound(Random.Range(3, 5), 0.5f, 1f);
        return first;
    }
    public virtual void ShootInterval()
    {
        if (board == null) return;
        new BoardAction(board).CreateFireLine(thePlantRow, Port41ContentBootstrap.GetPlantAttackDamage(this, 300));
        Shoot1();
    }
    public virtual void StartBigShoot()
    {
        if (this == null) return;
        if (shootFire2 != null) shootFire2.Play();
        bigShootCts?.Cancel();
        bigShootCts?.Dispose();
        bigShootCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
        MoreShoot(bigShootCts);
    }
}
