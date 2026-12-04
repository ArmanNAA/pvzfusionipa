using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
public class DoomShaderComposite : MonoBehaviour
{
    [SerializeField] private Mesh animationMesh;
    [SerializeField] private Material animationMaterial;
    [SerializeField] private Mesh compositeMesh;
    [SerializeField] private Material compositeMaterial;
    [SerializeField] private float fadeDuration = 0.25f;

    private static readonly int BakeModeId = Shader.PropertyToID("_BakeMode");
    private static readonly int BakeRectId = Shader.PropertyToID("_BakeRect");
    private static readonly int TextureId = Shader.PropertyToID("_MainTex");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock bakeProperties;
    private MaterialPropertyBlock displayProperties;
    private RenderTexture target;
    private CommandBuffer commands;

    public bool HasCompositeResources => animationMesh != null && animationMaterial != null
        && compositeMesh != null && compositeMaterial != null;

    private void Awake() => CacheComponents();

    private void CacheComponents()
    {
        if (meshFilter == null) meshFilter = GetComponent<MeshFilter>();
        if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
        bakeProperties ??= new MaterialPropertyBlock();
        displayProperties ??= new MaterialPropertyBlock();
    }

    public void Show(float time, float duration)
    {
        CacheComponents();
        if (meshFilter == null || meshRenderer == null) return;

        float fadeStart = Mathf.Max(0f, duration - fadeDuration);
        if (!HasCompositeResources || time <= fadeStart)
        {
            RestoreSource();
            ReleaseTarget();
            return;
        }

        float progress = Mathf.Clamp01((time - fadeStart) / Mathf.Max(0.001f, fadeDuration));
        float opacity = 1f - Mathf.SmoothStep(0f, 1f, progress);
        if (opacity > 0f)
        {
            if (target == null)
            {
                target = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32);
                target.name = "doom_shader_composite";
                target.filterMode = FilterMode.Bilinear;
                target.wrapMode = TextureWrapMode.Clamp;
                commands = new CommandBuffer { name = "Doom cloud fade" };
            }

            meshRenderer.GetPropertyBlock(bakeProperties);
            bakeProperties.SetFloat(BakeModeId, 1f);
            Bounds bounds = animationMesh.bounds;
            bakeProperties.SetVector(BakeRectId, new Vector4(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y));
            commands.Clear();
            commands.SetRenderTarget(target);
            commands.ClearRenderTarget(false, true, Color.clear);
            commands.DrawMesh(animationMesh, Matrix4x4.identity, animationMaterial, 0, 0, bakeProperties);

            RenderTexture previous = RenderTexture.active;
            try
            {
                Graphics.ExecuteCommandBuffer(commands);
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        meshFilter.sharedMesh = compositeMesh;
        meshRenderer.sharedMaterial = compositeMaterial;
        displayProperties.Clear();
        displayProperties.SetTexture(TextureId, target != null ? target : Texture2D.blackTexture);
        displayProperties.SetFloat(OpacityId, opacity);
        meshRenderer.SetPropertyBlock(displayProperties);
    }

    private void RestoreSource()
    {
        if (meshFilter != null && animationMesh != null)
            meshFilter.sharedMesh = animationMesh;
        if (meshRenderer != null && animationMaterial != null)
            meshRenderer.sharedMaterial = animationMaterial;
    }

    private void ReleaseTarget()
    {
        if (target != null) RenderTexture.ReleaseTemporary(target);
        target = null;
        commands?.Release();
        commands = null;
    }

    private void OnDisable()
    {
        RestoreSource();
        ReleaseTarget();
    }

    private void OnDestroy() => ReleaseTarget();
}
