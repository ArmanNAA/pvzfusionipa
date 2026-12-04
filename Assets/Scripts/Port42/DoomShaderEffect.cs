using UnityEngine;

public class DoomShaderEffect : Particle_doom
{
    [SerializeField] private float duration = 2.05f;
    [SerializeField] private float flashLeadIn = 0.25f;

    private static readonly int EffectTimeId = Shader.PropertyToID("_EffectTime");
    private static readonly int DurationId = Shader.PropertyToID("_Duration");
    private static readonly int CloudDelayId = Shader.PropertyToID("_CloudDelay");
    private MeshRenderer cloudRenderer;
    private MaterialPropertyBlock properties;
    private DoomShaderComposite composite;

    public float Duration => duration + flashLeadIn;

    protected override void Awake()
    {
        base.Awake();
        cloudRenderer = GetComponent<MeshRenderer>();
        composite = GetComponent<DoomShaderComposite>();
        properties ??= new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        existTimer = 0f;
        SetPreviewTime(0f);
    }

    protected override void Tick(float dt)
    {
        existTimer += dt;
        SetPreviewTime(existTimer);
        if (AutoRelease && existTimer >= Duration)
            Die();
    }

    public void SetPreviewTime(float time)
    {
        if (cloudRenderer == null) cloudRenderer = GetComponent<MeshRenderer>();
        if (cloudRenderer == null) return;

        properties ??= new MaterialPropertyBlock();
        cloudRenderer.GetPropertyBlock(properties);
        properties.SetFloat(EffectTimeId, Mathf.Max(0f, time));
        properties.SetFloat(DurationId, Mathf.Max(0.1f, Duration));
        properties.SetFloat(CloudDelayId, flashLeadIn);
        cloudRenderer.SetPropertyBlock(properties);

        if (composite == null) composite = GetComponent<DoomShaderComposite>();
        if (composite != null) composite.Show(Mathf.Max(0f, time), Duration);
    }
}
