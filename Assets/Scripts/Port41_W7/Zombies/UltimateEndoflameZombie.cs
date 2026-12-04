using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;

public class UltimateEndoflameZombie : Zombie
{
    public GameObject zombieFertilize;
    public List<SpriteRenderer> z;
    public List<SpriteRenderer> p;
    public List<Transform> stems;

    private float budTimer = 15f;
    private float zombieTimer = 30f;
    private int blockCount;
    private bool 渐变中;
    private float x;

    protected override void Awake()
    {
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        ZombieUpdate(Time.deltaTime);
    }

    public virtual async void AnimOpenFire()
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        Vector3 origin = (shoot != null ? shoot.position : transform.position) + new Vector3(0f, -0.5f, 0f);
        ParticleManager.Instance?.SetParticle(159, origin, theZombieRow);
        GameAPP.PlaySound(61, 0.5f, 1f);
        if (await UniTask.Delay(100, cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow())
            return;
        if (this == null || board == null) return;
        foreach (var col in Lawnf.GetBoxCollidersFromOrigin(origin, Vector2.one * 2.5f, 1.5f, 4f, LayerMask.GetMask("Plant", "TorchWood")))
        {
            if (col != null && col.TryGetComponent<Plant>(out var plant) && plant.thePlantRow == theZombieRow)
                plant.TakeDamage(theAttackDamage);
        }
    }

    public virtual void AnimOpenFire2()
    {
        Vector3 origin = (shoot != null ? shoot.position : transform.position) + new Vector3(0f, -0.5f, 0f);
        ParticleManager.Instance?.SetParticle(159, origin, theZombieRow);
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
    }

    public virtual void AttributeEvent()
    {
        if (theStatus != 43 || board == null) return;
        anim?.SetTrigger("openFire");
        if (zombieFertilize != null)
        {
            Vector3 spawnPos = new Vector3(Lawnf.GetBoxXFromColumn(-1), Lawnf.GetBoxYFromRow(-1, 5), 0f);
            Instantiate(zombieFertilize, spawnPos, Quaternion.identity, board.transform);
        }
        GameAPP.PlaySound(66, 0.5f, 1f);
        attributeCountDown = 5f;
    }
    public override void Buttered(float time = 4f, bool sprite = true) { }

    public override void SetMindControl(bool mustControl = false) { }

    public override void SetFreeze(float time) { }

    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);
    public override bool CanAttack(IDamageable target) => false;

    public override void SetCold(float time) { }
    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }


    public virtual void GetDamage()
    {
        GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));
    }

    private float GetKnockBack(float damage)
    {
        if (damage >= 300.0f) return Mathf.Min(10.0f, damage * 0.02f);
        return Mathf.Clamp(damage * 0.03f + 0.02f, 0.02f, 1.0f);
    }

    public virtual void GetKnockBack()
    {
        KnockBack(GetKnockBack(100f), 0);
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public virtual void UpdateColor()
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (theHealth > 0f) theSpeed = Mathf.Max(0.35f, theSpeed);
    }
    public virtual void ZombieUpdate(float dt)
    {
        if (theStatus == 1 || GameAPP.theGameStatus != 0) return;
        if (stems != null)
        {
            float sx = shadow != null ? shadow.transform.position.x : transform.position.x;
            float scaleX = Mathf.Clamp((x - sx) / 20f, 0f, 1f) + 1f;
            foreach (var stem in stems)
                if (stem != null) stem.localScale = new Vector3(scaleX, 1f, 1f);
        }
        if (theStatus == 0)
            花苞形态(dt);
        else if (theStatus == 43)
            僵尸形态(dt);
    }

    protected override void Start()
    {
        base.Start();
        if (anim != null) anim.Play("buded");
        budTimer = 15f;
        zombieTimer = 30f;
        if (TryGetComponent<Collider2D>(out var col))
            col.callbackLayers |= LayerMask.GetMask("Bullet");
        x = shadow != null ? shadow.transform.position.x : transform.position.x;
    }

    protected override void BodyTakeDamage(int theDamage) { }

    public override void Die(int reason = 0) => base.Die(reason);

    public virtual void 花苞形态(float dt = 0f)
    {
        budTimer -= dt;
        if (budTimer <= 0f && !渐变中)
        {
            budTimer = 15f;
            渐变到植物().Forget();
        }
    }

    public virtual void 僵尸形态(float dt = 0f)
    {
        zombieTimer -= dt;
        if (zombieTimer <= 0f && !渐变中)
        {
            zombieTimer = 30f;
            渐变到僵尸().Forget();
        }
    }

    public virtual async UniTaskVoid 渐变到植物()
    {
        渐变中 = true;
        var token = this.GetCancellationTokenOnDestroy();
        this.ChangeStatus(43);
        float t = 0f;
        while (t < 0.6f && !token.IsCancellationRequested)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / 0.6f);
            if (p != null) foreach (var sr in p) if (sr != null) sr.color = new Color(1f, 1f, 1f, a);
            if (z != null) foreach (var sr in z) if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - a);
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) break;
        }
        渐变中 = false;
    }

    public virtual async UniTaskVoid 渐变到僵尸()
    {
        渐变中 = true;
        var token = this.GetCancellationTokenOnDestroy();
        this.ChangeStatus(0);
        float t = 0f;
        while (t < 0.6f && !token.IsCancellationRequested)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / 0.6f);
            if (z != null) foreach (var sr in z) if (sr != null) sr.color = new Color(1f, 1f, 1f, a);
            if (p != null) foreach (var sr in p) if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - a);
            if (await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow()) break;
        }
        渐变中 = false;
    }

    protected override void DieEvent()
    {
        base.DieEvent();
        if (board != null && board.griditemArray != null)
        {
            foreach (var go in new List<GameObject>(board.griditemArray))
            {
                if (go != null && go.TryGetComponent<FreezedPlant>(out var fp) && fp.Team == Team.Player)
                    fp.SetEntity(Team.Player);
            }
        }
    }

    protected virtual void OnTriggerEnter2D(Collider2D collision)
    {
        if (theStatus != 0 || 渐变中 || collision == null) return;
        if (collision.TryGetComponent<Bullet>(out var b) && !b.isZombieBullet)
        {
            b.Die();
            blockCount++;
            flashTime = 0.2f;
            GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
            ParticleManager.Instance?.SetParticle(33, b.transform.position, Mathf.Clamp(b.theBulletRow, 0, 11));
            int threshold = Mathf.RoundToInt(theMaxHealth * 0.33f) + 50;
            if (blockCount >= threshold)
            {
                blockCount = 0;
                if (board != null && board.createPlant != null)
                {
                    int col = Mathf.Clamp(this.GetColumn(), 0, Mathf.Max(0, board.columnNum - 1));
                    var spawned = board.createPlant.SetPlant(col, theZombieRow, 254, isFreeSet: true);
                    if (spawned != null && spawned.TryGetComponent<Plant>(out var pl))
                        pl.Die(8);
                }
                ApplyDamage(DamageType.Normal, Lawnf.ToInt(Lawnf.Multiply(theMaxHealth, 0.03f)));
            }
        }
    }
}
