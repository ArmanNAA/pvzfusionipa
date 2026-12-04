using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Action card sharing the normal card visual slots and board input.</summary>
public class SpecialCard : CardUI, IPointerDownHandler
{
    public FunctionCardType theCardType;
    public Action onClicked;
    public Action<SpecialCard> onClickedThis;
    public float d;
    public bool cool;
    internal bool DeferCooldown { get; set; }

    private Slider cooldown;
    private GameObject mask;
    private int activePointer = int.MinValue;
    private int releasedPointer = int.MinValue;
    private int releasedFrame = -1;
    private int actionFrame = -1;
    private Vector2 pressPosition;
    private Graphic hitGraphic;
    private static Dictionary<FunctionCardType, SpecialCard> templates;

    public bool UsesCanvasPointer => hitGraphic != null && hitGraphic.raycastTarget && hitGraphic.canvas != null;
    public Slider CooldownSlider => cooldown;
    public GameObject CooldownMask => mask;

    protected override void Awake()
    {
        base.Awake();
        cooldown = GetComponentInChildren<Slider>(true);
        if (transform.childCount > 3) mask = transform.GetChild(3).gameObject;
        hitGraphic = GetComponent<Graphic>();
        if (hitGraphic == null) hitGraphic = GetComponentInChildren<Graphic>(true);
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            if (g != null && g != hitGraphic) g.raycastTarget = false;
        }
        if (hitGraphic != null) hitGraphic.raycastTarget = true;
    }

    protected override void Start() => CDUpdate();

    protected override void Update()
    {
        if (cool && GameAPP.theGameStatus != 1)
            CD = Mathf.MoveTowards(CD, Mathf.Max(fullCD, 0f), Time.deltaTime);
        CDUpdate();
    }

    protected override void CDUpdate()
    {
        float progress = !cool || fullCD <= 0f ? 1f : Mathf.Clamp01(CD / fullCD);
        bool enoughSun = theSeedCost <= 0 || Board.Instance == null || Board.Instance.theSun >= theSeedCost;
        isAvailable = progress >= 1f && enoughSun;
        if (cooldown != null) cooldown.value = 1f - progress;
        if (mask != null)
        {
            if (mask.TryGetComponent<Graphic>(out var visual)) visual.raycastTarget = false;
            mask.SetActive(!isAvailable);
        }
    }

    public override void ClickedEvent() => TryActivate();

    protected bool TryActivate()
    {
        if (!isActiveAndEnabled || !UIModalInput.CanReceive(this) || actionFrame == Time.frameCount)
            return false;
        if (theSeedCost > 0 && Board.Instance != null && Board.Instance.theSun < theSeedCost)
        {
            actionFrame = Time.frameCount;
            GameAPP.PlaySound(26);
            InGameText.EnsureToastHost()?.ShowText("阳光不足", 2f, -400f);
            return false;
        }
        if (cool && fullCD > 0f && CD < fullCD)
        {
            actionFrame = Time.frameCount;
            GameAPP.PlaySound(26);
            InGameText.EnsureToastHost()?.ShowText("冷却中", 2f, -400f);
            return false;
        }
        actionFrame = Time.frameCount;
        if (!DeferCooldown) StartCooldown();
        if (onClicked == null && onClickedThis == null)
            ExecuteBuiltinAction();
        onClicked?.Invoke();
        onClickedThis?.Invoke(this);
        return true;
    }

    private void ExecuteBuiltinAction()
    {
        switch (theCardType)
        {
            case FunctionCardType.Extract_single:
            case FunctionCardType.Extract_ten:
            {
                var uiMgr = InGameUIMgr.Instance;
                if (DrawCardManager.Instance == null || uiMgr == null || Board.Instance == null) return;
                int count = theCardType == FunctionCardType.Extract_ten ? 10 : 1;
                var pulled = DrawCardManager.Instance.Pull(count);
                // Remove from the back because the bank compacts its slots on removal.
                for (int i = uiMgr.cardOnBank.Length - 1; i >= 0; i--)
                {
                    var go = uiMgr.cardOnBank[i];
                    if (go != null && go.GetComponent<SpecialCard>() == null) uiMgr.RemoveCardFromBank(go);
                }
                Board.Instance.UseSun(theSeedCost);
                foreach (var type in pulled)
                {
                    var packet = uiMgr.CreateAndAddCard((int)type, shadow: true, quick: true, reuseExisting: false);
                    if (packet == null) continue;
                    packet.theSeedCost = 0;
                    packet.CD = packet.fullCD = 0f;
                    packet.useLimited = true;
                    packet.plantAction = _ => uiMgr.RemoveCardFromBank(packet.gameObject);
                }
                ParticleManager.Instance?.SetParticle(ParticleType.RandomCloud, (Vector2)transform.position, 11);
                GameAPP.PlaySound(125, 0.5f, 1f);
                break;
            }
            case FunctionCardType.BuyStep:
            {
                if (ChessManager.Instance == null) return;
                if (theSeedCost > 0) Board.Instance?.UseSun(theSeedCost);
                ChessManager.Instance.restMoveTimes++;
                ChessManager.Instance.UpdateText();
                GameAPP.PlaySound(125, 0.5f, 1f);
                break;
            }
            case FunctionCardType.PlayerExtractBuff:
            {
                var manager = PlayerShootingManager.Instance;
                if (manager == null || manager.player == null || manager.ShowBuff() == null) return;
                if (theSeedCost > 0) Board.Instance?.UseSun(theSeedCost);
                theSeedCost += Mathf.RoundToInt(200f * d);
                GameAPP.PlaySound(125, 0.5f, 1f);
                break;
            }
            case FunctionCardType.PlayerUpgrade:
            {
                var manager = PlayerShootingManager.Instance;
                if (manager == null || manager.player == null) return;
                if (theSeedCost > 0) Board.Instance?.UseSun(theSeedCost);
                manager.player.Upgrade();
                theSeedCost += 1000;
                if (theSeedCost > 30000) theSeedCost = 9999999;
                GameAPP.PlaySound(125, 0.5f, 1f);
                break;
            }
        }
    }

    internal void StartCooldown()
    {
        if (cool && fullCD > 0f) CD = 0f;
        CDUpdate();
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (!UIModalInput.CanReceive(this) || activePointer != int.MinValue
            || data.button != PointerEventData.InputButton.Left) return;
        activePointer = data.pointerId;
        pressPosition = data.position;
        releasedFrame = -1;
    }

    public override void OnPointerUp(PointerEventData data)
    {
        if (activePointer != data.pointerId) return;
        releasedFrame = Time.frameCount;
        releasedPointer = data.pointerId;
        activePointer = int.MinValue;
        if (RetinaPointerInput.CommitOnPointerUp(data, this, pressPosition))
            OnPointerClick(data);
    }

    public override void OnPointerClick(PointerEventData data)
    {
        if (releasedFrame != Time.frameCount || releasedPointer != data.pointerId
            || !RetinaPointerInput.IsTap(data, this, pressPosition))
            return;
        releasedFrame = -1;
        ClickedEvent();
    }

    private void OnDisable()
    {
        activePointer = int.MinValue;
        releasedFrame = -1;
    }

    public static SpecialCard GetCard(FunctionCardType functionCardType)
    {
        if (templates == null)
        {
            templates = new Dictionary<FunctionCardType, SpecialCard>();
            foreach (var asset in Resources.LoadAll<GameObject>("ui/cards/prefab/specialcard"))
            {
                if (!asset.TryGetComponent<SpecialCard>(out var card)) continue;
                var type = card.theCardType;
                if (type == FunctionCardType.Default && Enum.TryParse(asset.name, true, out FunctionCardType namedType))
                    type = namedType;
                if (type != FunctionCardType.Default) templates.TryAdd(type, card);
            }
        }
        if (!templates.TryGetValue(functionCardType, out var template)) return null;
        var instance = Instantiate(template);
        instance.theCardType = functionCardType;
        return instance;
    }
}
