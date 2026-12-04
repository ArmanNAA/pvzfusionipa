using UnityEngine;
using UnityEngine.Rendering;

namespace WalnutTetris
{
    public sealed class WalnutTetrisBlock : MonoBehaviour
    {
        private WalnutTetrisController owner;
        private SortingGroup group;
        private Vector3 axisOffset;
        private Vector3 fallStart;
        private Vector3 fallTarget;
        private float fallAge;
        private float fallDuration;
        private Animator[] animators;
        private bool[] animatorEnabled;
        private bool paused;
        private bool frozen;

        public Plant Plant { get; private set; }
        public WalnutTetrisNut Nut { get; private set; }
        public bool IsAnimating => fallDuration > 0f && fallAge < fallDuration;

        public void Initialize(WalnutTetrisController controller, Plant plant, WalnutTetrisNut nut)
        {
            owner = controller;
            Plant = plant;
            Nut = nut;

            group = gameObject.GetComponent<SortingGroup>();
            if (group == null) group = gameObject.AddComponent<SortingGroup>();
            group.sortingLayerName = "plant0";
            group.sortingOrder = WalnutTetrisConfig.plantSortOrder;

            if (owner != null)
            {
                Vector2 cellSize = owner.CellSize;
                owner.CreateRectangle(transform, Vector2.zero, cellSize, WalnutTetrisConfig.CellFillColor, -2);
                owner.CreateBorder(transform, Vector2.zero, cellSize, WalnutTetrisConfig.CellBorderColor, WalnutTetrisConfig.cellBorderWidth, -1);
            }

            if (plant != null)
            {
                animators = plant.GetComponentsInChildren<Animator>(true);
                animatorEnabled = new bool[animators.Length];
                for (int i = 0; i < animators.Length; i++)
                {
                    if (animators[i] == null) continue;
                    animatorEnabled[i] = animators[i].enabled;
                    animators[i].updateMode = AnimatorUpdateMode.Normal;
                    animators[i].keepAnimatorStateOnDisable = true;
                }

                // Measure visual bounds relative to plant transform to center nut inside cell
                var renderers = plant.GetComponentsInChildren<Renderer>(true);
                bool hasBounds = false;
                Bounds b = default;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null || !renderers[i].enabled) continue;
                    if (!hasBounds)
                    {
                        b = renderers[i].bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        b.Encapsulate(renderers[i].bounds);
                    }
                }
                axisOffset = hasBounds
                    ? plant.transform.position - b.center
                    : new Vector3(0f, -WalnutTetrisConfig.fallbackAxisOffset, 0f);

                plant.transform.SetParent(transform, false);
                plant.transform.localPosition = axisOffset;
                SortingGroup pg = plant.GetComponent<SortingGroup>();
                if (pg != null)
                {
                    pg.sortingLayerName = "plant0";
                    pg.sortingOrder = WalnutTetrisConfig.plantSortOrder;
                    pg.sortAtRoot = true;
                }
            }

            SetCell(nut != null ? nut.Cell : Vector2Int.zero, false);
        }

        public void SetCell(Vector2Int cell, bool animate = false)
        {
            if (owner == null) return;
            Vector3 target = owner.GetCellCenter(cell);
            if (!animate || Vector3.Distance(transform.position, target) < 0.001f)
            {
                transform.position = target;
                fallDuration = 0f;
                fallAge = 0f;
                return;
            }

            fallStart = transform.position;
            fallTarget = target;
            fallAge = 0f;
            float dist = Mathf.Abs(target.y - fallStart.y) / Mathf.Max(0.1f, owner.CellSize.y);
            fallDuration = Mathf.Clamp(
                WalnutTetrisConfig.fallAnimationBase + dist * WalnutTetrisConfig.fallAnimationDistanceFactor,
                WalnutTetrisConfig.fallAnimationMin,
                WalnutTetrisConfig.fallAnimationMax);
        }

        private void Update()
        {
            if (fallDuration > 0f && fallAge < fallDuration)
            {
                fallAge += Time.deltaTime;
                float t = Mathf.Clamp01(fallAge / fallDuration);
                float eased = 1f - Mathf.Pow(1f - t, WalnutTetrisConfig.fallAnimationPower);
                transform.position = Vector3.Lerp(fallStart, fallTarget, eased);
                if (t >= 1f)
                {
                    fallDuration = 0f;
                    transform.position = fallTarget;
                }
            }

            bool shouldPause = Time.timeScale <= 0f || GameAPP.theGameStatus != 0;
            if (shouldPause != paused)
            {
                paused = shouldPause;
                RefreshAnimatorState();
            }
        }

        private void LateUpdate()
        {
            bool nowFrozen = Nut != null && Nut.IsFrozen;
            if (nowFrozen != frozen)
            {
                frozen = nowFrozen;
                RefreshAnimatorState();
                if (Plant != null)
                {
                    var srs = Plant.GetComponentsInChildren<SpriteRenderer>(true);
                    Color tint = frozen ? new Color(0.55f, 0.85f, 1f, 1f) : Color.white;
                    for (int i = 0; i < srs.Length; i++)
                    {
                        if (srs[i] != null) srs[i].color = tint;
                    }
                }
            }
        }

        private void RefreshAnimatorState()
        {
            if (animators == null) return;
            bool disable = paused || frozen;
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] != null)
                    animators[i].enabled = !disable && animatorEnabled[i];
            }
        }

        public void Freeze()
        {
            frozen = true;
            RefreshAnimatorState();
        }

        public void Clear(bool withEffect = true)
        {
            if (withEffect)
                ParticleManager.Instance?.SetParticle((int)WalnutTetrisConfig.clearParticle, transform.position, 0);
            if (Plant != null)
            {
                Plant.Die(DieReason.BySelf);
                Plant = null;
            }
            Destroy(gameObject);
        }
    }
}
