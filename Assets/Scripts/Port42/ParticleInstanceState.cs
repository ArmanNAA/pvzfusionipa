using System;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class ParticleInstanceState
{
    private readonly struct TransformState
    {
        internal readonly Transform Transform;
        private readonly Vector3 position;
        private readonly Vector3 scale;
        private readonly Quaternion rotation;
        private readonly bool active;

        internal TransformState(Transform transform)
        {
            Transform = transform;
            position = transform.localPosition;
            scale = transform.localScale;
            rotation = transform.localRotation;
            active = transform.gameObject.activeSelf;
        }

        internal void Restore(bool restoreActive)
        {
            if (Transform == null) return;
            Transform.SetLocalPositionAndRotation(position, rotation);
            Transform.localScale = scale;
            if (restoreActive) Transform.gameObject.SetActive(active);
        }
    }

    private readonly struct RendererState
    {
        internal readonly Renderer Renderer;
        private readonly bool enabled;
        private readonly int layer;
        private readonly int order;
        private readonly Material[] materials;
        private readonly MaterialPropertyBlock properties;

        internal RendererState(Renderer renderer)
        {
            Renderer = renderer;
            enabled = renderer.enabled;
            layer = renderer.sortingLayerID;
            order = renderer.sortingOrder;
            materials = renderer.sharedMaterials;
            properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
        }

        internal void Restore()
        {
            if (Renderer == null) return;
            Renderer.enabled = enabled;
            Renderer.sortingLayerID = layer;
            Renderer.sortingOrder = order;
            Renderer.sharedMaterials = materials;
            Renderer.SetPropertyBlock(properties.isEmpty ? null : properties);
        }
    }

    private readonly struct SpriteState
    {
        private readonly SpriteRenderer renderer;
        private readonly Sprite sprite;
        private readonly Color color;
        private readonly bool flipX;
        private readonly bool flipY;

        internal SpriteState(SpriteRenderer renderer)
        {
            this.renderer = renderer;
            sprite = renderer.sprite;
            color = renderer.color;
            flipX = renderer.flipX;
            flipY = renderer.flipY;
        }

        internal void Restore()
        {
            if (renderer == null) return;
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.flipX = flipX;
            renderer.flipY = flipY;
        }
    }

    private sealed class SystemState
    {
        internal readonly ParticleSystem System;
        private readonly bool playOnAwake;
        private readonly bool hideOnEnd;
        private readonly ParticleSystem.MinMaxCurve startSpeed;
        private readonly ParticleSystem.MinMaxCurve startLifetime;
        private readonly ParticleSystem.MinMaxGradient startColor;
        private readonly ParticleSystemStopAction stopAction;
        private readonly Sprite[] textureSprites;
        private readonly float simulationSpeed;
        private readonly bool emission;
        private bool resume;

        internal SystemState(ParticleSystem system, bool root)
        {
            System = system;
            var main = system.main;
            playOnAwake = main.playOnAwake;
            stopAction = main.stopAction;
            hideOnEnd = !root && (stopAction == ParticleSystemStopAction.Disable
                || stopAction == ParticleSystemStopAction.Destroy);
            startSpeed = main.startSpeed;
            startLifetime = main.startLifetime;
            startColor = main.startColor;
            simulationSpeed = main.simulationSpeed;
            emission = system.emission.enabled;

            var animation = system.textureSheetAnimation;
            if (animation.mode == ParticleSystemAnimationMode.Sprites)
            {
                textureSprites = new Sprite[animation.spriteCount];
                for (int i = 0; i < textureSprites.Length; i++)
                    textureSprites[i] = animation.GetSprite(i);
            }

            main.stopAction = ParticleSystemStopAction.None;
            main.playOnAwake = false;
        }

        internal void Reset()
        {
            if (System == null) return;
            var main = System.main;
            main.stopAction = ParticleSystemStopAction.None;
            Stop();
            main.playOnAwake = false;
            main.startSpeed = startSpeed;
            main.startLifetime = startLifetime;
            main.startColor = startColor;
            main.simulationSpeed = simulationSpeed;
            var module = System.emission;
            module.enabled = emission;
            if (textureSprites == null) return;

            var animation = System.textureSheetAnimation;
            while (animation.spriteCount > textureSprites.Length)
                animation.RemoveSprite(animation.spriteCount - 1);
            for (int i = 0; i < textureSprites.Length; i++)
            {
                if (i < animation.spriteCount)
                    animation.SetSprite(i, textureSprites[i]);
                else
                    animation.AddSprite(textureSprites[i]);
            }
        }

        internal void Play()
        {
            if (System != null && playOnAwake && System.gameObject.activeInHierarchy)
                System.Play(false);
        }

        internal void Stop()
        {
            resume = false;
            if (System != null)
                System.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        internal void SetPaused(bool pause)
        {
            if (System == null || !System.gameObject.activeInHierarchy) return;
            if (pause)
            {
                resume = System.isPlaying;
                if (resume) System.Pause(false);
            }
            else if (resume)
            {
                resume = false;
                System.Play(false);
            }
        }

        internal void HideFinishedChild()
        {
            if (hideOnEnd && System != null && System.gameObject.activeInHierarchy && !System.IsAlive(false))
                System.gameObject.SetActive(false);
        }
    }

    private sealed class AnimatorState
    {
        private readonly Animator animator;
        private readonly bool enabled;
        private readonly float speed;
        private float resumeSpeed;

        internal AnimatorState(Animator animator)
        {
            this.animator = animator;
            enabled = animator.enabled;
            speed = animator.speed;
        }

        internal void Prepare()
        {
            if (animator == null) return;
            animator.enabled = enabled;
            animator.speed = speed;
            resumeSpeed = speed;
        }

        internal void Restart()
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null)
                return;

            animator.Rebind();
            foreach (var parameter in animator.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Trigger)
                    animator.ResetTrigger(parameter.nameHash);
            }
        }

        internal void SetPaused(bool pause)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            if (pause) resumeSpeed = animator.speed;
            animator.speed = pause ? 0f : resumeSpeed;
        }
    }

    private readonly struct GroupState
    {
        private readonly SortingGroup group;
        private readonly bool enabled;
        private readonly int layer;
        private readonly int order;

        internal GroupState(SortingGroup group)
        {
            this.group = group;
            enabled = group.enabled;
            layer = group.sortingLayerID;
            order = group.sortingOrder;
        }

        internal void Restore()
        {
            if (group == null) return;
            group.enabled = enabled;
            group.sortingLayerID = layer;
            group.sortingOrder = order;
        }
    }

    private readonly TransformState[] nodes;
    private readonly RendererState[] renderers;
    private readonly SpriteState[] sprites;
    private readonly SystemState[] systems;
    private readonly AnimatorState[] animators;
    private readonly GroupState[] groups;
    private readonly SortingGroup rootGroup;
    private readonly ParticleSystem rootSystem;
    private readonly ParticleSystemStopAction rootAction;
    private readonly bool anyLoop;
    private readonly ParticleSystem[] unpooledSystems;

    internal ParticleInstanceState(Particle particle, bool pooled)
    {
        rootSystem = particle.GetComponent<ParticleSystem>();
        if (!pooled)
        {
            unpooledSystems = particle.GetComponentsInChildren<ParticleSystem>(true);
            if (rootSystem != null)
            {
                var main = rootSystem.main;
                main.stopAction = ParticleSystemStopAction.Callback;
            }
            return;
        }

        nodes = Array.ConvertAll(particle.GetComponentsInChildren<Transform>(true), item => new TransformState(item));
        renderers = Array.ConvertAll(particle.GetComponentsInChildren<Renderer>(true), item => new RendererState(item));
        sprites = Array.ConvertAll(particle.GetComponentsInChildren<SpriteRenderer>(true), item => new SpriteState(item));
        animators = Array.ConvertAll(particle.GetComponentsInChildren<Animator>(true), item => new AnimatorState(item));

        if (!particle.TryGetComponent(out rootGroup))
        {
            rootGroup = particle.gameObject.AddComponent<SortingGroup>();
            rootGroup.enabled = false;
        }
        groups = Array.ConvertAll(particle.GetComponentsInChildren<SortingGroup>(true), item => new GroupState(item));
        if (rootSystem != null) rootAction = rootSystem.main.stopAction;

        var components = particle.GetComponentsInChildren<ParticleSystem>(true);
        systems = new SystemState[components.Length];
        for (int i = 0; i < components.Length; i++)
        {
            var system = components[i];
            anyLoop |= system.main.loop;
            systems[i] = new SystemState(system, system == rootSystem);
        }
    }

    internal void Restore()
    {
        for (int i = 0; i < nodes.Length; i++)
            nodes[i].Restore(restoreActive: i != 0);
        foreach (var renderer in renderers) renderer.Restore();
        foreach (var sprite in sprites) sprite.Restore();
        foreach (var group in groups) group.Restore();
        foreach (var system in systems) system.Reset();
        foreach (var animator in animators) animator.Prepare();
    }

    internal void ApplySorting(string layer, bool legacy, bool setLayer)
    {
        if (!setLayer) return;
        if (!legacy)
        {
            rootGroup.enabled = true;
            rootGroup.sortingLayerName = layer;
            return;
        }
        foreach (var snapshot in renderers)
        {
            var renderer = snapshot.Renderer;
            if (renderer is SpriteRenderer || renderer is ParticleSystemRenderer)
                renderer.sortingLayerName = layer;
        }
    }

    internal void Play(bool paused)
    {
        foreach (var animator in animators) animator.Restart();
        foreach (var system in systems) system.Play();
        if (paused) SetPaused(true);
    }

    internal void SetPaused(bool paused)
    {
        foreach (var system in systems) system.SetPaused(paused);
        foreach (var animator in animators) animator.SetPaused(paused);
    }

    internal void Stop()
    {
        foreach (var system in systems) system.Stop();
    }

    internal void SetSpeed(float speed)
    {
        if (systems == null)
        {
            foreach (var system in unpooledSystems)
            {
                if (system == null) continue;
                var main = system.main;
                main.simulationSpeed = speed;
            }
            return;
        }
        foreach (var snapshot in systems)
        {
            if (snapshot.System == null) continue;
            var main = snapshot.System.main;
            main.simulationSpeed = speed;
        }
    }

    internal bool Completed()
    {
        foreach (var system in systems) system.HideFinishedChild();
        if (rootSystem != null && !rootSystem.main.loop && (rootAction == ParticleSystemStopAction.Disable
            || rootAction == ParticleSystemStopAction.Destroy))
            return !rootSystem.IsAlive(false);

        if (anyLoop || systems.Length == 0)
            return false;

        foreach (var system in systems)
        {
            if (system.System != null && system.System.gameObject.activeInHierarchy && system.System.IsAlive(false))
                return false;
        }
        return true;
    }
}
