using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

public class UltimateFootballDrownBoss : Zombie
{
    public Transform weapon;
    public Transform weaponTip;
    public float tridentStayTime = 9f;
    public float summonInterval = 3f;
    public float lightningDuration = 3f;
    public float lightningInterval = 0.25f;
    public int lightningDamage = 120;
    public float dashDuration = 0.32f;
    public int lightningRushCount = 10;
    public float lightningRushStepTime = 0.18f;
    public float lightningRushRadius = 0.65f;
    public float tridentFlightSpeed = 15f;
    public float tridentArcHeight = 1.15f;
    public float stormFadeInTime = 1.6f;
    public float stormFadeOutTime = 3.2f;
    public float stormRainVolume = 0.4f;
    public float stormThunderVolume = 0.7f;

    [SerializeField] private new List<Transform> changeSprites = new List<Transform>();

    private enum SkillState
    {
        Throw, Flight, Wait, Summon, Strike, DashOut, Pickup, DashBack, Raise, Channel, Rush, Recover
    }

    private sealed class ArmPoseBinding
    {
        public Transform upper;
        public Transform lower;
        public Transform hand;
        public Vector3 shoulder;
        public Vector3 upperStart;
        public Vector3 upperEnd;
        public Vector3 lowerStart;
        public Vector3 lowerEnd;
        public Vector3 wrist;
    }

    private sealed class StormWeather
    {
        public Board board;
        public GameObject root;
        public readonly HashSet<UltimateFootballDrownBoss> bosses = new HashSet<UltimateFootballDrownBoss>();
        public readonly List<SpriteRenderer> clouds = new List<SpriteRenderer>();
        public readonly List<RainControl> suspendedRain = new List<RainControl>();
        public readonly List<ParticleSystem> suspendedParticles = new List<ParticleSystem>();
        public readonly List<AudioSource> suspendedAudio = new List<AudioSource>();
        public SpriteRenderer shade;
        public SpriteRenderer flash;
        public Sprite solid;
        public Texture2D texture;
        public ParticleSystem rain;
        public ParticleSystem ripples;
        public Material rainMaterial;
        public Material rippleMaterial;
        public AudioSource rainAudio;
        public AudioSource thunder;
        public AudioClip rainClip;
        public float intensity;
        public float flashTime;
        public float clock;
        public float nextThunder;
        public float fadeIn;
        public float fadeOut;
        public float rainVolume;
        public float thunderVolume;
    }

    private static StormWeather storm;

    private readonly Dictionary<string, float> animationLengths = new Dictionary<string, float>();
    private readonly List<Plant> plantBuffer = new List<Plant>();
    private readonly List<UltimateFootballDrownBossEffect> skillEffects = new List<UltimateFootballDrownBossEffect>();
    private readonly List<SpriteRenderer> rushHiddenSprites = new List<SpriteRenderer>();

    private SkillState skillState;
    private bool skillReady;
    private bool eventHandled;
    private float stateTime;
    private float groundTime;
    private float summonTime;
    private float damageTime;
    private float afterimageTime;
    private Vector3 homePosition;
    private int homeRow;

    private Transform thrownWeapon;
    private Transform weaponGrip;
    private ArmPoseBinding[] armPoseBindings;
    private Vector3 tridentPosition;
    private int tridentRow;
    private Vector3 flightStart;
    private Quaternion flightRotation;
    private Quaternion landingRotation;
    private Vector3 tipOffset;
    private float flightDuration;
    private float flightHeight;
    private bool throwRecovered;
    private bool tridentLanded;
    private Vector3 pickupStart;
    private Quaternion pickupRotation;
    private float pickupTime = -1f;
    private Plant lightningTarget;
    private Vector3 moveStart;
    private Vector3 moveEnd;
    private int rushStep;

    private GameObject ballLightning;
    private SpriteRenderer ballGlow;
    private SpriteRenderer ballCore;
    private TrailRenderer ballTrail;
    private Material ballMaterial;
    private Sprite ballSprite;
    private Texture2D ballTexture;
    private float ballAge;
    private float ballFadeTime;

    public bool HasBallLightning => ballLightning != null && ballLightning.activeSelf;
    public bool HasActiveStorm => storm != null && storm.bosses.Contains(this);
    public bool TridentThrown => thrownWeapon != null;

    private bool CanUseSkills => skillReady && GameAPP.theGameStatus == 0 && theStatus != (int)ZombieStatus.Dying
        && board != null && !board.over;

