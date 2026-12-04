using System.Collections.Generic;
using Spine.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class UnitVisualEffectBridge : MonoBehaviour
{
    private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int TransparencyId = Shader.PropertyToID("_Transparent");
    private static readonly int SpeedId = Animator.StringToHash("Speed");
    private static readonly int ShootId = Animator.StringToHash("shoot");

    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<SkeletonAnimation> skeletons = new List<SkeletonAnimation>();
    private readonly List<MeshRenderer> skeletonMeshes = new List<MeshRenderer>();
    private readonly List<Material> sharedMaterials = new List<Material>();

    private MaterialPropertyBlock properties;
    private Animator animator;
    private RuntimeAnimatorController speedController;
    private bool animatorHasSpeed;
    private bool renderersDirty = true;

    public static UnitVisualEffectBridge GetOrAdd(GameObject unit)
    {
        if (unit.TryGetComponent<UnitVisualEffectBridge>(out var bridge))
        {
            return bridge;
        }
        return unit.AddComponent<UnitVisualEffectBridge>();
    }

    internal static void BindImportedSpineAtlasText(GameObject source)
    {
        foreach (var skeleton in source.GetComponentsInChildren<SkeletonAnimation>(true))
        {
            var atlases = skeleton.skeletonDataAsset?.atlasAssets;
            if (atlases == null)
                continue;

            // Some imported descriptors use an extension Unity cannot resolve as a TextAsset.
            // The Resources alias retains the original atlas data without touching source assets.
            foreach (var entry in atlases)
            {
                if (entry is SpineAtlasAsset atlas && atlas.atlasFile == null)
                    atlas.atlasFile = Resources.Load<TextAsset>("EvolutionCompatibility/Spine/" + atlas.name);
            }
        }
    }

    /// <summary>Refresh after adding or moving a visual deeper in the hierarchy.</summary>
    public void RefreshRenderers()
    {
        sprites.Clear();
        skeletons.Clear();
        skeletonMeshes.Clear();
        animator = GetComponent<Animator>();
        CollectRenderers(transform);
        renderersDirty = false;
    }

    private void OnTransformChildrenChanged()
    {
        renderersDirty = true;
    }

    private void EnsureRenderers()
    {
        if (renderersDirty)
        {
            RefreshRenderers();
        }
    }

    private void CollectRenderers(Transform node)
    {
        if (node.name == "Shadow")
        {
            return;
        }
        if (node.TryGetComponent<SpriteRenderer>(out var sprite))
        {
            sprites.Add(sprite);
        }
        if (node.TryGetComponent<SkeletonAnimation>(out var skeleton))
        {
            skeletons.Add(skeleton);
            if (node.TryGetComponent<MeshRenderer>(out var mesh))
            {
                skeletonMeshes.Add(mesh);
            }
        }
        for (int i = 0; i < node.childCount; i++)
        {
            CollectRenderers(node.GetChild(i));
        }
    }

    public void SetTintColor(Color color)
    {
        EnsureRenderers();
        foreach (var sprite in sprites)
        {
            if (sprite != null)
            {
                // Legacy sprite materials receive tint as vertex color.
                sprite.color = color;
            }
        }
        foreach (var animation in skeletons)
        {
            if (animation != null)
            {
                animation.Skeleton?.SetColor(color);
            }
        }
    }

    public void SetBrightness(float brightness)
    {
        SetVisualFloat(BrightnessId, brightness);
    }

    internal void SetTransparency(float transparency)
    {
        SetVisualFloat(TransparencyId, transparency);
    }

    private void SetVisualFloat(int property, float value)
    {
        EnsureRenderers();
        foreach (var sprite in sprites)
        {
            if (sprite != null)
            {
                ApplyMaterialProperty(sprite, sprite.sharedMaterial, -1, property, value, false);
            }
        }
        foreach (var mesh in skeletonMeshes)
        {
            if (mesh == null)
            {
                continue;
            }
            mesh.GetSharedMaterials(sharedMaterials);
            if (sharedMaterials.Count == 0)
            {
                continue;
            }

            bool useTint = property == BrightnessId;
            // The renderer-wide block is also available to Spine's draw-order workaround.
            ApplyMaterialProperty(mesh, sharedMaterials[0], -1, property, value, useTint);
            for (int i = 0; sharedMaterials.Count > 1 && i < sharedMaterials.Count; i++)
            {
                ApplyMaterialProperty(mesh, sharedMaterials[i], i, property, value, useTint);
            }
            sharedMaterials.Clear();
        }
    }

    private void ApplyMaterialProperty(Renderer target, Material material, int materialIndex, int property, float value, bool allowTint)
    {
        if (material == null)
        {
            return;
        }
        bool hasProperty = material.HasProperty(property);
        if (!hasProperty && (!allowTint || !material.HasProperty(ColorId)))
        {
            return;
        }

        if (properties == null)
        {
            properties = new MaterialPropertyBlock();
        }
        if (materialIndex < 0)
        {
            target.GetPropertyBlock(properties);
        }
        else
        {
            target.GetPropertyBlock(properties, materialIndex);
            if (properties.isEmpty)
            {
                target.GetPropertyBlock(properties);
            }
        }

        if (hasProperty)
        {
            properties.SetFloat(property, value);
        }
        else
        {
            // The official Spine skeleton shaders multiply the mesh vertex tint by _Color.
            // Brightness scales this material color and leaves the skeleton tint and alpha alone.
            Color color = material.GetColor(ColorId);
            properties.SetColor(ColorId, new Color(color.r * value, color.g * value, color.b * value, color.a));
        }

        if (materialIndex < 0)
        {
            target.SetPropertyBlock(properties);
        }
        else
        {
            target.SetPropertyBlock(properties, materialIndex);
        }
    }

    public void SetPlaybackSpeed(float speed)
    {
        EnsureRenderers();
        if (animator != null)
        {
            var controller = animator.runtimeAnimatorController;
            if (controller != speedController)
            {
                speedController = controller;
                animatorHasSpeed = false;
                if (controller != null)
                {
                    foreach (var parameter in animator.parameters)
                    {
                        if (parameter.nameHash == SpeedId && parameter.type == AnimatorControllerParameterType.Float)
                        {
                            animatorHasSpeed = true;
                            break;
                        }
                    }
                }
            }
            if (controller != null && animatorHasSpeed)
            {
                animator.SetFloat(SpeedId, speed);
            }
        }
        foreach (var animation in skeletons)
        {
            if (animation != null)
            {
                // This scale drives both AnimationState.Update and Spine's skeletal physics.
                animation.timeScale = speed;
            }
        }
    }

    internal bool TryPlaySpineAttack()
    {
        EnsureRenderers();
        if (skeletons.Count == 0)
            return false;

        // Retain the authored Animator events when the controller already handles shooting.
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (var parameter in animator.parameters)
            {
                if (parameter.nameHash == ShootId && parameter.type == AnimatorControllerParameterType.Trigger)
                    return false;
            }
        }

        foreach (var animation in skeletons)
        {
            if (animation == null || !animation.isActiveAndEnabled || !animation.valid)
                continue;

            var data = animation.Skeleton.Data;
            var attack = data.FindAnimation("shoot") ?? data.FindAnimation("attack");
            if (attack == null)
                continue;

            var state = animation.AnimationState;
            state.SetAnimation(0, attack, false);
            var idle = data.FindAnimation("idle");
            if (idle != null)
                state.AddAnimation(0, idle, true, 0f);
            return true;
        }
        return false;
    }

    /// <summary>Set the sorting layer and add an offset to each authored/current sorting order.</summary>
    public void SetSortingLayerAndOrder(string layerName, int orderOffset)
    {
        EnsureRenderers();
        foreach (var sprite in sprites)
        {
            ApplySorting(sprite, layerName, orderOffset);
        }
        foreach (var mesh in skeletonMeshes)
        {
            ApplySorting(mesh, layerName, orderOffset);
        }
    }

    private static void ApplySorting(Renderer renderer, string layerName, int orderOffset)
    {
        if (renderer != null)
        {
            renderer.sortingLayerName = layerName;
            renderer.sortingOrder += orderOffset;
        }
    }
}
