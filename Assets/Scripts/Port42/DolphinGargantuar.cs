using System.Collections.Generic;
using UnityEngine;

public class DolphinGargantuar : Gargantuar
{
    public enum CyclePhase
    {
        Advancing = 0,
        Throwing = 1,
        Retreating = 2,
        Reloading = 3
    }

    [SerializeField]
    private GameObject carriedDolphin;

    [SerializeField]
    private Transform carriedDolphinCenter;

    [SerializeField]
    private SpriteRenderer[] damagedParts;

    [Min(0.1f)]
    [SerializeField]
    private float reloadDelay = 1f;

    [Min(0.1f)]
    [SerializeField]
    private float dolphinFlightTime = 0.85f;

    [SerializeField]
    [Min(0.1f)]
    private float dolphinArcHeight = 1.8f;

    [SerializeField]
    private CyclePhase phase;

    [SerializeField]
    private bool dolphinThrown;

    [SerializeField]
    private float reloadRemaining;

    private const float ThrowReleaseNormalized = 0.7941177f;

    private float retreatBoundary;
    private bool wasInThrowState;

    public CyclePhase Phase => phase;
    public bool HasDolphin => !dolphinThrown;
    protected override bool UsesLegacyImpThrow => false;

    public override void SetWeapon()
    {
    }

    protected override void Start()
    {
        base.Start();
        theStatus = (int)ZombieStatus.Gargantuar_withImp;
        RefreshDamageSprites();
        SetCarriedDolphin(!dolphinThrown);
    }

    protected override void BodyTakeDamage(int damage)
    {
        theHealth -= damage;
        RefreshDamageSprites();
        if (Alive && !isMindControlled && !dolphinThrown && phase == CyclePhase.Advancing && theHealth <= theMaxHealth / 2f)
        {
            phase = CyclePhase.Throwing;
            ChangeStatus((int)ZombieStatus.Default);
            wasInThrowState = false;
            isAttacking = false;
            anim?.SetBool("isAttacking", false);
            anim?.SetTrigger("throw");
        }
    }

    public void RefreshDamageSprites()
    {
        if (damagedParts == null)
        {
            return;
        }
        for (int i = 0; i < damagedParts.Length; i++)
        {
            SpriteRenderer part = damagedParts[i];
            if (part != null)
            {
                Lawnf.ChangeSprite(theHealth, theMaxHealth, part.gameObject);
            }
        }
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!Alive || beforeDying)
        {
            return;
        }