    protected override void Awake()
    {
        base.Awake();
        if (weapon == null) weapon = transform.Find("Weapon");
        if (shoot == null) shoot = transform.Find("Shoot");
        if (weaponTip == null && weapon != null) weaponTip = weapon.Find("LightningTip");
        BindArmPose();
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in anim.runtimeAnimatorController.animationClips)
                animationLengths[clip.name] = clip.length;
        }
    }

    protected override void Start()
    {
        if (board == null || board.roadNum <= 0)
            return;
        base.Start();
        homeRow = Mathf.Clamp(theZombieRow, 0, board.roadNum - 1);
        homePosition = GetGroundPosition(Lawnf.GetBoxXFromColumn(board.columnNum - 1), homeRow);
        skillReady = true;
        ChangeStatus((int)ZombieStatus.Default);
        MoveTo(homePosition, homeRow);
        AcquireStormWeather();
        BeginThrow();
        GameAPP.ChangeMusic(MusicType.SeaBoss);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (anim != null && theStatus != (int)ZombieStatus.Dying)
            anim.speed = GameAPP.theGameStatus == 0 ? 1f : 0f;
        if (CanUseSkills) UpdateBallLightning(dt);
    }

    protected override void OnAnimatorMove() { }
    protected override void AttackUpdate() { }
    protected override void OnTriggerStay2D(Collider2D collision) { }
    public override bool CanAttack(IDamageable target) => false;

    private void LateUpdate() => AlignArmPose();

    private void BindArmPose()
    {
        Transform body = transform.Find("Zombie_polevaulter_body");
        if (body == null) return;

        var outer = new ArmPoseBinding
        {
            upper = body.Find("Zombie_polevaulter_outerarm_upper"),
            lower = body.Find("Zombie_polevaulter_outerarm_lower"),
            hand = body.Find("Zombie_outerarm_hand"),
            upperStart = new Vector3(0.04f, 0.32f),
            upperEnd = new Vector3(0.04f, -0.34f),
            lowerStart = new Vector3(0.205f, 0.4f),
            lowerEnd = new Vector3(-0.14f, -0.3f),
            wrist = new Vector3(0f, 0.355f)
        };
        var inner = new ArmPoseBinding
        {
            upper = body.Find("Zombie_polevaulter_innerarm_upper"),
            lower = body.Find("Zombie_polevaulter_innerarm_lower"),
            hand = body.Find("Zombie_polevaulter_innerhand"),
            upperStart = new Vector3(0.27f, 0.035f),
            upperEnd = new Vector3(-0.27f, -0.055f),
            lowerStart = new Vector3(0.13f, -0.46f),
            lowerEnd = new Vector3(0.065f, 0.48f),
            wrist = new Vector3(0.065f, -0.285f)
        };
        armPoseBindings = new[] { outer, inner };
        foreach (var arm in armPoseBindings)
        {
            if (arm.upper != null)
                arm.shoulder = arm.upper.localPosition
                    + arm.upper.localRotation * Vector3.Scale(arm.upper.localScale, arm.upperStart);
        }
        if (weapon != null) weaponGrip = weapon.Find("Grip");
    }

    private void AlignArmPose()
    {
        if (armPoseBindings == null) return;
        foreach (var arm in armPoseBindings)
        {
            if (arm.upper == null || arm.lower == null || arm.hand == null) continue;
            arm.upper.localPosition = arm.shoulder
                - arm.upper.localRotation * Vector3.Scale(arm.upper.localScale, arm.upperStart);
            arm.lower.position = arm.upper.TransformPoint(arm.upperEnd) - arm.lower.TransformVector(arm.lowerStart);
            arm.hand.position = arm.lower.TransformPoint(arm.lowerEnd) - arm.hand.TransformVector(arm.wrist);
        }

        if (weapon == null || weaponGrip == null || armPoseBindings[0].hand == null) return;
        Vector3 grip = armPoseBindings[0].hand.TransformPoint(new Vector3(-0.035f, -0.07f));
        if (armPoseBindings[1].hand != null)
        {
            float blend = Mathf.Clamp01((2.85f - weaponGrip.localPosition.x) / 2.85f);
            Vector3 otherGrip = armPoseBindings[1].hand.TransformPoint(new Vector3(0f, 0.03f));
            grip = Vector3.Lerp(grip, otherGrip, blend);
        }
        weapon.position = grip - weapon.TransformVector(weaponGrip.localPosition);
    }

    protected override void ZombieUpdate(float dt)
    {
        if (!CanUseSkills) return;

        stateTime += dt;
        UpdatePickupAttachment(dt);
        skillEffects.RemoveAll(effect => effect == null);
        switch (skillState)
        {
            case SkillState.Throw:
                if (AnimationTimedOut("throw")) AnimThrowTrident();
                break;
            case SkillState.Flight:
                UpdateFlight();
                break;
            case SkillState.Wait:
            case SkillState.Summon:
                UpdateWaiting(dt);
                break;
            case SkillState.Strike:
                if (AnimationFinished("dashReady")) BeginDash(false);
                break;
            case SkillState.DashOut:
            case SkillState.DashBack:
                UpdateDash(dt);
                break;
            case SkillState.Pickup:
                if (AnimationTimedOut("pickup"))
                {
                    AnimPickupTrident();
                    AnimFinishPickup();
                }
                break;
            case SkillState.Raise:
                if (AnimationTimedOut("raise")) AnimCallLightning();
                break;
            case SkillState.Channel:
                UpdateChannel(dt);
                break;
            case SkillState.Rush:
                UpdateRush();
                break;
            case SkillState.Recover:
                if (AnimationTimedOut("recover")) AnimFinishRecover();
                break;
        }
    }

    private void SetState(SkillState state, string animation = null)
    {
        skillState = state;
        stateTime = 0f;
        eventHandled = false;
        if (animation == null || anim == null || anim.runtimeAnimatorController == null)
            return;
        foreach (var parameter in anim.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name != "GoDie")
                anim.ResetTrigger(parameter.nameHash);
        }
        anim.SetTrigger(animation);
    }

    private bool AnimationTimedOut(string name)
    {
        float duration = animationLengths.TryGetValue(name, out float length) ? length : 0.8f;
        return stateTime >= duration + 0.2f;
    }

    private bool AnimationFinished(string name)
    {
        if (anim != null && anim.isInitialized)
        {
            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == Animator.StringToHash(name) && state.normalizedTime >= 0.96f)
                return true;
        }
        return AnimationTimedOut(name);
    }

    private Vector3 GetGroundPosition(float x, int row)
    {
        float y = board.SceneLayout?.HeightAtX(row, x)
            ?? (Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row));
        if (board.boardTag.isRoof) y += 0.3f;
        return new Vector3(x, y, transform.position.z);
    }

    private void MoveTo(Vector3 position, int row)
    {
        if (row != theZombieRow)
        {
            theZombieRow = Mathf.Clamp(row, 0, board.roadNum - 1);
            if (TryGetComponent<SortingGroup>(out var sorting))
                sorting.sortingLayerName = $"zombie{board.VisualRow(theZombieRow)}";
        }
        AdjustPosition(position);
        if (TryGetComponent<Rigidbody2D>(out var body))
        {
            body.position = transform.position;
            body.velocity = Vector2.zero;
        }
    }

    private int RowAt(Vector3 position)
    {
        return board.SceneLayout?.NearestRow(position)
            ?? (Mouse.Instance != null ? Mouse.Instance.GetRowFromY(position.y) : theZombieRow);
    }

    private void FaceDirection(bool right)
    {
        towards = right ? 1 : 0;
        transform.rotation = Quaternion.Euler(0f, right ? 180f : 0f, 0f);
    }

    private void GatherPlants(bool inFront = false)
    {
        plantBuffer.Clear();
        foreach (Plant plant in Lawnf.GetAllPlants(board))
        {
            if (plant == null || plant.thePlantHealth <= 0 || !plant.gameObject.activeInHierarchy ||
                plant.shadow == null || plant.thePlantColumn < 0 || plant.thePlantColumn >= board.columnNum)
                continue;
            Vector3 foot = PlantPosition(plant);
            if (!inFront || foot.x < homePosition.x - 0.1f)
                plantBuffer.Add(plant);
        }
    }

    private static Vector3 PlantPosition(Plant plant) =>
        plant.shadow != null ? plant.shadow.transform.position : plant.transform.position;

    private void BeginThrow()
    {
        RestoreRushSprites();
        ClearBallLightning();
        MoveTo(homePosition, homeRow);
        FaceDirection(false);
        if (weapon != null) weapon.gameObject.SetActive(true);
        throwRecovered = false;
        tridentLanded = false;
        lightningTarget = null;
        SetState(SkillState.Throw, "throw");
    }

    public void AnimThrowTrident()
    {
        if (!CanUseSkills || skillState != SkillState.Throw || eventHandled) return;

        AlignArmPose();
        GatherPlants(inFront: true);
        Plant target = plantBuffer.Count > 0 ? plantBuffer[Random.Range(0, plantBuffer.Count)] : null;
        tridentRow = target != null ? target.thePlantRow : homeRow;
        tridentPosition = GetGroundPosition(Lawnf.GetBoxXFromColumn(target != null ? target.thePlantColumn : 0), tridentRow);
        flightStart = weapon != null ? weapon.position : TipPosition();
        flightRotation = weapon != null ? weapon.rotation : transform.rotation;
        if (weapon != null)
        {
            thrownWeapon = Instantiate(weapon, board.transform);
            thrownWeapon.name = "BossTrident";
            thrownWeapon.SetPositionAndRotation(weapon.position, weapon.rotation);
            thrownWeapon.localScale = weapon.lossyScale;
            if (weaponTip != null)
                tipOffset = Quaternion.Inverse(flightRotation) * (weaponTip.position - weapon.position);
            var sorting = thrownWeapon.GetComponent<SortingGroup>() ?? thrownWeapon.gameObject.AddComponent<SortingGroup>();
            sorting.sortingLayerName = $"zombie{board.VisualRow(tridentRow)}";
            sorting.sortingOrder = 100;
            weapon.gameObject.SetActive(false);
        }
        flightDuration = Mathf.Clamp(Vector3.Distance(flightStart, tridentPosition) / Mathf.Max(6f, tridentFlightSpeed), 0.46f, 1.05f);
        flightHeight = Mathf.Max(0.4f, tridentArcHeight + Mathf.Abs(tridentPosition.x - flightStart.x) * 0.045f);
        SetState(SkillState.Flight);
        GameAPP.PlaySound((int)SoundType.RVthrow, 0.5f, 1f);
    }

    public void AnimFinishThrow()
    {
        if (CanUseSkills) throwRecovered = true;
    }

    private void UpdateFlight()
    {
        float t = Mathf.Clamp01(stateTime / flightDuration);
        Vector3 position = Vector3.Lerp(flightStart, tridentPosition, t) + Vector3.up * (4f * flightHeight * t * (1f - t));
        Vector3 velocity = tridentPosition - flightStart + Vector3.up * (4f * flightHeight * (1f - 2f * t));
        float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg + 180f;
        Quaternion rotation = Quaternion.Slerp(flightRotation, Quaternion.Euler(0f, 0f, angle), Mathf.SmoothStep(0f, 1f, t / 0.18f));
        if (thrownWeapon != null)
            thrownWeapon.SetPositionAndRotation(position - rotation * tipOffset, rotation);
        if (t < 1f) return;
        if (!tridentLanded)
        {
            tridentLanded = true;
            landingRotation = rotation;
            foreach (Plant plant in Lawnf.Get1x1Plants(Lawnf.GetColumnFromX(tridentPosition.x), tridentRow))
                if (plant != null) plant.TakeDamage(1000000, (int)DamageType.MaxDamage);
            ParticleManager.Instance?.SetParticle((int)ParticleType.WaterSplats, tridentPosition, tridentRow);
        }
        if (throwRecovered || stateTime >= flightDuration + 0.2f)
        {
            groundTime = 0f;
            summonTime = 0f;
            SetState(SkillState.Wait);
        }
    }

    private void UpdateWaiting(float dt)
    {
        groundTime += dt;
        summonTime += dt;
        if (thrownWeapon != null)
        {
            float sway = 4f * Mathf.Exp(-9f * groundTime) * Mathf.Sin(28f * groundTime);
            Quaternion rotation = landingRotation * Quaternion.Euler(0f, 0f, sway);
            thrownWeapon.SetPositionAndRotation(tridentPosition - rotation * tipOffset, rotation);
        }
        if (skillState == SkillState.Summon)
        {
            if (AnimationTimedOut("summon"))
            {
                AnimSummonDrown();
                AnimFinishSummon();
            }
            return;
        }
        if (groundTime >= Mathf.Max(1f, tridentStayTime))
        {
            Bolt(tridentPosition + Vector3.up * 8f, tridentPosition, tridentRow, 0.35f, 0.24f);
            PlayStormThunder();
            SetState(SkillState.Strike, "dashReady");
        }
        else if (summonTime >= Mathf.Max(0.8f, summonInterval))
        {
            summonTime = 0f;
            SetState(SkillState.Summon, "summon");
        }
    }

    public void AnimSummonDrown()
    {
        if (!CanUseSkills || skillState != SkillState.Summon || eventHandled) return;
        eventHandled = true;
        float x = Lawnf.GetBoxXFromColumn(board.columnNum - 1);
        for (int row = 0; row < board.roadNum; row++)
        {
            ParticleManager.Instance?.SetParticle(11, GetGroundPosition(x, row), row);
            board.createZombie?.SetZombie(0, row, (int)ZombieType.Drown_c, x, false, ignoreTerrain: true);
        }
        GameLevel.RogueShooting.ShootingManager.Instance?.BossSpawn(null);
    }

    public void AnimFinishSummon()
    {
        if (CanUseSkills && skillState == SkillState.Summon)
            SetState(SkillState.Wait);
    }

    private void BeginDash(bool returning)
    {
        moveStart = Position;
        moveEnd = returning ? homePosition : tridentPosition;
        afterimageTime = 0f;
        FaceDirection(moveEnd.x > moveStart.x);
        SetState(returning ? SkillState.DashBack : SkillState.DashOut, returning ? "dashBack" : "dash");
    }

    private void UpdateDash(float dt)
    {
        float t = Mathf.Clamp01(stateTime / Mathf.Max(0.1f, dashDuration));
        Vector3 position = Vector3.Lerp(moveStart, moveEnd, Mathf.SmoothStep(0f, 1f, t));
        MoveTo(position, RowAt(position));
        afterimageTime -= dt;
        if (afterimageTime <= 0f)
        {
            afterimageTime = 0.07f;
            skillEffects.Add(UltimateFootballDrownBossEffect.Afterimage(this, board.transform, theZombieRow));
            Bolt(position + Vector3.up * 0.5f, position + Vector3.up * 2f, theZombieRow, 0.15f, 0.05f);
        }
        if (t < 1f) return;
        if (skillState == SkillState.DashOut)
        {
            FaceDirection(false);
            SetState(SkillState.Pickup, "pickup");
        }
        else
        {
            MoveTo(homePosition, homeRow);
            FaceDirection(false);
            SetState(SkillState.Raise, "raise");
        }
    }

    public void AnimPickupTrident()
    {
        if (!CanUseSkills || skillState != SkillState.Pickup || eventHandled) return;
        eventHandled = true;
        AlignArmPose();
        if (thrownWeapon != null && weapon != null)
        {
            pickupStart = thrownWeapon.position;
            pickupRotation = thrownWeapon.rotation;
            pickupTime = 0f;
        }
        else if (weapon != null)
        {
            weapon.gameObject.SetActive(true);
        }
        Bolt(tridentPosition, TipPosition(), tridentRow, 0.25f, 0.1f);
    }

    private void UpdatePickupAttachment(float dt)
    {
        if (pickupTime < 0f || thrownWeapon == null || weapon == null) return;

        pickupTime += dt;
        float t = Mathf.SmoothStep(0f, 1f, pickupTime / 0.12f);
        thrownWeapon.SetPositionAndRotation(Vector3.Lerp(pickupStart, weapon.position, t),
            Quaternion.Slerp(pickupRotation, weapon.rotation, t));
        if (t < 1f) return;

        Destroy(thrownWeapon.gameObject);
        thrownWeapon = null;
        pickupTime = -1f;
        weapon.gameObject.SetActive(true);
    }

    public void AnimFinishPickup()
    {
        if (!CanUseSkills || skillState != SkillState.Pickup) return;
        AnimPickupTrident();
        BeginDash(true);
    }

    public void AnimCallLightning()
    {
        if (!CanUseSkills || skillState != SkillState.Raise || eventHandled) return;
        eventHandled = true;
        AlignArmPose();
        Vector3 tip = TipPosition();
        Bolt(tip + Vector3.up * 8f, tip, homeRow, 0.35f, 0.22f);
        PlayStormThunder();
        GatherPlants();
        if (plantBuffer.Count == 0)
        {
            SetState(SkillState.Recover, "recover");
        }
        else if (Random.Range(0, 2) != 0)
        {
            BeginRush();
        }
        else
        {
            lightningTarget = plantBuffer[Random.Range(0, plantBuffer.Count)];
            damageTime = 0f;
            SetState(SkillState.Channel, "channel");
        }
    }

    private void UpdateChannel(float dt)
    {
        if (stateTime >= Mathf.Max(0.1f, lightningDuration) || lightningTarget == null || lightningTarget.thePlantHealth <= 0)
        {
            SetState(SkillState.Recover, "recover");
            return;
        }
        damageTime -= dt;
        if (damageTime > 0f) return;

        damageTime += Mathf.Max(0.05f, lightningInterval);
        float boltDuration = Mathf.Max(0.1f, lightningInterval);
        Vector3 hit = PlantPosition(lightningTarget) + Vector3.up * 0.5f;
        Bolt(hit + Vector3.up * 8f, hit, lightningTarget.thePlantRow, boltDuration, 0.16f);
        lightningTarget.TakeDamage(lightningDamage, (int)DamageType.CherryExplode);
        lightningTarget.FlashOnce();
    }

    private void BeginRush()
    {
        foreach (var effect in skillEffects)
            if (effect != null && effect.IsAfterimage) Destroy(effect.gameObject);
        foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sprite.enabled || sprite.forceRenderingOff) continue;
            sprite.forceRenderingOff = true;
            rushHiddenSprites.Add(sprite);
        }
        rushStep = 0;
        ShowBallLightning();
        SetState(SkillState.Rush, "rush");
        NextRushSegment();
    }

    private void NextRushSegment()
    {
        moveStart = Position;
        stateTime = 0f;
        var segmentCount = Mathf.Max(1, lightningRushCount);
        if (rushStep >= segmentCount)
        {
            moveEnd = homePosition;
            return;
        }

        int row = Random.Range(0, board.roadNum);
        int half = Mathf.Max(1, board.columnNum / 2);
        int column = rushStep == 1 ? Random.Range(0, half) : Random.Range(half, Mathf.Max(half + 1, board.columnNum));
        column = Mathf.Clamp(column, 0, board.columnNum - 1);
        moveEnd = GetGroundPosition(Lawnf.GetBoxXFromColumn(column), row);
    }

    private void UpdateRush()
    {
        float t = Mathf.Clamp01(stateTime / Mathf.Max(0.06f, lightningRushStepTime));
        Vector3 previous = Position;
        Vector3 position = Vector3.Lerp(moveStart, moveEnd, t);
        MoveTo(position, RowAt(position));

        GatherPlants();
        foreach (Plant plant in plantBuffer)
        {
            Vector3 foot = PlantPosition(plant);
            if (DistanceToSegment(foot, previous, position) > Mathf.Max(0.1f, lightningRushRadius)) continue;

            Vector3 hit = foot + Vector3.up * 0.5f;
            Bolt(hit + Vector3.up * 0.5f, hit, plant.thePlantRow, 0.12f, 0.1f);
            plant.Die();
        }
        if (t < 1f) return;

        if (++rushStep <= Mathf.Max(1, lightningRushCount))
        {
            NextRushSegment();
            return;
        }
        MoveTo(homePosition, homeRow);
        RestoreRushSprites();
        if (ballTrail != null) ballTrail.emitting = false;
        ballFadeTime = 0.2f;
        SetState(SkillState.Recover, "recover");
    }

    public void AnimFinishRecover()
    {
        if (CanUseSkills && skillState == SkillState.Recover) BeginThrow();
    }

    private void RestoreRushSprites()
    {
        foreach (SpriteRenderer sprite in rushHiddenSprites)
            if (sprite != null) sprite.forceRenderingOff = false;
        rushHiddenSprites.Clear();
    }

    protected static float DistanceToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSquared = segment.sqrMagnitude;
        if (lengthSquared <= 0.0001f) return Vector2.Distance(point, start);
        float projection = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);
        return Vector2.Distance(point, start + segment * projection);
    }

    private Vector3 TipPosition()
    {
        if (thrownWeapon != null) return thrownWeapon.position + thrownWeapon.rotation * tipOffset;
        if (weaponTip != null) return weaponTip.position;
        if (weaponGrip != null) return weaponGrip.position;
        if (weapon != null) return weapon.position;
        return transform.position + new Vector3(-0.9f, 0.7f, 0f);
    }

    private void Bolt(Vector3 start, Vector3 end, int row, float duration, float width)
    {
        skillEffects.Add(UltimateFootballDrownBossEffect.Lightning(board.transform, start, end,
            board.VisualRow(row), duration, width));
    }

    private void ShowBallLightning()
    {
        if (ballLightning != null) return;

        ballLightning = new GameObject("BossBallLightning");
        ballLightning.transform.SetParent(board.transform, false);
        ballLightning.transform.position = (Vector3)Position + Vector3.up * 0.5f;
        ballSprite = CreateGlowSprite(64, out ballTexture);
        ballGlow = MakeBallSprite("Glow", 1.25f, 149, new Color(0.32f, 0.75f, 1f, 0.8f));
        ballCore = MakeBallSprite("Core", 0.55f, 150, Color.white);
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            ballMaterial = new Material(shader);
            ballTrail = ballLightning.AddComponent<TrailRenderer>();
            ballTrail.sharedMaterial = ballMaterial;
            ballTrail.time = 0.2f;
            ballTrail.startWidth = 0.35f;
            ballTrail.endWidth = 0f;
            ballTrail.startColor = new Color(0.5f, 0.85f, 1f, 0.7f);
            ballTrail.endColor = new Color(0.3f, 0.6f, 1f, 0f);
        }
        ballAge = 0f;
        ballFadeTime = 0f;
    }

    private SpriteRenderer MakeBallSprite(string spriteName, float size, int order, Color color)
    {
        var go = new GameObject(spriteName);
        go.transform.SetParent(ballLightning.transform, false);
        go.transform.localScale = Vector3.one * size;
        var sprite = go.AddComponent<SpriteRenderer>();
        sprite.sprite = ballSprite;
        sprite.color = color;
        sprite.sortingOrder = order;
        return sprite;
    }

    private void UpdateBallLightning(float dt)
    {
        if (ballLightning == null) return;
        if (skillState != SkillState.Rush)
        {
            ballFadeTime -= dt;
            if (ballFadeTime <= 0f)
            {
                ClearBallLightning();
                return;
            }
        }
        ballAge += dt;
        ballLightning.transform.position = (Vector3)Position + Vector3.up * 0.5f;
        float scale = 1f + 0.12f * Mathf.Sin(ballAge * 30f);
        ballLightning.transform.localScale = Vector3.one * scale;
        string layer = $"particle{board.VisualRow(theZombieRow)}";
        ballGlow.sortingLayerName = ballCore.sortingLayerName = layer;
        ballGlow.color = new Color(0.32f, 0.75f, 1f, skillState == SkillState.Rush ? 0.8f : ballFadeTime * 4f);
        if (ballTrail != null) ballTrail.sortingLayerName = layer;
    }

    private void ClearBallLightning()
    {
        if (ballLightning != null) Destroy(ballLightning);
        if (ballSprite != null) Destroy(ballSprite);
        if (ballTexture != null) Destroy(ballTexture);
        if (ballMaterial != null) Destroy(ballMaterial);
        ballLightning = null;
        ballGlow = null;
        ballCore = null;
        ballTrail = null;
        ballSprite = null;
        ballTexture = null;
        ballMaterial = null;
    }

    private void AcquireStormWeather()
    {
        if (board == null || !skillReady) return;
        if (storm == null || storm.board != board)
        {
            if (storm != null) DisposeStormWeather(storm);
            storm = CreateStormWeather();
            storm.bosses.Add(this);
            board.StartCoroutine(StormWeatherUpdate(storm));
            return;
        }
        storm.bosses.Add(this);
    }

    private void ReleaseStormWeather()
    {
        storm?.bosses.Remove(this);
    }

    private StormWeather CreateStormWeather()
    {
        var data = new StormWeather
        {
            board = board,
            root = new GameObject("DrownBossStormWeather"),
            fadeIn = Mathf.Max(0.1f, stormFadeInTime),
            fadeOut = Mathf.Max(0.1f, stormFadeOutTime),
            rainVolume = stormRainVolume,
            thunderVolume = stormThunderVolume,
            nextThunder = 4f
        };
        data.root.transform.SetParent(board.transform, false);
        data.solid = CreateGlowSprite(4, out data.texture, solid: true);
        data.shade = CreateWeatherSprite(data, "Overcast", data.solid, 500);
        data.flash = CreateWeatherSprite(data, "ThunderFlash", data.solid, 501);

        var cloudSprite = Resources.Load<Sprite>("shaders/sun/smoke_cloudy");
        if (cloudSprite != null)
        {
            for (int i = 0; i < 4; i++)
                data.clouds.Add(CreateWeatherSprite(data, $"DarkCloud{i}", cloudSprite, 499));
        }
        data.rain = CreateStormParticles(data, "Rain", false, out data.rainMaterial);
        data.ripples = CreateStormParticles(data, "RainRipples", true, out data.rippleMaterial);
        data.rainClip = CreateRainSound();
        data.rainAudio = data.root.AddComponent<AudioSource>();
        data.rainAudio.clip = data.rainClip;
        data.rainAudio.playOnAwake = false;
        data.rainAudio.loop = true;
        data.rainAudio.volume = 0f;
        data.rainAudio.Play();
        data.thunder = data.root.AddComponent<AudioSource>();
        data.thunder.playOnAwake = false;
        data.thunder.clip = GameAPP.audioPrefab[(int)SoundType.ThunderLightning];

        foreach (RainControl rain in board.GetComponentsInChildren<RainControl>())
        {
            if (rain.enabled)
            {
                data.suspendedRain.Add(rain);
                rain.enabled = false;
            }
            if (rain.particle != null && rain.particle.isPlaying)
            {
                data.suspendedParticles.Add(rain.particle);
                rain.particle.Pause();
            }
            if (rain.audioSource != null && rain.audioSource.isPlaying)
            {
                data.suspendedAudio.Add(rain.audioSource);
                rain.audioSource.Pause();
            }
        }
        return data;
    }

    private static Sprite CreateGlowSprite(int size, out Texture2D texture, bool solid = false)
    {
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = new Vector2((x - half) / half, (y - half) / half).magnitude;
            float alpha = solid ? 1f : Mathf.Pow(Mathf.Clamp01(1f - distance), 2f);
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static SpriteRenderer CreateWeatherSprite(StormWeather data, string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(data.root.transform, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.color = Color.clear;
        return renderer;
    }

    private static ParticleSystem CreateStormParticles(StormWeather data, string name, bool ripple, out Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(data.root.transform, false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop();
        var main = particles.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = ripple ? 0.38f : 1.25f;
        main.startSize = ripple ? 0.14f : 0.055f;
        main.startSpeed = 0f;
        main.startColor = new Color(0.65f, 0.8f, 1f, ripple ? 0.2f : 0.45f);
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = ripple ? new Vector3(16f, 7f, 0.2f) : new Vector3(24f, 0.2f, 0.2f);
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = !ripple;
        velocity.x = -2.5f;
        velocity.y = -14f;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = ripple ? 498 : 502;
        renderer.renderMode = ripple ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 7f;
        var shader = Shader.Find("Sprites/Default");
        material = shader != null ? new Material(shader) : null;
        var sprite = Resources.Load<Sprite>(ripple ? "image/rain/Rain_circle" : "image/rain/Rain");
        if (material != null)
        {
            if (sprite != null) material.mainTexture = sprite.texture;
            renderer.sharedMaterial = material;
        }
        particles.Play();
        return particles;
    }

    private static AudioClip CreateRainSound()
    {
        const int rate = 22050;
        var samples = new float[rate * 2];
        var noise = new System.Random(339);
        float smooth = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float sample = (float)(noise.NextDouble() * 2.0 - 1.0);
            smooth = 0.96f * smooth + 0.04f * sample;
            samples[i] = 0.35f * sample + 0.65f * smooth;
        }
        var clip = AudioClip.Create("DrownBoss Rain", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static IEnumerator StormWeatherUpdate(StormWeather data)
    {
        try
        {
            while (storm == data && data.root != null)
            {
                data.bosses.RemoveWhere(boss => boss == null || boss.theStatus == (int)ZombieStatus.Dying);
                float dt = Time.unscaledDeltaTime;
                bool active = data.board != null && !data.board.over && data.bosses.Count > 0;
                bool paused = Time.timeScale <= 0f && active;
                if (!paused)
                {
                    data.intensity = Mathf.MoveTowards(data.intensity, active ? 1f : 0f, dt / (active ? data.fadeIn : data.fadeOut));
                    data.clock += dt;
                    data.flashTime = Mathf.Max(0f, data.flashTime - dt);
                    if (active && data.clock >= data.nextThunder)
                    {
                        PlayStormThunder();
                        data.nextThunder = data.clock + Random.Range(4f, 8f);
                    }
                    UpdateStormVisuals(data);
                }

                if (paused && data.rain.isPlaying)
                {
                    data.rain.Pause();
                    data.ripples.Pause();
                    data.rainAudio.Pause();
                    data.thunder.Pause();
                }
                else if (!paused && data.rain.isPaused)
                {
                    data.rain.Play();
                    data.ripples.Play();
                    data.rainAudio.UnPause();
                    data.thunder.UnPause();
                }

                if (!active && data.intensity <= 0f) break;
                yield return null;
            }
        }
        finally
        {
            if (storm == data) DisposeStormWeather(data);
        }
    }

    private static void UpdateStormVisuals(StormWeather data)
    {
        Vector3 center = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        center.z = 0f;
        Vector3 size = new Vector3(34f, 20f, 1f);
        data.shade.transform.position = data.flash.transform.position = center;
        data.shade.transform.localScale = data.flash.transform.localScale = size;
        data.shade.color = new Color(0.07f, 0.14f, 0.25f, data.intensity * 0.42f);
        data.flash.color = new Color(0.75f, 0.92f, 1f, Mathf.Clamp01(data.flashTime / 0.2f) * 0.15f * data.intensity);

        for (int i = 0; i < data.clouds.Count; i++)
        {
            var cloud = data.clouds[i];
            float x = Mathf.Repeat(data.clock * 0.25f + 7f * i, 28f) - 14f;
            cloud.transform.position = center + new Vector3(x, 3.3f + i * 0.25f, 0f);
            cloud.transform.localScale = Vector3.one * 1.7f;
            cloud.color = new Color(0.14f, 0.19f, 0.31f, data.intensity * 0.29f);
        }
        data.rain.transform.position = center + Vector3.up * 7f;
        data.ripples.transform.position = center;
        var rain = data.rain.emission;
        var ripples = data.ripples.emission;
        rain.rateOverTime = data.intensity * 260f;
        ripples.rateOverTime = data.intensity * 34f;
        data.rainAudio.volume = data.intensity * data.rainVolume * GameAPP.gameSoundVolume;
    }

    private static void PlayStormThunder()
    {
        if (storm == null || storm.root == null || storm.flashTime > 0f) return;
        storm.flashTime = 0.2f;
        if (storm.thunder.clip == null) return;
        storm.thunder.volume = storm.thunderVolume * GameAPP.gameSoundVolume;
        storm.thunder.pitch = Random.Range(0.85f, 1.05f);
        storm.thunder.Play();
    }

    private static void DisposeStormWeather(StormWeather data)
    {
        if (storm == data) storm = null;
        foreach (RainControl rain in data.suspendedRain)
            if (rain != null) rain.enabled = true;
        foreach (ParticleSystem particle in data.suspendedParticles)
            if (particle != null) particle.Play();
        foreach (AudioSource audio in data.suspendedAudio)
            if (audio != null) audio.UnPause();

        if (data.root != null) Destroy(data.root);
        if (data.rainClip != null) Destroy(data.rainClip);
        if (data.rainMaterial != null) Destroy(data.rainMaterial);
        if (data.rippleMaterial != null) Destroy(data.rippleMaterial);
        if (data.solid != null) Destroy(data.solid);
        if (data.texture != null) Destroy(data.texture);
    }

    private void OnEnable()
    {
        if (skillReady && theStatus != (int)ZombieStatus.Dying) AcquireStormWeather();
        if (ballLightning != null && skillState == SkillState.Rush) ballLightning.SetActive(true);
    }

    private void OnDisable()
    {
        ReleaseStormWeather();
        if (ballLightning != null) ballLightning.SetActive(false);
    }

    private void OnDestroy()
    {
        ReleaseStormWeather();
        ClearSkill();
    }

    private void ClearSkill()
    {
        RestoreRushSprites();
        ClearBallLightning();
        if (thrownWeapon != null) Destroy(thrownWeapon.gameObject);
        thrownWeapon = null;
        foreach (var effect in skillEffects)
            if (effect != null) Destroy(effect.gameObject);
        skillEffects.Clear();
        plantBuffer.Clear();
        lightningTarget = null;
        skillReady = false;
    }

    protected override void DieEvent()
    {
        ReleaseStormWeather();
        if (anim != null)
        {
            anim.speed = 1f;
            anim.SetBool("Dead", true);
        }
        ClearSkill();
        base.DieEvent();
        if (board != null && !board.over && board.roadType != null)
            GameAPP.ChangeLawnMusic((int)board.SceneType, Array.IndexOf(board.roadType, (int)BoxType.Water) >= 0);
    }

    protected override void BodyTakeDamage(int theDamage)
    {
        theHealth -= theDamage;
        foreach (Transform part in changeSprites)
            if (part != null) Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
    }

    public override void KnockBack(float distance = 1f, int reason = 0) { }
    public override void SetMindControl(bool mustControl = false) { }
    public override void SetFreeze(float time) { }
    public override void Buttered(float time = 4f, bool sprite = true) { }
    public override void EatGarlic(Plant plant, float time = 1f, bool withSound = true) { }
    public override void Charred(int damage, MixData.PlantType reportType = (MixData.PlantType)(-1),
        bool fix = false, DamageType damageType = DamageType.Carred) => TakeCharredDamage(damage, reportType, fix, damageType);

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, MixData.PlantType fromType = (MixData.PlantType)(-1))
    {
        long damage = base.GetDamage(theDamage, theDamageType, fix, fromType);
        return theDamageType == DamageType.MaxDamage ? Math.Min(damage, 5000L) : damage;
    }

    public void AnimRv()
    {
        if (board == null || theStatus == (int)ZombieStatus.Dying) return;
        int row = Random.Range(0, board.roadNum);
        foreach (Plant plant in Lawnf.GetAllPlants(board))
            if (plant.thePlantRow == row && plant.thePlantColumn >= 6) plant.TakeDamage(500);
        GameAPP.PlaySound(74);
    }

    public void AnimShoot()
    {
        if (board == null || theStatus == (int)ZombieStatus.Dying || CreateBullet.Instance == null) return;

        Vector3 origin = shoot != null ? shoot.position : transform.position;
        GameObject shot = CreateBullet.Instance.SetBullet(origin.x, origin.y, theZombieRow, 0, (int)BulletMoveWay.Left);
        if (shot != null && shot.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.isZombieBullet = true;
            bullet.theBulletRow = theZombieRow;
            bullet.Damage = Mathf.Max(1, theAttackDamage);
            bullet.StraightSpeed = Mathf.Max(4f, bullet.StraightSpeed);
        }
    }
}
