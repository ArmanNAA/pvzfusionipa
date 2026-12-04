using System;
using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    public class GameEntity : MonoBehaviour
    {
        private const float highlightBrightness = 2.4f;
        private const float lightSpeed = 5f;

        public Board board;
        public int theColumn;
        public int theRow;
        [SerializeReference]
        public List<EntityComponent> components = new List<EntityComponent>();
        public Team team;
        [Tooltip("被啃咬时使用坚硬目标的音效和碎片。")]
        public bool isHard;

        private float speed = 1f;
        [SerializeField] private EntityVisual visual;

        private readonly Dictionary<NoticeType, List<EntityComponent>> ResponseComponents = new Dictionary<NoticeType, List<EntityComponent>>();
        private readonly Dictionary<Type, EntityComponent> componentCache = new Dictionary<Type, EntityComponent>();
        private List<SpriteRenderer> _spriteRenderers;
        protected bool dying;
        private float theLight;
        private float lastLight;
        private bool isHighlighted;
        private float productionBrightness;

        public bool IsDead => dying;

        public EntityVisual Visual
        {
            get
            {
                if (visual == null)
                    visual = GetComponentInChildren<EntityVisual>(true);
                return visual;
            }
        }

        public Animator Animator
        {
            get
            {
                EntityVisual v = Visual;
                if (v != null && v.Animator != null)
                    return v.Animator;
                return GetComponent<Animator>();
            }
        }

        public float Speed
        {
            get => speed;
            set
            {
                speed = value;
                Animator anim = Animator;
                if (anim != null)
                    anim.SetFloat("Speed", value);
            }
        }

        private List<SpriteRenderer> Renderers
        {
            get
            {
                if (_spriteRenderers == null)
                {
                    _spriteRenderers = new List<SpriteRenderer>();
                    bool preserve = Visual != null && Visual.PreserveSpriteMaterials;
                    foreach (GameObject go in Lawnf.GetChilds(transform))
                    {
                        if (go != null && go.TryGetComponent(out SpriteRenderer sr))
                        {
                            _spriteRenderers.Add(sr);
                            if (!preserve)
                                GameMaterial.SetMaterial(sr, MaterialType.Default);
                        }
                    }
                }
                return _spriteRenderers;
            }
        }

        public virtual void OnRegister() { }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (components == null) return;
            for (int i = 0; i < components.Count; i++)
                components[i]?.OnTriggerEnter(collision);
        }

        public void FlashOnce()
        {
            theLight = 1f;
        }

        public void SetHighlighted(bool highlighted)
        {
            if (isHighlighted == highlighted) return;
            isHighlighted = highlighted;
            ApplyBrightness();
        }

        public void SetProductionBrightness(float brightness)
        {
            if (Mathf.Approximately(productionBrightness, brightness)) return;
            productionBrightness = brightness;
            ApplyBrightness();
        }

        private void FlashUpdate(float dt)
        {
            if (theLight > 0f)
            {
                theLight = Mathf.MoveTowards(theLight, 0f, dt * lightSpeed);
                if (!Mathf.Approximately(theLight, lastLight))
                {
                    lastLight = theLight;
                    ApplyBrightness();
                }
            }
            else if (lastLight > 0f)
            {
                lastLight = 0f;
                ApplyBrightness();
            }
        }

        private void ApplyBrightness()
        {
            float brightness = isHighlighted ? highlightBrightness : (1f + theLight * 1.4f + productionBrightness);
            List<SpriteRenderer> list = Renderers;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                    GameMaterial.SetBrightness(list[i], brightness);
            }
        }

        public void OnUpdate(float dt)
        {
            if (dying) return;
            FlashUpdate(dt);
            if (components == null) return;
            for (int i = 0; i < components.Count; i++)
                components[i]?.OnUpdate(dt);
        }

        public virtual void OnFixedUpdate(float dt)
        {
            if (dying || components == null) return;
            for (int i = 0; i < components.Count; i++)
                components[i]?.OnFixedUpdate(dt);
        }

        public void AddEntityComponent(EntityComponent comp)
        {
            if (comp == null) return;
            comp.Entity = this;
            components.Add(comp);
            componentCache[comp.GetType()] = comp;
            comp.InitComponent();
        }

        public T GetEntityComponent<T>() where T : EntityComponent
        {
            if (TryGetEntityComponent(out T comp))
                return comp;
            return null;
        }

        public bool TryGetEntityComponent<T>(out T comp) where T : EntityComponent
        {
            if (componentCache.TryGetValue(typeof(T), out EntityComponent cached) && cached is T direct)
            {
                comp = direct;
                return true;
            }
            if (components != null)
            {
                for (int i = 0; i < components.Count; i++)
                {
                    if (components[i] is T match)
                    {
                        componentCache[typeof(T)] = match;
                        comp = match;
                        return true;
                    }
                }
            }
            comp = null;
            return false;
        }

        public void Notice(NoticeType noticeType)
        {
            if (!ResponseComponents.TryGetValue(noticeType, out List<EntityComponent> listeners)) return;
            for (int i = 0; i < listeners.Count; i++)
                listeners[i]?.HandleNotice(noticeType);
        }

        public void RegisterNotice(NoticeType noticeType, EntityComponent component)
        {
            if (component == null) return;
            if (!ResponseComponents.TryGetValue(noticeType, out List<EntityComponent> listeners))
            {
                listeners = new List<EntityComponent>();
                ResponseComponents[noticeType] = listeners;
            }
            if (!listeners.Contains(component))
                listeners.Add(component);
        }

        public void UnRegisterNotice(NoticeType noticeType, EntityComponent component)
        {
            if (component != null && ResponseComponents.TryGetValue(noticeType, out List<EntityComponent> listeners))
                listeners.Remove(component);
        }

        public void Die()
        {
            if (dying) return;
            dying = true;
            OnDeath();
        }

        protected virtual void OnDeath() { }
    }
}