        if (phase == CyclePhase.Throwing)
        {
            if (anim == null)
            {
                return;
            }
            AnimatorStateInfo state = anim.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("throw"))
            {
                wasInThrowState = true;
                if (!dolphinThrown && state.normalizedTime >= ThrowReleaseNormalized)
                {
                    AnimThrow();
                }
                if (dolphinThrown && state.normalizedTime >= 0.98f)
                {
                    BeginRetreat();
                }
            }
            else if (wasInThrowState && dolphinThrown)
            {
                BeginRetreat();
            }
        }
        else if (phase == CyclePhase.Retreating)
        {
            if (transform.position.x >= retreatBoundary && IsCompletelyOffscreen())
            {
                phase = CyclePhase.Reloading;
                reloadRemaining = reloadDelay;
                if (col != null)
                {
                    col.enabled = false;
                }
                if (rb != null)
                {
                    rb.velocity = Vector2.zero;
                }
                ClearLaunchRootMotion();
                if (anim != null)
                {
                    anim.speed = 0f;
                }
            }
        }
        else if (phase == CyclePhase.Reloading)
        {
            reloadRemaining -= dt;
            if (reloadRemaining <= 0f)
            {
                ReturnWithDolphin();
            }
        }
    }

    public new Zombie AnimThrow()
    {
        if (!Alive || isMindControlled || dolphinThrown || phase != CyclePhase.Throwing)
        {
            return null;
        }

        int colCount = board != null ? Mathf.Max(1, board.columnNum) : 9;
        int targetCol = Mathf.Clamp(Column - 3, 0, colCount - 1);
        float targetX = Lawnf.GetBoxXFromColumn(targetCol);
        float targetY = Mouse.Instance != null ? Mouse.Instance.GetLandY(targetX, theZombieRow) : transform.position.y;

        Transform shootPoint = shoot != null ? shoot.transform : transform.Find("Shoot");
        Vector3 startPos;
        if (carriedDolphinCenter != null)
        {
            startPos = carriedDolphinCenter.position;
        }
        else if (shootPoint != null)
        {
            startPos = shootPoint.position;
        }
        else
        {
            startPos = transform.position + Vector3.up * 2f;
        }

        float startAngle = carriedDolphin != null ? carriedDolphin.transform.eulerAngles.z : 0f;
        if (CreateZombie.Instance == null)
        {
            return null;
        }

        GameObject spawnedObj = CreateZombie.Instance.SetZombie(0, theZombieRow, (int)ZombieType.GargantuarDolphin,
            targetX, false, ignoreTerrain: true);
        GargantuarDolphin dolphin = spawnedObj != null ? spawnedObj.GetComponent<GargantuarDolphin>() : null;
        if (dolphin == null)
        {
            return null;
        }

        dolphin.BeginThrow(
            startPos,
            new Vector3(targetX, targetY, 0f),
            Mathf.Max(0.1f, dolphinFlightTime),
            Mathf.Max(0f, dolphinArcHeight),
            startAngle);

        dolphinThrown = true;
        SetCarriedDolphin(false);
        GameAPP.PlaySound(79, 0.5f, 1f);
        return dolphin;
    }

    private float GetBoardMaxX()
    {
        if (board == null)
        {
            return 10f;
        }
        int lastColumn = Mathf.Max(0, board.columnNum - 1);
        float lastColumnX = board.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn);
        return lastColumnX + 2.35f;
    }

    private void BeginRetreat()
    {
        if (phase != CyclePhase.Throwing || !Alive || isMindControlled)
        {
            return;
        }

        phase = CyclePhase.Retreating;
        towards = 1;
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        theAttackTarget = null;
        isAttacking = false;
        if (anim != null)
        {
            anim.SetBool("isAttacking", false);
            anim.ResetTrigger("throw");
            anim.Play("walk", 0, 0f);
        }

        float rightBound = GetBoardMaxX();
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.orthographic)
        {
            float distZ = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
            float camRight = mainCam.ViewportToWorldPoint(new Vector3(1f, 0.5f, distZ)).x;
            if (camRight > rightBound)
            {
                rightBound = camRight;
            }
        }

        float maxRightOffset = 0f;
        if (changeSprites != null)
        {
            foreach (Renderer r in changeSprites)
            {
                if (r != null && r.enabled && r.gameObject.activeInHierarchy)
                {
                    float offset = r.bounds.max.x - transform.position.x;
                    if (offset > maxRightOffset)
                    {
                        maxRightOffset = offset;
                    }
                }
            }
        }

        retreatBoundary = Mathf.Max(transform.position.x + 0.5f, rightBound + maxRightOffset + 0.35f);
    }

    private void ReturnWithDolphin()
    {
        if (!Alive || isMindControlled || phase != CyclePhase.Reloading)
        {
            return;
        }

        theHealth = theMaxHealth;
        phase = CyclePhase.Advancing;
        reloadRemaining = 0f;
        towards = 0;
        dolphinThrown = false;
        transform.rotation = Quaternion.identity;
        SetCarriedDolphin(true);
        RefreshDamageSprites();
        ChangeStatus((int)ZombieStatus.Gargantuar_withImp);

        float boardMaxX = GetBoardMaxX();
        float targetX = boardMaxX + 0.75f;
        float landY = Mouse.Instance != null ? Mouse.Instance.GetLandY(targetX, theZombieRow) : transform.position.y;
        AdjustPosition(new Vector3(targetX, landY, transform.position.z));
        if (rb != null)
        {
            rb.position = new Vector2(transform.position.x, transform.position.y);
            rb.velocity = Vector2.zero;
        }
        if (col != null)
        {
            col.enabled = true;
        }
        ClearLaunchRootMotion();
        if (anim != null)
        {
            anim.speed = 1f;
            anim.ResetTrigger("throw");
            anim.SetBool("isAttacking", false);
            anim.Play("walk", 0, 0f);
            anim.Update(0f);
        }
    }

    private void SetCarriedDolphin(bool visible)
    {
        if (carriedDolphin == null)
        {
            return;
        }
        if (visible)
        {
            Transform child = carriedDolphin.transform.GetChild(0);
            if (child != null)
            {
                child.gameObject.SetActive(true);
            }
        }
        carriedDolphin.SetActive(visible);
    }

    private bool IsCompletelyOffscreen()
    {
        float rightEdge = GetBoardMaxX();
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.orthographic)
        {
            float distZ = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
            float camRight = mainCam.ViewportToWorldPoint(new Vector3(1f, 0.5f, distZ)).x;
            if (camRight > rightEdge)
            {
                rightEdge = camRight;
            }
        }

        if (changeSprites != null)
        {
            foreach (SpriteRenderer r in changeSprites)
            {
                if (r != null && r.sprite != null && r.enabled && r.gameObject.activeInHierarchy)
                {
                    if (r.bounds.min.x <= rightEdge)
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    protected override void MoveXUpdate()
    {
        if (phase == CyclePhase.Reloading)
        {
            return;
        }
        if (phase == CyclePhase.Retreating)
        {
            if (anim != null)
            {
                _accumulatedRootMotionDelta += new Vector3(Mathf.Abs(anim.deltaPosition.x), 0f, 0f);
            }
            return;
        }
        base.MoveXUpdate();
    }

    protected override void OverRangeDie()
    {
        if (phase == CyclePhase.Retreating || phase == CyclePhase.Reloading)
        {
            return;
        }
        base.OverRangeDie();
    }

    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (phase != CyclePhase.Advancing)
        {
            isAttacking = false;
            anim?.SetBool("isAttacking", false);
        }
    }

    public override void AnimCrash()
    {
        if (phase == CyclePhase.Advancing)
        {
            base.AnimCrash();
        }
    }

    public override void SetMindControl(bool mustControl = false)
    {
        if (!isMindControlled && Alive && !HasBuff(EffectType.ZombieCurse))
        {
            phase = CyclePhase.Advancing;
            if (col != null)
            {
                col.enabled = true;
            }
            if (anim != null)
            {
                anim.speed = 1f;
                anim.ResetTrigger("throw");
            }
            base.SetMindControl(mustControl);
        }
    }

    public override void Die(int reason = 0)
    {
        if (anim != null)
        {
            anim.speed = 1f;
        }
        base.Die(reason);
    }
}
