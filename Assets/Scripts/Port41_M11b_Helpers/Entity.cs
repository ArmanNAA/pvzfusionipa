using System.Collections.Generic;
using UnityEngine;

public class Entity : MonoBehaviour, IDamageable, IDamageMaker
{
    public virtual Team Team { get; set; } = Team.Player;
    public virtual int Row => 0;
    protected readonly HashSet<int> buffs = new HashSet<int>();
    protected readonly Dictionary<int, object> effects = new Dictionary<int, object>();

    public virtual bool CanAttack(IDamageable target) => target != null && target.Team != Team;
    public virtual void TakeDamage(int value, IDamageMaker damageFrom, DamageType damageType = DamageType.Normal, int reportType = -1, bool fix = false)
    {
        if (value <= 0) return;
    }
    public virtual bool HasBuff(int buffId) => buffs.Contains(buffId);
    public virtual void AddBuff(int buffId) => buffs.Add(buffId);
    public virtual void RemoveBuff(int buffId) => buffs.Remove(buffId);
    public virtual void RemoveBuff<T>()
    {
        effects.Remove(typeof(T).GetHashCode());
    }
    public virtual bool TryGetEffect<T>(out T effect) where T : class
    {
        if (effects.TryGetValue(typeof(T).GetHashCode(), out var val) && val is T typed)
        {
            effect = typed;
            return true;
        }
        effect = null;
        return false;
    }
    public virtual void RegisterEffect<T>(T effect) where T : class
    {
        if (effect != null) effects[typeof(T).GetHashCode()] = effect;
    }

    protected readonly List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();
    protected Animator anim;

    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        if (anim != null) anim.keepAnimatorStateOnDisable = true;
        GetSpriteRenderers();
    }

    protected virtual void GetSpriteRenderers()
    {
        spriteRenderers.Clear();
        var queue = new Queue<Transform>();
        queue.Enqueue(transform);
        while (queue.Count > 0)
        {
            Transform cur = queue.Dequeue();
            if (cur == null) continue;
            if (cur.TryGetComponent<SpriteRenderer>(out var sr)) spriteRenderers.Add(sr);
            foreach (Transform child in cur) queue.Enqueue(child);
        }
    }

    public void SetPosition(Vector3 targetPosition)
    {
        transform.position = targetPosition;
    }
}

