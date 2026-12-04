using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using NewPVZ.GameLevel;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NewPVZ
{
    [RequireComponent(typeof(Animator))]
    public sealed class LevelTrophy : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
    {
        private const float referenceHeight = 1000f;
        private const int recipeMenuDelay = 1;
        private static readonly int collectTrigger = Animator.StringToHash("collect");

        [SerializeField] private RectTransform origin;
        [SerializeField] private RectTransform motion;
        [SerializeField] private Image trophyImage;
        [HideInInspector] [SerializeField] private float collectProgress;

        private Board board;
        private RectTransform rect;
        private Animator animator;
        private CanvasGroup plantCardDetails;
        private Vector2 launchViewport;
        private Vector2 collectFrom;
        private Vector2 collectTo;
        private bool openingReward;
        private bool collected;
        private bool finished;

        private void Awake()
        {
            rect = transform as RectTransform;
            animator = GetComponent<Animator>();
        }

        internal void Initialize(Board owner, Vector3 center)
        {
            board = owner;
            if (owner != null && owner.boardCamera != null)
            {
                Vector3 vp = owner.boardCamera.WorldToViewportPoint(center);
                launchViewport = new Vector2(Mathf.Clamp(vp.x, 0.2f, 0.8f), Mathf.Clamp(vp.y, 0.2f, 0.8f));
            }
            else
            {
                launchViewport = new Vector2(0.5f, 0.5f);
            }

            if (origin != null)
            {
                origin.anchorMin = launchViewport;
                origin.anchorMax = launchViewport;
                origin.anchoredPosition = Vector2.zero;
            }
            UpdateLayout();
        }

        internal void ShowPlantCard(PlantType plant)
        {
            if (board == null || board.inGameUI == null || trophyImage == null) return;
            Card sampleCard = board.inGameUI.cardPrefab;
            if (sampleCard == null || sampleCard.background == null) return;
            if (EntityManager.Instance?.plantPreviews == null ||
                !EntityManager.Instance.plantPreviews.TryGetValue(plant, out Sprite sprite) ||
                sprite == null)
                return;

            trophyImage.sprite = sampleCard.background.sprite;
            trophyImage.type = sampleCard.background.type;
            trophyImage.preserveAspect = sampleCard.background.preserveAspect;
            trophyImage.rectTransform.sizeDelta = sampleCard.background.rectTransform.sizeDelta;

            GameObject details = new GameObject("PlantCardDetails", typeof(RectTransform), typeof(CanvasGroup));
            details.transform.SetParent(trophyImage.transform, false);
            details.layer = trophyImage.gameObject.layer;

            RectTransform drt = details.GetComponent<RectTransform>();
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = Vector2.one;
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;

            plantCardDetails = details.GetComponent<CanvasGroup>();
            plantCardDetails.blocksRaycasts = false;

            if (sampleCard.icon != null)
            {
                Image iconImg = Instantiate(sampleCard.icon, drt, false);
                iconImg.overrideSprite = sprite;
                iconImg.enabled = true;
            }
            if (sampleCard.costText != null &&
                EntityManager.Instance.plantDatas.TryGetValue(plant, out PlantDataAsset data) &&
                data != null)
            {
                TMPro.TextMeshProUGUI costTxt = Instantiate(sampleCard.costText, drt, false);
                costTxt.text = data.cost.ToString();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (board != null)
                UpdateLayout();
        }

        private void UpdateLayout()
        {
            if (rect == null || origin == null) return;
            float h = rect.rect.height;
            if (h <= 0f) return;
            float scale = h / referenceHeight;
            origin.localScale = new Vector3(scale, scale, 1f);
            collectTo = new Vector2((0.5f - launchViewport.x) * rect.rect.width / scale - 50f, (0.7f - launchViewport.y) * referenceHeight);
        }

        private void LateUpdate()
        {
            if (collected && motion != null)
                motion.anchoredPosition = Vector2.Lerp(collectFrom, collectTo, collectProgress);
            if (plantCardDetails != null)
                plantCardDetails.alpha = Mathf.Clamp01(1f - collectProgress * 2f);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (openingReward || collected || finished || board == null) return;
            if (GameAPP.UIManager != null && board.inGameUI != null && GameAPP.UIManager.Current != board.inGameUI)
                return;

            openingReward = true;
            PlayClickEffects();
            OpenReward().Forget();
        }

        private async UniTask OpenReward()
        {
            CancellationToken ct = this.GetCancellationTokenOnDestroy();
            if (PlotManager.Instance != null && board != null && board.levelData != null)
            {
                bool cancelled = await PlotManager.Instance.StartPlot(board.levelData, true, ct).SuppressCancellationThrow();
                if (cancelled || board == null || board.boardStatus != BoardStatus.Victory || finished)
                {
                    openingReward = false;
                    return;
                }
            }

            DaytimeProgress.Reward reward = GameAPP.levelManager?.GetVictoryReward(board.levelData);
            if (reward != null)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(recipeMenuDelay), true, PlayerLoopTiming.Update, ct).SuppressCancellationThrow();
                if (board == null || board.boardStatus != BoardStatus.Victory || finished)
                {
                    openingReward = false;
                    return;
                }
                GameAPP.levelManager?.ShowReward(reward, PlayCollection);
            }
            else
            {
                PlayCollection();
            }
        }

        private void PlayClickEffects()
        {
            GameAPP.audioManager?.PlaySound(SoundType.Diamond, 0.5f);
            if (board == null || board.boardCamera == null || GridManager.Instance == null || trophyImage == null)
                return;

            Canvas c = trophyImage.canvas?.rootCanvas;
            if (c == null) return;
            Camera uiCam = (c.renderMode != RenderMode.ScreenSpaceOverlay && c.worldCamera != null) ? c.worldCamera : board.boardCamera;

            Rect r = trophyImage.rectTransform.rect;
            Vector3 localCenter = new Vector3(r.x + r.width * 0.5f, r.y + r.height * 0.5f, 0f);
            Vector3 worldUi = trophyImage.rectTransform.TransformPoint(localCenter);
            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, worldUi);
            Ray ray = board.boardCamera.ScreenPointToRay(screenPos);
            Plane p = new Plane(Vector3.forward, GridManager.Instance.gridStart);
            if (p.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                int row = GridManager.Instance.GetRowFromY(hit.y);
                ParticleManager.Instance?.CreateParticle(board, ParticleType.PrizeSplat, row, hit);
            }
        }

        private void PlayCollection()
        {
            if (collected || finished) return;
            collected = true;
            if (motion != null)
                collectFrom = motion.anchoredPosition;

            GameAPP.audioManager?.StopMusic();
            GameAPP.audioManager?.PlaySound(SoundType.WinMusic, 0.5f);

            if (animator != null)
                animator.SetTrigger(collectTrigger);
        }

        public void AnimLightFill()
        {
            if (!finished)
                GameAPP.audioManager?.PlaySound(SoundType.LightFill, 0.5f);
        }

        public void AnimFinishCollection()
        {
            if (finished) return;
            finished = true;
            gameObject.SetActive(false);
            GameAPP.levelManager?.CompleteVictory(board);
        }
    }
}
