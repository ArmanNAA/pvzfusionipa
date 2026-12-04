using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine;

public class ZombieBoss : Zombie
{
    public int targetRow;
    public int targetColumn;
    public int ballType;
    public int summonCount;
    public int spawnCount;
    public int summonBallCount;
    public float summonTime;
    public float ballCountDown;
    public bool ball;
    public Animator animDriver;
    public Animator animRV;
    public Transform ballPosition;
    public Transform spawnPosition;
    public SpriteRenderer eye;
    public GameObject head;
    public GameObject thumb;
    public GameObject jaw;
    public GameObject hand;
    public GameObject foot_inner;
    public GameObject foot_outter;
    public GameObject eyes;

    private const int BossEntranceStatus = 21;
    private enum BossPhase { Entrance, Idle, Spawn, Stomp, Rv, HeadEnter, Head, HeadLeave, Bungi }
    [SerializeField] private BossPhase bossStatus;
    private bool CanUseSkills => theHealth >= theMaxHealth / 3;
    internal bool UsesAuthoredChoreography => GetType() == typeof(ZombieBoss) || this is ZombieBoss2;

    private static readonly ZombieType[] LateSummons =
    {
        (ZombieType)0, (ZombieType)2, (ZombieType)4, (ZombieType)3, (ZombieType)5, (ZombieType)8,
        (ZombieType)9, (ZombieType)20, (ZombieType)24, (ZombieType)30, (ZombieType)32, (ZombieType)34,
        (ZombieType)31, (ZombieType)112, (ZombieType)33, (ZombieType)35, (ZombieType)23, (ZombieType)7
    };

    protected float _portActionTimer = 2.5f;

    protected override void Awake()
    {
        base.Awake();
        theMaxHealth = Mathf.Max(theMaxHealth, 40000);
        theHealth = theMaxHealth;
        if (UsesAuthoredChoreography)
        {
            theStatus = BossEntranceStatus;
            bossStatus = BossPhase.Entrance;
            if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
        }
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        if (UsesAuthoredChoreography)
        {
            BossUpdate(dt);
            return;
        }
        _portActionTimer -= dt;
        if (_portActionTimer <= 0f)
        {
            _portActionTimer = 6.0f;
            AnimSpawn();
        }
    }

    public override void AddPoisonLevel() { }

    public override void SetCold(float time)
    {
        if (theStatus == 0) base.SetCold(time);
    }

