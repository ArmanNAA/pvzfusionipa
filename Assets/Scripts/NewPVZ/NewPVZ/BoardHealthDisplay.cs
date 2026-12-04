using System;
using System.Collections.Generic;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace NewPVZ
{
    internal sealed class BoardHealthDisplay
    {
        private sealed class Target
        {
            private readonly BoardHealthDisplay owner;
            private readonly PlantEntity plant;
            private readonly FirstArmorComponent armor;
            private readonly SecondArmorComponent shield;
            private bool registered;
            private int shownHealth = -1;
            private int shownArmor = -1;
            private int shownMaxHealth = -1;
            private int shownMaxArmor = -1;
            private int shownShield = -1;
            private int shownMaxShield = -1;

            internal readonly GameEntity Entity;
            internal readonly HealthComponent Health;
            internal readonly Transform Anchor;
            internal PlantHealthView PlantView;
            internal TextMeshPro ZombieText;
            internal bool Queued;

            internal bool IsPlant => plant != null;

            internal bool Visible
            {
                get
                {
                    if (Entity == null || Health == null || Health.Health <= 0f)
                        return false;
                    if (IsPlant)
                        return owner.board != null && (owner.board.showPlantHealth > 0 || Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));
                    return owner.board != null && owner.board.showZombieHealth;
                }
            }

            internal Target(BoardHealthDisplay owner, GameEntity entity, HealthComponent health)
            {
                this.owner = owner;
                Entity = entity;
                Health = health;
                plant = entity as PlantEntity;
                Anchor = entity.Visual != null ? entity.Visual.transform : entity.transform;
                armor = entity.GetEntityComponent<FirstArmorComponent>();
                shield = entity.GetEntityComponent<SecondArmorComponent>();

                if (health != null) health.Changed += MarkDirty;
                if (armor != null) armor.Changed += MarkDirty;
                if (shield != null) shield.Changed += MarkDirty;
                if (plant != null) plant.Moved += HudMoved;
                registered = true;
            }

            internal void Detach()
            {
                if (!registered) return;
                registered = false;
                if (Health != null) Health.Changed -= MarkDirty;
                if (armor != null) armor.Changed -= MarkDirty;
                if (shield != null) shield.Changed -= MarkDirty;
                if (plant != null) plant.Moved -= HudMoved;
            }

            internal void Hide()
            {
                if (PlantView != null) PlantView.Hide();
                if (ZombieText != null && ZombieText.gameObject.activeSelf)
                    ZombieText.gameObject.SetActive(false);
            }

            internal void HudMoved(Vector3 _)
            {
                if (PlantView != null && plant != null)
                    PlantView.Follow(Anchor, plant.thePlantType);
            }

            internal void MarkDirty()
            {
                if (!Queued && Visible)
                {
                    Queued = true;
                    owner.dirty.Add(this);
                }
            }

            internal void UpdateHealthText()
            {
                if (ZombieText == null || Health == null) return;
                int hp = Mathf.CeilToInt(Mathf.Max(0f, Health.Health));
                int maxHp = Mathf.CeilToInt(Mathf.Max(1f, Health.MaxHealth));
                int a = armor != null ? Mathf.CeilToInt(Mathf.Max(0f, armor.Health)) : 0;
                int maxA = armor != null ? Mathf.CeilToInt(Mathf.Max(0f, armor.maxHealth)) : 0;
                int s = shield != null ? Mathf.CeilToInt(Mathf.Max(0f, shield.Health)) : 0;
                int maxS = shield != null ? Mathf.CeilToInt(Mathf.Max(0f, shield.maxHealth)) : 0;

                if (!ZombieText.gameObject.activeSelf)
                    ZombieText.gameObject.SetActive(true);

                if (shownHealth == hp && shownMaxHealth == maxHp && shownArmor == a && shownMaxArmor == maxA && shownShield == s && shownMaxShield == maxS)
                    return;

                shownHealth = hp;
                shownMaxHealth = maxHp;
                shownArmor = a;
                shownMaxArmor = maxA;
                shownShield = s;
                shownMaxShield = maxS;

                if (a > 0 && s > 0)
                    ZombieText.SetText("{0}/{1}\n{2}/{3} {4}/{5}", hp, maxHp, a, maxA, s, maxS);
                else if (a > 0)
                    ZombieText.SetText("{0}/{1}\n{2}/{3}", hp, maxHp, a, maxA);
                else if (s > 0)
                    ZombieText.SetText("{0}/{1}\n{2}/{3}", hp, maxHp, s, maxS);
                else
                    ZombieText.SetText("{0}/{1}", hp, maxHp);
            }
        }

        private static readonly ProfilerMarker flushMarker = new ProfilerMarker("NewPVZ.BoardHealthDisplay.Flush");

        private readonly Board board;
        private readonly Dictionary<GameEntity, Target> targets = new Dictionary<GameEntity, Target>();
        private readonly List<Target> dirty = new List<Target>();
        private readonly Stack<PlantHealthView> plantPool = new Stack<PlantHealthView>();
        private readonly Stack<TextMeshPro> zombiePool = new Stack<TextMeshPro>();

        private PlantHealthView plantPrefab;
        private TMP_FontAsset zombieFont;
        private Transform uiParent;
        private Matrix4x4 canvasMatrix;
        private bool disposed;

        internal BoardHealthDisplay(Board board)
        {
            this.board = board;
        }

        internal void Register(GameEntity entity)
        {
            if (disposed || entity == null || targets.ContainsKey(entity)) return;
            if (!entity.TryGetEntityComponent(out HealthComponent health) || health == null) return;
            Target t = new Target(this, entity, health);
            targets.Add(entity, t);
            t.MarkDirty();
        }

        internal void Unregister(GameEntity entity, bool recycleZombie = true)
        {
            if (entity == null || !targets.Remove(entity, out Target t)) return;
            t.Detach();
            t.Hide();
            if (t.PlantView != null)
            {
                plantPool.Push(t.PlantView);
                t.PlantView = null;
            }
            if (t.ZombieText != null)
            {
                if (recycleZombie)
                {
                    t.ZombieText.transform.SetParent(board != null ? board.transform : null, false);
                    zombiePool.Push(t.ZombieText);
                }
                else
                {
                    UnityEngine.Object.Destroy(t.ZombieText.gameObject);
                }
                t.ZombieText = null;
            }
        }

        internal void SetVisibility(bool plants)
        {
            if (disposed) return;
            foreach (Target t in targets.Values)
            {
                if (t == null || t.IsPlant != plants) continue;
                if (t.Visible) t.MarkDirty();
                else t.Hide();
            }
        }

        internal void Flush()
        {
            if (disposed) return;
            using (flushMarker.Auto())
            {
                if (uiParent != null)
                {
                    Matrix4x4 m = uiParent.localToWorldMatrix;
                    if (m != canvasMatrix)
                    {
                        canvasMatrix = m;
                        foreach (Target t in targets.Values)
                        {
                            if (t.IsPlant && t.Visible)
                                t.PlantView?.Follow(t.Anchor, ((PlantEntity)t.Entity).thePlantType);
                        }
                    }
                }

                for (int i = 0; i < dirty.Count; i++)
                {
                    Target t = dirty[i];
                    t.Queued = false;
                    if (t.Visible) Refresh(t);
                    else t.Hide();
                }
                dirty.Clear();
            }
        }

        private void Refresh(Target target)
        {
            if (target.IsPlant)
            {
                if (target.PlantView == null)
                    target.PlantView = RentPlantView();
                if (target.PlantView != null)
                {
                    PlantEntity p = (PlantEntity)target.Entity;
                    target.PlantView.Follow(target.Anchor, p.thePlantType);
                    int mode = board != null && board.showPlantHealth > 0
                        ? board.showPlantHealth
                        : (Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ? 2 : 0);
                    target.PlantView.UpdateText(mode, target.Health.Health, target.Health.MaxHealth);
                }
            }
            else
            {
                if (target.ZombieText == null)
                    target.ZombieText = RentZombieText(target);
                target.UpdateHealthText();
            }
        }

        private PlantHealthView RentPlantView()
        {
            if (plantPool.Count > 0)
                return plantPool.Pop();

            if (plantPrefab == null)
            {
                plantPrefab = Resources.Load<GameObject>("second/ui/battle/HealthHUD")?.GetComponent<PlantHealthView>();
            }
            if (plantPrefab == null) return null;

            if (uiParent == null)
            {
                Canvas root = board != null && board.inGameUI != null ? board.inGameUI.GetComponentInParent<Canvas>()?.rootCanvas : null;
                if (root != null)
                {
                    GameObject holder = new GameObject("UIParent", typeof(RectTransform), typeof(Canvas));
                    holder.layer = root.gameObject.layer;
                    holder.transform.SetParent(root.transform, false);
                    Canvas c = holder.GetComponent<Canvas>();
                    c.overrideSorting = true;
                    c.sortingLayerName = "up1";
                    c.sortingOrder = 50;
                    c.additionalShaderChannels = root.additionalShaderChannels;
                    uiParent = holder.transform;
                    canvasMatrix = uiParent.localToWorldMatrix;
                }
            }

            return UnityEngine.Object.Instantiate(plantPrefab, uiParent, false);
        }

        private TextMeshPro RentZombieText(Target target)
        {
            TextMeshPro tmp;
            if (zombiePool.Count > 0)
            {
                tmp = zombiePool.Pop();
            }
            else
            {
                GameObject go = new GameObject("health");
                tmp = go.AddComponent<TextMeshPro>();
                if (zombieFont == null)
                    zombieFont = Resources.Load<TMP_FontAsset>("fonts/fzjz Dynamic");
                if (zombieFont != null)
                    tmp.font = zombieFont;
                tmp.fontSize = 2.5f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.rectTransform.sizeDelta = new Vector2(5f, 1f);
                SortingGroup sg = go.AddComponent<SortingGroup>();
                sg.sortingLayerName = "up1";
                sg.sortingOrder = 100;
                sg.sortAtRoot = true;
            }

            tmp.transform.SetParent(target.Anchor, true);
            tmp.transform.position = target.Anchor.position + Vector3.up * 0.85f;
            return tmp;
        }

        internal void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (Target t in targets.Values)
            {
                t.Detach();
                t.Hide();
            }
            targets.Clear();
            dirty.Clear();
            if (uiParent != null)
            {
                uiParent.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(uiParent.gameObject);
                uiParent = null;
            }
        }
    }
}
