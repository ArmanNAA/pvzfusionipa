using UnityEngine;

public class LanternLaser : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    [Min(0.01f)] public float lifetime = 0.5f;
    private Color color;

    private void OnEnable()
    {
        ResetForPool();
    }

    internal void ResetForPool()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>(true);
        if (spriteRenderer != null) color = spriteRenderer.color;
        else color.a = lifetime;
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    internal void Tick(float dt)
    {
        color.a = Mathf.Max(0f, color.a - dt);
        if (spriteRenderer != null) spriteRenderer.color = color;
        if (color.a == 0f)
        {
            var particle = GetComponentInParent<Particle>();
            if (particle != null && particle.IsBorrowed) particle.Die();
            else Destroy(gameObject);
        }
    }
}