    public override void SetFreeze(float time)
    {
        if (theStatus == 0) base.SetFreeze(time);
    }
    public virtual void AnimBungi()
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1) return;
        SetBungi(1);
        SetBungi(2);
        SetBungi(3);
    }

    public virtual void AnimCrash()
    {
        if (UsesAuthoredChoreography)
        {
            if (!CanUseSkills) return;
            bool crushed = false;
            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (plant == null || plant.thePlantHealth <= 0 || plant.thePlantColumn <= 5 || Mathf.Abs(plant.thePlantRow - targetRow) > 1)
                    continue;
                plant.Crashed(this);
                crushed = true;
            }
            if (crushed)
            {
                GameAPP.PlaySound(Random.Range(8, 10), 0.5f, 1f);
                ScreenShake.TriggerShake(0.15f);
            }
            return;
        }
        GameAPP.PlaySound(Random.Range(8, 10), 0.5f, 1f);
        ScreenShake.TriggerShake();
        var plants = Lawnf.Get1x1Plants(targetColumn, targetRow);
        if (plants != null)
        {
            foreach (var p in plants)
                if (p != null) p.Crashed();
        }
    }
    public virtual void AnimFootSound()
    {
        ScreenShake.TriggerShake(0.02f);
        GameAPP.PlaySound(74, 0.5f, 1f);
    }
    public virtual void AnimPutBall()
    {
        if (UsesAuthoredChoreography)
        {
            if (board == null || ballPosition == null) return;
            bool icy = ballType == 1;
            var prefab = Resources.Load<GameObject>(icy ? "zombies/_image/IceBall" : "zombies/_image/FireBall");
            if (prefab == null) return;
            Vector3 origin = ballPosition.position;
            float x = origin.x - 1f;
            float y = board.SceneLayout?.HeightAtX(targetRow, x) ?? (Mouse.Instance != null ? Mouse.Instance.GetLandY(x, targetRow) : origin.y);
            GameAPP.PlaySound(151, 0.5f, 1f);
            CreateParticle.SetParticle(icy ? 77 : 76, origin + new Vector3(-0.5f, 0.1f, 0f), targetRow);
            var spawn = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, board.transform);
            if (spawn.TryGetComponent<ZombieBall>(out var projectile))
            {
                projectile.theBallRow = targetRow;
                projectile.boss = true;
                projectile.StartBigger();
                summonBallCount++;
            }
            if (TryGetComponent<SortingGroup>(out var order) && spawn.TryGetComponent<SortingGroup>(out var projectileOrder))
            {
                projectileOrder.sortingLayerID = order.sortingLayerID;
                projectileOrder.sortingOrder = order.sortingOrder + 1;
            }
            return;
        }
        GameAPP.PlaySound(151, 0.6f, 1f);
        CreateParticle.SetParticle(76, transform.position, Mathf.Clamp(targetRow, 0, 5));
        CreateParticle.SetParticle(77, transform.position, Mathf.Clamp(targetRow, 0, 5));
        if (CreateBullet.Instance != null)
        {
            var go = CreateBullet.Instance.SetBullet(transform.position.x - 0.8f, transform.position.y + 0.5f, targetRow, ballType > 0 ? ballType : 10, 0);
            if (go != null && go.TryGetComponent<Bullet>(out var b))
            {
                b.isZombieBullet = true;
                b.Damage = 300;
            }
        }
    }
    public virtual void AnimRv()
    {
        bool crushed = false;
        foreach (var plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantHealth <= 0 ||
                plant.thePlantRow < targetRow || plant.thePlantRow > targetRow + 1 ||
                plant.thePlantColumn < targetColumn || plant.thePlantColumn > targetColumn + 2)
                continue;

            if (!TravelRoguePlant.HasCrushProtection(plant))
                plant.Crashed();
            crushed = true;
        }
        if (crushed) GameAPP.PlaySound(Random.Range(8, 10), 0.5f, 1f);
        GameAPP.PlaySound(120, 0.5f, 1f);
    }
    public virtual void AnimSpawn()
    {
        if (board == null || theStatus == 1) return;
        if (!UsesAuthoredChoreography)
        {
            if (CreateZombie.Instance != null)
            {
                int row = Random.Range(0, Mathf.Max(1, board.roadNum));
                CreateZombie.Instance.SpawnCombatZombie(row, (int)GetZombieType(), 7.5f, false);
            }
            return;
        }
        spawnCount--;
        summonCount++;
        if (GameLevel.RogueShooting.ShootingManager.Instance != null)
        {
            GameLevel.RogueShooting.ShootingManager.Instance.BossSpawn(this);
            return;
        }
        if (CreateZombie.Instance != null && spawnPosition != null)
            CreateZombie.Instance.SpawnCombatZombie(targetRow, (int)GetZombieType(), spawnPosition.position.x, false);
    }
    public virtual void BossUpdate() => BossUpdate(Time.deltaTime);

    public virtual void BossUpdate(float dt)
    {
        if (bossStatus == BossPhase.Idle)
        {
            if (spawnCount > 0)
                SpawnUpdate(dt);
            else
            {
                bossStatus = BossPhase.HeadEnter;
                ball = false;
                anim?.SetTrigger("head_enter");
                GameAPP.PlaySound(149, 0.5f, 1f);
            }
        }
        else if (bossStatus == BossPhase.Head && !ball && theSpeed > 0f)
            HeadUpdate(dt);
    }
    public override void Buttered(float time = 4f, bool sprite = true)
    {
        theButterCountDown = 0f;
    }
    public virtual void CanAttack()
    {
        isAttacking = false;
    }

    public override bool CanAttack(IDamageable target) => false;

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (!UsesAuthoredChoreography) base.OnTriggerStay2D(collision);
    }
    public System.Collections.IEnumerator ColoredEye(Color color)
    {
        if (eye != null) eye.color = color;
        yield return new WaitForSeconds(0.5f);
        if (eye != null) eye.color = Color.white;
    }
    public virtual void ColoredEye()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (eye != null) eye.color = Color.red;
    }
    public virtual async void DieAnimOver()
    {
        var token = this.GetCancellationTokenOnDestroy();
        bool cancelled = await Cysharp.Threading.Tasks.UniTask.Delay(System.TimeSpan.FromSeconds(1.2f),
            cancellationToken: token).SuppressCancellationThrow();
        if (!cancelled && this != null) Die();
    }
    public virtual void DieExplode()
    {
        if (this == null) return;
        if (theZombieRow < 0) theZombieRow = 0;
        theZombieAttackCountDown = Mathf.Max(0f, theZombieAttackCountDown);
        if (theStatus != 1 && Board.Instance != null) theButterCountDown = Mathf.Max(0f, theButterCountDown);
        GameAPP.PlaySound(43, 0.5f, 1f);
        CreateParticle.SetParticle(75, transform.position, 0);
        ScreenShake.TriggerShake();
    }
    public virtual void DriverDie()
    {
        animDriver?.SetTrigger("Die");
    }
    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true) { }

    public override void Garliced(bool playSound = false, bool certainRow = false) { }

    public override void SetMindControl(bool mustControl = false) { }

    public virtual void FootCrash()
    {
        if (!CanUseSkills) return;
        targetRow = Mathf.Clamp(targetRow, 0, 3);
        anim?.SetTrigger($"stomp{targetRow + 1}");
        bossStatus = BossPhase.Stomp;
    }
    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? System.Math.Min(damage, 5000L) : damage;
    }

    public override void TakeDamage(int theDamageType, int theDamage)
    {
        if (theStatus == BossEntranceStatus) return;
        base.TakeDamage(theDamageType, theDamage);
    }


    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public virtual void GetDamage()
    {
        GetDamage(0, (DamageType)0, false, (MixData.PlantType)(-1));
    }
    public virtual ZombieType GetZombieType()
    {
        if (summonCount <= 4) return (ZombieType)0;
        if (summonCount <= 7) return (ZombieType)2;
        return LateSummons[Random.Range(0, LateSummons.Length)];
    }
    public virtual void HeadUpdate() => HeadUpdate(Time.deltaTime);

    public virtual void HeadUpdate(float dt)
    {
        if (board == null || anim == null) return;
        ballCountDown -= dt;
        if (ballCountDown >= 0f) return;
        targetRow = Random.Range(0, Mathf.Min(5, board.roadNum));
        bool jalapeno = false;
        bool iceShroom = false;
        var cards = ConveyManager.Instance?.cardsOnBelt;
        if (cards != null)
        {
            foreach (var card in cards)
            {
                if (card == null) continue;
                jalapeno |= card.theSeedType == (int)MixData.PlantType.Jalapeno;
                iceShroom |= card.theSeedType == (int)MixData.PlantType.IceShroom;
            }
        }
        ballType = jalapeno == iceShroom ? Random.Range(0, 2) : jalapeno ? 1 : 0;
        if (eyes != null && eyes.transform.childCount > ballType)
            eyes.transform.GetChild(ballType).gameObject.SetActive(true);
        ball = true;
        anim.SetTrigger($"attack{targetRow + 1}");
        animDriver?.SetTrigger("drive");
        GameAPP.PlaySound(149, 0.5f, 1f);
        ballCountDown = 10f;
    }
    public override void ChangeRow(int targetRow) { }

    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public virtual void MachineSound2()
    {
        GameAPP.PlaySound(3);
    }
    public override void RealKnockBack(float x) { }
    public virtual void RemoveDeBuff()
    {
        RemoveBuff((int)EffectType.Cold);
        RemoveBuff((int)EffectType.Freeze);
        RemoveBuff((int)EffectType.Jala);
        RemoveBuff((int)EffectType.Ember);
        RemoveBuff((int)EffectType.IceDoomFreeze);
        ClearFreeze();
        theSlowCountDown = 0f;
        theButterCountDown = 0f;
        freezeLevel = 0;
        isJalaed = false;
    }
    public virtual void RvPositionUpdate()
    {
        if (animRV == null) return;
        Transform rvShadow = animRV.transform.Find("Shadow");
        if (rvShadow == null) return;
        Vector3 position = new Vector3(Lawnf.GetBoxXFromColumn(targetColumn), Lawnf.GetBoxYFromRow(targetRow), rvShadow.position.z);
        animRV.transform.position += position - rvShadow.position;
    }

    public virtual void SetBungi() => SetBungi(targetColumn);

    public virtual void SetBungi(int column)
    {
        if (CreateZombie.Instance == null || board == null || board.boxType == null || column < 0 || column >= board.boxType.GetLength(0)) return;
        var spawned = CreateZombie.Instance.SpawnCombatZombie(0, (int)ZombieType.BungiZombie, 9.9f, false);
        if (spawned != null && spawned.TryGetComponent<BungiZombie>(out var bungi))
            bungi.SetBossTarget(this, column);
    }
    public override void SetPoison(float time = 10f) { }
    public virtual void Skill()
    {
        if (board == null || anim == null || theStatus == 1) return;
        if (theHealth > theMaxHealth * 0.5f)
        {
            bossStatus = BossPhase.Bungi;
            anim.SetTrigger("bungi");
            return;
        }
        targetRow = Random.Range(0, Mathf.Min(4, board.roadNum));
        targetColumn = Random.Range(0, 3);
        RvPositionUpdate();
        bossStatus = BossPhase.Rv;
        anim.SetTrigger("rv");
    }
    public virtual void SpawnUpdate() => SpawnUpdate(Time.deltaTime);

    public virtual void SpawnUpdate(float dt)
    {
        if (board == null || anim == null) return;
        summonTime -= dt;
        if (summonTime >= 0f) return;
        summonTime = 4f;
        if (CanUseSkills && Random.Range(0, 4) == 0)
        {
            foreach (var plant in Lawnf.GetAllPlants(board))
            {
                if (plant == null || plant.thePlantHealth <= 0 || plant.thePlantColumn <= 5) continue;
                targetRow = plant.thePlantRow;
                FootCrash();
                return;
            }
        }
        targetRow = Random.Range(0, Mathf.Min(5, board.roadNum));
        bossStatus = BossPhase.Spawn;
        anim.SetTrigger($"spawn{targetRow + 1}");
        GameAPP.PlaySound(150, 0.5f, 1f);
    }

    internal void EnterBodyIdle()
    {
        if (theStatus == 1) return;
        bossStatus = BossPhase.Idle;
        summonTime = 4f;
    }

    internal void EnterHead()
    {
        if (theStatus == 1) return;
        bossStatus = BossPhase.Head;
        theStatus = 0;
        ballCountDown = 3f;
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = true;
    }

    internal void FinishHeadAttack()
    {
        if (theStatus == 1) return;
        spawnCount = Random.Range(4, 8);
        anim?.SetTrigger("head_leave");
        if (eyes != null)
            for (int i = 0; i < Mathf.Min(2, eyes.transform.childCount); i++)
                eyes.transform.GetChild(i).gameObject.SetActive(false);
    }

    internal void LeaveHead()
    {
        if (theStatus == 1) return;
        bossStatus = BossPhase.HeadLeave;
        theStatus = BossEntranceStatus;
        if (TryGetComponent<Collider2D>(out var collider)) collider.enabled = false;
        RemoveDeBuff();
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        base.BodyTakeDamage(theDamage);
        if (Lawnf.ValueBetween(theHealth, theMaxHealth / 3, (2L * theMaxHealth) / 3))
        {
            for (int i = 0; i < Mathf.Min(transform.childCount, 2); i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.TryGetComponent<Renderer>(out var r) && c.name.Contains("arm"))
                    r.enabled = false;
            }
        }
        if (!CanUseSkills)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var c = transform.GetChild(i);
                if (c != null && c.name.Contains("outer"))
                    c.gameObject.SetActive(false);
            }
        }
    }

    protected override void DieEvent()
    {
        RemoveDeBuff();
        GameAPP.PlaySound(112, 0.5f, 1f);
        DieExplode();
        base.DieEvent();
    }
}
