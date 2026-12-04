using System.Collections.Generic;
using UnityEngine;

public class GargantuarDolphin : Zombie
{
    [SerializeField]
    private GameObject flyingVisual;

    [SerializeField]
    private GameObject landedVisual;

    [SerializeField]
    private SpriteRenderer groundShadow;

    [SerializeField]
    private Vector2 noseLocalOffset = new Vector2(-1.815f, 0.155f);

    [SerializeField]
    private bool airborne;

    [SerializeField]
    private float flightProgress;

    [SerializeField]
    private float flightDuration;

    [SerializeField]
    private float arcHeight;

    [SerializeField]
    private Vector3 launchPosition;

    [SerializeField]
    private Vector3 landingPosition;

    [SerializeField]
    private float launchAngle;

    private float wetTimer;
    private bool visualsInitialized;
    private Vector3 shadowScale;
    private Color shadowColor;

    public bool Airborne => airborne;

    protected override void Start()
    {
        base.Start();
        theAttackDamage = 0;
        ChangeStatus((int)ZombieStatus.Default);
        InitializeVisuals();
    }

    private void InitializeVisuals()
    {
        if (visualsInitialized)
        {
            return;
        }
        if (groundShadow == null && shadow != null)
        {
            groundShadow = shadow.GetComponent<SpriteRenderer>();
        }
        if (groundShadow != null)
        {
            shadowScale = groundShadow.transform.localScale;
            shadowColor = groundShadow.color;
        }
        visualsInitialized = true;
    }

    public void BeginThrow(Vector3 start, Vector3 target, float duration, float height, float startAngle = 0f)
    {
        InitializeVisuals();
        launchPosition = start;
        landingPosition = new Vector3(target.x, GroundHeight(target.x), target.z);
        launchAngle = startAngle;
        flightDuration = Mathf.Max(0.1f, duration);
        arcHeight = Mathf.Max(0f, height);
        flightProgress = 0f;
        airborne = true;

        if (col != null)
        {
            col.enabled = false;
        }
        if (flyingVisual != null)
        {
            flyingVisual.SetActive(true);
        }
        if (landedVisual != null)
        {
            landedVisual.SetActive(false);
        }
        ApplyFlightPose(0f);
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (!Alive || beforeDying)
        {
            return;
        }

        if (airborne)
        {
            flightProgress = Mathf.Min(1f, flightProgress + dt / Mathf.Max(0.1f, flightDuration));
            ApplyFlightPose(flightProgress);
            if (flightProgress >= 1f)
            {
                Land();
            }
        }
        else
        {
            wetTimer -= dt;
            if (wetTimer <= 0f)
            {
                wetTimer = 0.4f;
                ApplyWetAura();
            }
        }
    }

    private float GroundHeight(float x)
    {
        if (board == null || Mouse.Instance == null)
        {
            return landingPosition.y;
        }
        float y = Mouse.Instance.GetLandY(x, theZombieRow);
        if (board.boardTag.isRoof)
        {
            y += 0.3f;
        }
        return y;
    }

    private void ApplyFlightPose(float progress)
    {
        float t = Mathf.Clamp01(progress);
        float smoothT = (-2f * t + 3f) * t * t;

        float delta = 90f - launchAngle;
        delta -= Mathf.Floor(delta / 360f) * 360f;
        delta = Mathf.Clamp(delta, 0f, 360f);
        if (delta > 180f)
        {
            delta -= 360f;
        }

        float angleDeg = launchAngle + smoothT * (delta + 360f);
        if (flyingVisual != null)
        {
            flyingVisual.transform.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
        }

        Vector3 scaledNose = Vector3.zero;
        if (flyingVisual != null)
        {
            Vector3 ls = flyingVisual.transform.lossyScale;
            scaledNose = new Vector3(noseLocalOffset.x * ls.x, noseLocalOffset.y * ls.y, 0f);
        }
        Vector3 rotatedNose = Quaternion.Euler(0f, 0f, 90f) * scaledNose;

        Vector3 targetStart = landingPosition - rotatedNose;
        float x = Mathf.Lerp(launchPosition.x, targetStart.x, t);
        float yBase = Mathf.Lerp(launchPosition.y, targetStart.y, t);
        float z = Mathf.Lerp(launchPosition.z, targetStart.z, t);
        float arc = 4f * arcHeight * t * (1f - t);
        float totalY = yBase + arc;

        float gY = GroundHeight(x);
        AdjustPosition(new Vector3(x, gY, landingPosition.z));
        if (rb != null)
        {
            rb.position = new Vector2(transform.position.x, transform.position.y);
        }
        if (flyingVisual != null)
        {
            flyingVisual.transform.position = new Vector3(x, totalY, z);
        }

        if (groundShadow != null)
        {
            float denom = Mathf.Max(1f, arcHeight + 1f);
            float heightFactor = Mathf.Clamp01((totalY - gY) / denom);
            float scaleFactor = 1f - 0.4f * heightFactor;
            groundShadow.transform.localScale = shadowScale * scaleFactor;
            Color c = shadowColor;
            c.a *= scaleFactor;
            groundShadow.color = c;
        }
    }

    private void Land()
    {
        airborne = false;
        AdjustPosition(landingPosition);
        if (rb != null)
        {
            rb.position = new Vector2(transform.position.x, transform.position.y);
            rb.velocity = Vector2.zero;
        }
        if (flyingVisual != null)
        {
            flyingVisual.SetActive(false);
        }
        if (landedVisual != null)
        {
            landedVisual.SetActive(true);
        }
        if (col != null)
        {
            col.enabled = true;
        }
        wetTimer = 0f;
        if (groundShadow != null)
        {
            groundShadow.transform.localScale = shadowScale;
            groundShadow.color = shadowColor;
        }
        GameAPP.PlaySound(74, 0.5f, 1f);
        ParticleManager.Instance?.SetParticle(1, new Vector2(transform.position.x, transform.position.y), theZombieRow, true);
    }

    private void ApplyWetAura()
    {
        if (board == null || beforeDying)
        {
            return;
        }

        int centerCol = Column;
        int minRow = Mathf.Max(0, theZombieRow - 1);
        int maxRow = Mathf.Min(Mathf.Max(0, board.roadNum - 1), theZombieRow + 1);
        int minCol = Mathf.Max(0, centerCol - 1);
        int maxCol = Mathf.Min(Mathf.Max(0, board.columnNum - 1), centerCol + 1);

        for (int r = minRow; r <= maxRow; r++)
        {
            for (int c = minCol; c <= maxCol; c++)
            {
                List<Plant> plants = Lawnf.Get1x1Plants(c, r);
                if (plants == null)
                {
                    continue;
                }
                foreach (Plant plant in plants)
                {
                    if (plant != null && plant.thePlantHealth > 0 && !isMindControlled)
                    {
                        EffectManager.SetEffect(plant, EffectType.Wet, 0.8f, 1f);
                    }
                }
            }
        }
    }

    protected override void OnAnimatorMove()
    {
    }

    protected override void MoveXUpdate()
    {
    }

    protected override void AttackUpdate()
    {
    }

    protected override void BodyTakeDamage(int damage)
    {
        theHealth -= damage;
    }

    public override bool CanAttack(IDamageable target) => false;

    public override void SetMindControl(bool mustControl = false)
    {
    }

    public override void KnockBack(float distance = 1f, int reason = 0)
    {
    }

    public override void Garliced(bool playSound = false, bool certainRow = false)
    {
    }

    public override void Charred()
    {
        TakeDamage((int)DamageType.Carred, 1800);
    }

    public override void Die(int reason = 0)
    {
        base.Die(2);
    }
}
