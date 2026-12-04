using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NewPVZ.Game.BoardInput;

namespace NewPVZ
{
    public class Card : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        [Header("预制体时引用")]
        public Image background;
        public Image icon;
        public TextMeshProUGUI costText;
        public Image cdMask;
        public Image interactMask;

        [Header("运行时引用")]
        public InGameUI inGameUI;
        public Transform parentInSeedChooser;
        public Board board;

        [Header("冷却")]
        public float CD;
        public float maxCD = 7.5f;
        public float coolSpeed = 1f;

        [Header("数据")]
        public PlantType thePlantType;
        public ZombieType theZombieType;
        public int cost;

        [Header("状态")]
        public CardStatus theStatus;
        public bool selected;
        public bool zombieCard;

        private void Start()
        {
            RefreshIcon();
        }

        public bool CanPick()
        {
            if (board == null || board.theStatus != BoardStatus.InGame || selected) return false;
            return theStatus == CardStatus.OnConveyor ||
                (theStatus == CardStatus.InSeedBank && CD <= 0f && board.theSun >= cost);
        }

        public void CDUpdate(float dt)
        {
            OnUpdate(dt);
        }

        public void OnUpdate(float dt)
        {
            if (CD > 0f && board != null && board.theStatus == BoardStatus.InGame)
                CD = Mathf.Max(0f, CD - dt * Mathf.Max(0f, coolSpeed));

            if (cdMask != null)
                cdMask.fillAmount = maxCD > 0f && theStatus == CardStatus.InSeedBank ? Mathf.Clamp01(CD / maxCD) : 0f;

            RefreshDisplay();
        }

        public void RefreshCostAndCD()
        {
            if (theStatus == CardStatus.OnConveyor)
            {
                cost = 0;
                CD = 0f;
                maxCD = 0f;
                if (costText != null) costText.text = string.Empty;
                return;
            }

            if (EntityManager.Instance == null) return;
            if (zombieCard)
            {
                if (EntityManager.Instance.zombieDatas.TryGetValue(theZombieType, out ZombieDataAsset zd) && zd != null)
                {
                    cost = 50;
                    maxCD = 7.5f;
                }
            }
            else if (EntityManager.Instance.plantDatas.TryGetValue(thePlantType, out PlantDataAsset pd) && pd != null)
            {
                cost = pd.cost;
                maxCD = pd.cd;
            }
            if (costText != null)
                costText.text = cost.ToString();
        }

        public void RefreshDisplay()
        {
            RefreshIcon();
            bool available = board == null || !board.ShowCardAvailability || CanPick();
            if (interactMask != null)
                interactMask.gameObject.SetActive(!available || selected);
        }

        public void RefreshIcon()
        {
            if (icon == null || EntityManager.Instance == null) return;
            Sprite sprite = null;
            if (zombieCard)
                EntityManager.Instance.zombiePreviews.TryGetValue(theZombieType, out sprite);
            else
                EntityManager.Instance.plantPreviews.TryGetValue(thePlantType, out sprite);

            if (sprite != null)
            {
                icon.sprite = sprite;
                icon.overrideSprite = sprite;
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
                icon.enabled = true;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null)
                InputManager.RecordPointerPosition(eventData.position);

            if (theStatus == CardStatus.InSeedChooser)
            {
                if (inGameUI != null && inGameUI.MoveCardToSeedBank(this))
                    GameAPP.audioManager?.PlaySound(SoundType.Tap, 0.5f);
                return;
            }

            if (board == null || board.theStatus == BoardStatus.Selecting)
            {
                if (theStatus == CardStatus.InSeedBank && inGameUI != null && inGameUI.MoveCardToSeedChooser(this))
                    GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
                return;
            }

            if (board.boardInput == null) return;
            if (board.boardInput.IsMultiTouchBlocked)
            {
                board.boardInput.ChangeInputType(InputType.None);
                return;
            }

            bool isCurrentlySelected =
                (board.boardInput.inputItem is Input_Planting ip && ip.theCardOnMouse == this) ||
                (board.boardInput.inputItem is Input_Planting_zombie ipz && ipz.theCardOnMouse == this);

            if (isCurrentlySelected)
            {
                board.boardInput.ChangeInputType(InputType.None);
                GameAPP.audioManager?.PlaySound(SoundType.Tap2, 0.5f);
                return;
            }

            InputType targetType = zombieCard ? InputType.Planting_zombie : InputType.Planting;
            if (board.boardInput.ChangeInputType(targetType, this) && eventData != null && eventData.pointerId >= 0)
                board.boardInput.ArmTouchDrag(eventData.pointerId, eventData.position);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Click);
            if (inGameUI != null)
                inGameUI.ShowCardFusions(this);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            GameAPP.cursorManager?.SetCursor(CursorType.Default);
            if (inGameUI != null)
                inGameUI.ClearFusionCardHover(this, eventData);
        }

        private void OnDisable()
        {
            if (inGameUI != null)
                inGameUI.ClearFusionCardHover(this, null);
        }
    }
}
