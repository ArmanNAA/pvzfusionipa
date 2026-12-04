using UnityEngine;
using UnityEngine.Rendering;

public class BigSpikeRock : SpikeRock
{
    public GameObject bigSpikePrefab;
    [SerializeField] private float range = 1f;

    private sealed class SpikeState
    {
        public GameObject instance;
        public Animator animator;
        public SortingGroup sortingGroup;
        public Zombie target;
        public Vector3 position;
        public float recoverCountdown;
        public float elapsed;
        public bool attacking;
        public bool hit;
    }

    private const float SpikeRecoverTime = 30f;
    private const float SpikeHitTime = 0.08f;
    private const float SpikeAnimationTime = 0.4f;
    private static readonly int SpikeShootState = Animator.StringToHash("shoot");
    private readonly SpikeState[] spikes = { new SpikeState(), new SpikeState(), new SpikeState() };
    private bool deathRequested;

    private bool CanAttackNow => board != null && GameAPP.theGameStatus == 0 && anim != null &&
        anim.speed != 0f && !deathRequested && this.IsPlantActive();

    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0 && !deathRequested)
            UpdateSpikes(Time.deltaTime);
    }

    protected override Collider2D[] GetContactColliders() =>
        Physics2D.OverlapBoxAll(transform.position + new Vector3(0.67f, 0.5f), new Vector2(range, 2f), 0f, zombieLayer);

    protected override void UpdateAttackCountDown()
    {
        if (!CanAttackNow) return;
        float workSpeed = 1f;
        if (TryGetComponent<HoverGardenPlant>(out var gardenPlant))
            workSpeed = gardenPlant.AnimationWorkSpeed;
        thePlantAttackCountDown -= Time.deltaTime * workSpeed * (1f + this.GetExtraState().attackSpeedAdder);
    }

    protected override void ReadyToAttack()
    {
        if (!CanAttackNow) return;
        base.ReadyToAttack();

        if (bigSpikePrefab == null) return;
        foreach (SpikeState spike in spikes)
        {
            if (spike.recoverCountdown <= 0f && !spike.attacking && FindSpikeTarget() != null)
            {
                anim.SetTrigger("attack");
                return;
            }
        }
    }

    protected override void AnimAttack()
    {
        if (!CanAttackNow) return;
        base.AnimAttack();
        if (bigSpikePrefab == null || deathRequested || thePlantHealth <= 0) return;

        foreach (SpikeState spike in spikes)
        {
            if (spike.attacking || spike.recoverCountdown > 0f) continue;
            Zombie target = FindSpikeTarget();
            if (target == null) break;
            StartSpike(spike, target);
        }
    }

    protected override void HitContactTarget(Zombie zombie) => OnAttack(zombie);

    protected override void OnAttack(Zombie zombie)
    {
        int damage = attackDamage;
        HitSpikeTarget(zombie, damage, damage);
    }

    private bool CanSpikeTarget(Zombie zombie)
    {
        float vision = IOSDisplayAdapter.UsesLetterbox
            ? Mathf.Max(9.2f, CreateZombie.GetDefaultEntranceX(board) + 0.05f) : 9.2f;
        return zombie != null && zombie.gameObject.activeInHierarchy && zombie.board == board &&
            zombie.transform.position.x < vision && SearchUniqueZombie(zombie) &&
            board.GetBoxType(zombie.GetColumn(), zombie.theZombieRow) != BoxType.Water;
    }

    private Zombie FindSpikeTarget()
    {
        Zombie nearest = null;
        float bestDistance = float.MaxValue;
        Vector3 origin = transform.position;
        foreach (var candidate in board.zombieArray)
        {
            if (candidate == null || !candidate.TryGetComponent<Zombie>(out var zombie) || !CanSpikeTarget(zombie))
                continue;
            bool targeted = false;
            foreach (SpikeState spike in spikes)
                targeted |= spike.attacking && spike.target == zombie;
            if (targeted) continue;

            float distance = (zombie.transform.position - origin).sqrMagnitude;
            if (distance >= bestDistance) continue;
            nearest = zombie;
            bestDistance = distance;
        }
        return nearest;
    }

    private void StartSpike(SpikeState spike, Zombie target)
    {
        if (spike.instance == null)
        {
            spike.instance = Instantiate(bigSpikePrefab, target.transform.position, Quaternion.identity, transform);
            spike.animator = spike.instance.GetComponent<Animator>();
            if (spike.animator != null) spike.animator.speed = 0f;
            if (!spike.instance.TryGetComponent(out spike.sortingGroup))
                spike.sortingGroup = spike.instance.AddComponent<SortingGroup>();
            spike.sortingGroup.sortAtRoot = true;
        }

        spike.target = target;
        spike.elapsed = 0f;
        spike.attacking = true;
        spike.hit = false;
        FollowTarget(spike);
        spike.instance.transform.position = spike.position;
        spike.instance.SetActive(true);
        SampleSpikeAnimation(spike);
    }

    private void FollowTarget(SpikeState spike)
    {
        spike.position = spike.target.transform.position;
        spike.sortingGroup.sortingLayerName = $"bullet{board.VisualRow(spike.target.theZombieRow)}";
    }

    private void UpdateSpikes(float deltaTime)
    {
        foreach (SpikeState spike in spikes)
        {
            spike.recoverCountdown = Mathf.Max(0f, spike.recoverCountdown - deltaTime);
            if (!spike.attacking || anim == null || anim.speed == 0f) continue;
            if (spike.instance == null || (!spike.hit && !CanSpikeTarget(spike.target)))
            {
                StopSpike(spike);
                continue;
            }

            spike.elapsed += deltaTime;
            if (!spike.hit)
            {
                FollowTarget(spike);
                if (spike.elapsed >= SpikeHitTime)
                {
                    spike.hit = true;
                    if (KillSpikeVehicle(spike.target))
                        spike.recoverCountdown = SpikeRecoverTime;
                    else
                    {
                        OnAttack(spike.target);
                        GameAPP.PlaySound(Random.Range(0, 3), 0.5f, 1f);
                    }
                }
            }

            if (deathRequested || spike.instance == null) return;
            spike.instance.transform.position = spike.position;
            SampleSpikeAnimation(spike);
            if (spike.elapsed >= SpikeAnimationTime) StopSpike(spike);
        }
    }

    private static bool KillSpikeVehicle(Zombie target)
    {
        if (!TypeMgr.IsDriverZombie(target.theZombieType)) return false;
        target.gameObject.SendMessage("KillByCaltrop", SendMessageOptions.DontRequireReceiver);
        GameAPP.PlaySound(77, 0.5f, 1f);
        return true;
    }

    private static void SampleSpikeAnimation(SpikeState spike)
    {
        if (spike.animator == null) return;
        spike.animator.Play(SpikeShootState, 0, Mathf.Clamp01(spike.elapsed / SpikeAnimationTime));
        spike.animator.Update(0f);
    }

    private static void StopSpike(SpikeState spike)
    {
        spike.attacking = false;
        spike.target = null;
        if (spike.instance != null) spike.instance.SetActive(false);
    }

    private void OnDisable()
    {
        foreach (SpikeState spike in spikes) StopSpike(spike);
    }

    public override void Die(int reason = 0)
    {
        if (deathRequested) return;
        deathRequested = true;
        base.Die(reason);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        EventManager.RemoveOwner(this);
        foreach (SpikeState spike in spikes)
        {
            StopSpike(spike);
            if (spike.instance != null) Destroy(spike.instance);
            spike.instance = null;
            spike.animator = null;
            spike.sortingGroup = null;
        }
    }
}
