using GameLevel.RogueShooting;
using UnityEngine;
using PlantType = MixData.PlantType;

public class Hammer : InGameTool, IDamageMaker, ICanvasRaycastFilter
{
    public static Hammer Instance;
    public int theHammerEffect = -1;
    private Animator anim;
    private Team team = Team.Player;
    private bool impactPending;
    private Vector3 impactPosition;

    public Team Team { get => team; set => team = value; }
    internal bool IsHammerZombieMode => board != null && board.boardTag.isHammerZombie;

    private void Awake()
    {
        Instance = this;
        anim = GetComponent<Animator>();
        EnsureOriginCaptured();
    }

    private void OnDisable()
    {
        if (!impactPending) return;
        impactPending = false;
        if (anim != null && anim.isActiveAndEnabled) anim.ResetTrigger("crush");
        PutDown();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    protected override void Start()
    {
        if (avaliable && CD >= fullCD) CD = 0f;
        base.Start();
        if (board != null && board.boardTag.isTowerDefence)
        {
            // PC fills the base timer before tripling the Tower Defence total.
            CD += fullCD * 2f;
            fullCD *= 3f;
            avaliable = CD <= 0f;
            UpdateCDMask();
        }
    }

    public bool CanAttack(IDamageable target) => target != null && target.Team != Team;

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        => !isPickUp && !impactPending && (mouse == null || mouse.theItemOnMouse != gameObject);

    public override bool OnClick(Mouse pointer)
    {
        if (!avaliable || isPickUp || impactPending || pointer == null || pointer.theItemOnMouse != null)
            return false;
        pointer.theItemOnMouse = gameObject;
        PickUp();
        GameAPP.PlaySound(SoundType.Tap);
        return true;
    }

    protected override void OnUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;

        base.OnUpdate();
        if (Input.GetKeyDown(KeyCodeManager.Hammer)) OnClick(mouse);
        if (GameAPP.theBoardType != (int)LevelType.Challenge ||
            GameAPP.theBoardLevel != (int)ChallengeLevel.HammerZombie2) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchType((int)PlantType.CherryBomb);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchType((int)PlantType.IceShroom);
        else if (Input.GetKeyDown(KeyCode.E)) SwitchType((int)PlantType.Jalapeno);
    }

    protected override void UpdateCDTimer()
    {
        if (GameAPP.developerMode || (board != null && (board.freeCD || board.boardTag.isIZ)))
        {
            CD = 0f;
        }
        else if (CD > 0f)
        {
            float speed = coolSpeed;
            if (Lawnf.TravelAdvanced(AdvBuff.运斤如风)) speed += 9f;
            if (Lawnf.TravelAdvanced(AdvBuff.Shooting_战锤1))
            {
                speed += 19f;
                if (Lawnf.TravelAdvanced(AdvBuff.Shooting_战锤3)) speed += 19f;
            }
            CD = Mathf.Max(0f, CD - Time.deltaTime * speed);
        }
        avaliable = CD <= 0f;
        UpdateCDMask();
    }

    public override void SetEventCooldown(float seconds, float remaining)
    {
        fullCD = seconds;
        base.SetEventCooldown(seconds, remaining);
    }

    public override void Use(Mouse pointer)
    {
        if (pointer == null || anim == null || !avaliable || impactPending) return;

        Vector2 aim = pointer.WorldPointerPosition;
        transform.position = new Vector3(aim.x, aim.y, transform.position.z);
        CrushZombie();
        if (IsHammerZombieMode && aim.x >= -8f)
        {
            StrikeHammerZombieMode(aim);
            return;
        }

        if (IsHammerZombieMode) PutDown();
        pointer.ClearItemOnMouse();
    }

    public void CrushZombie()
    {
        if (anim == null || impactPending) return;
        if (!IsHammerZombieMode)
        {
            impactPosition = transform.position;
            impactPending = true;
        }
        anim.SetTrigger("crush");
        GameAPP.PlaySound(SoundType.Swing);
        isPickUp = false;
    }

    private void AnimCrush()
    {
        if (!impactPending) return;
        impactPending = false;
        PutDown();
        if (!avaliable) return;

        bool shootingHammer = Lawnf.TravelAdvanced(AdvBuff.Shooting_战锤1);
        int damage = shootingHammer ? Lawnf.Multiply(1500, ShootingManager.Damage) : 1000000;
        DamageType damageType = shootingHammer ? DamageType.NormalAll : DamageType.MaxDamage;
        float radius = Lawnf.TravelAdvanced(AdvBuff.Shooting_战锤2) ? 2f : 0.5f;
        bool struck = false;
        foreach (var hit in Physics2D.OverlapCircleAll(impactPosition, radius, LayerMask.GetMask("Zombie")))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.theStatus == (int)ZombieStatus.Dying) continue;
            zombie.TakeSourcedDamage(damageType, damage, PlantType.Synergy_锤子);
            struck = true;
        }
        if (!struck) return;

        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_战锤Max))
        {
            var prefab = Resources.Load<GameObject>("items/bighammer/BigHammer");
            if (prefab != null && board != null)
                Instantiate(prefab, impactPosition + Vector3.left * 3f, Quaternion.Euler(0f, 0f, 90f), board.transform);
        }

        CD = Mathf.Max(0f, fullCD);
        avaliable = CD <= 0f;
        UpdateCDMask();
        GameAPP.PlaySound(SoundType.Bonk);
    }

    private void StrikeHammerZombieMode(Vector2 position)
    {
        foreach (var hit in Physics2D.OverlapCircleAll(position, 0.5f, LayerMask.GetMask("Zombie")))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.isMindControlled) continue;

            int maxHealth = zombie.theSecondArmor != null ? zombie.theSecondArmorMaxHealth
                : zombie.theFirstArmor != null ? zombie.theFirstArmorMaxHealth : zombie.theMaxHealth;
            zombie.TakeDamage((int)DamageType.Hammer, 200 + maxHealth / 3);
            EffectZombie(zombie);
            CreateParticle.SetParticle(ParticleType.BombCloud_Darkgreen, position, 0, setLayer: false);
            GameAPP.PlaySound(SoundType.Bonk);
            break;
        }
    }

    public void EffectZombie(Zombie zombie)
    {
        if (zombie == null) return;
        switch ((PlantType)theHammerEffect)
        {
            case PlantType.CherryBomb:
                if (Board.Instance != null && zombie.TryGetComponent<Collider2D>(out var zombieCollider))
                    Board.Instance.boardAction.CreateCherryExplode(zombieCollider.bounds.center, zombie.theZombieRow,
                        CherryBombType.Bullet, 300);
                break;
            case PlantType.IceShroom:
                zombie.SetCold(15f);
                zombie.AddfreezeLevel(50);
                break;
            case PlantType.Jalapeno:
                zombie.SetJalaed();
                break;
        }
    }

    public bool SwitchType(int plantType)
    {
        if (theHammerEffect == plantType) return false;
        theHammerEffect = plantType;
        string text = (PlantType)plantType switch
        {
            PlantType.CherryBomb => "锤击附带爆炸",
            PlantType.IceShroom => "锤击附带减速",
            PlantType.Jalapeno => "锤击附带红温",
            _ => string.Empty
        };
        if (InGameText.Instance != null)
            InGameText.Instance.ShowText(text, 5f, -400f);
        return true;
    }
}
