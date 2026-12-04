using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class CherryMagnet : Magnetshroom
{
    public Transform attrackCenter;
    public float gravitationalForce;

    protected float _portAuraTimer;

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
    }

    protected override void Update()
    {
        base.Update();
        if (board == null || GameAPP.theGameStatus != 0) return;
        if (_portAuraTimer > 0f) _portAuraTimer -= Time.deltaTime;
        if (_portAuraTimer <= 0f)
        {
            _portAuraTimer = 0.5f;
        }
    }

    protected virtual void AttackUpdate()
    {
        if (attributeCountdown <= 0f) TargetItemUpdate();
    }
    public virtual void AttrackItem()
    {
        SetBucketColor(transform);
    }
    public virtual void ChangeLayer()
    {
        var a = anim; if (a != null) a.SetTrigger("bullet11");
    }
    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        { if (board != null) { int _portDmg = Port41ContentBootstrap.GetPlantAttackDamage(this, 1800); AoeDamage.MidBomb(transform.position, 2.5f, zombieLayer, thePlantRow, _portDmg, thePlantType); ParticleManager.Instance?.SetParticle(11, transform.position, Mathf.Clamp(thePlantRow, 0, 11)); GameAPP.PlaySound(40, 0.5f, 1f); } }
    }

    public virtual void SetItemUseable()
    {
        SetAndGetRigidbody2D(gameObject);
        SetBucketColor(transform);
    }
    public virtual void TargetItemUpdate()
    {
        if (board == null) return;
        new BoardAction(board).CreateCherryExplode(transform.position, thePlantRow, damage: 1800);
        GameAPP.PlaySound(40, 0.4f, 1f);
        this.SetAttributeCountdown(5f);
    }
    public virtual bool UseItem(int type, Bucket bucket)
    {
        this.SetAttributeCountdown(5f);
        GameAPP.PlaySound(83, 0.5f, 1f);
        if (bucket != null) Object.Destroy(bucket.gameObject);
        TargetItemUpdate();
        return true;
    }

    private Rigidbody2D SetAndGetRigidbody2D(GameObject obj)
    {
        if (obj == null) return null;
        Rigidbody2D rb = obj.TryGetComponent<Rigidbody2D>(out var existing) ? existing : obj.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        Vector2 origin = attrackCenter != null ? (Vector2)attrackCenter.position : (Vector2)transform.position;
        Vector2 dir = ((Vector2)obj.transform.position - origin).normalized;
        rb.velocity = GetCounterClockwiseVector(dir * Mathf.Max(2f, gravitationalForce), 15f);
        return rb;
    }

    private void SetBucketColor(Transform tr)
    {
        if (tr == null) return;
        if (tr.TryGetComponent<SpriteRenderer>(out var sr))
        {
            sr.color = new Color(1f, 0.4f, 0.4f, 1f);
        }
        for (int i = 0; i < tr.childCount; i++)
        {
            SetBucketColor(tr.GetChild(i));
        }
    }

    private Vector2 GetCounterClockwiseVector(Vector2 originalVector, float angleDegrees)
    {
        float rad = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(originalVector.x * cos - originalVector.y * sin, originalVector.x * sin + originalVector.y * cos);
    }

    protected virtual IEnumerator MoveObject(GameObject obj, Vector2 targetPosition, float duration)
    {
        if (obj == null) yield break;
        Vector2 start = obj.transform.position;
        float elapsed = 0f;
        float d = Mathf.Max(0.05f, duration);
        while (elapsed < d && obj != null)
        {
            elapsed += Time.deltaTime;
            obj.transform.position = Vector2.Lerp(start, targetPosition, Mathf.Clamp01(elapsed / d));
            yield return null;
        }
    }

    protected override GameObject SearchZombie()
    {
        if (this == null) return default;
        var z = Lawnf.GetNearestZombie(transform.position, -1, 8f);
        return z != null ? z.gameObject : null;
    }
}
