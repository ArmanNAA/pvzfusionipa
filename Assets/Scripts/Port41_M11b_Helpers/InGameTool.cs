using UnityEngine;
using UnityEngine.UI;

public class InGameTool : MonoBehaviour, IClickable
{
    public float fullCD = 15f;
    private float eventCooldown = -1f;
    public float CD;
    public bool isPickUp;
    public bool avaliable = true;
    public Image cdMask;
    public GameObject defaultParent;
    protected Mouse mouse;
    protected Collider2D col;
    protected Board board;
    protected float coolSpeed = 1f;

    protected GameObject defaultParentObject => defaultParent;
    private Vector3 defaultScale = Vector3.one;
    private Vector3 defaultAnchoredPos;
    private int defaultSiblingIndex = -1;
    private Vector3 defaultLocalPos;
    private Quaternion defaultRotation = Quaternion.identity;
    private bool originCaptured;

    public int Priority => 1;

    private void Awake() => EnsureOriginCaptured();

    protected void EnsureOriginCaptured()
    {
        if (originCaptured) return;
        originCaptured = true;
        if (defaultParent == null && transform.parent != null)
            defaultParent = transform.parent.gameObject;
        defaultScale = transform.localScale;
        defaultRotation = transform.localRotation;
        if (transform is RectTransform rt) defaultAnchoredPos = rt.anchoredPosition3D;
        else defaultLocalPos = transform.localPosition;
    }

    protected virtual void Start()
    {
        EnsureOriginCaptured();
        col = GetComponent<Collider2D>();
        board = Board.Instance;
        mouse = Mouse.Instance;
        UpdateCDMask();
    }

    private void Update() => OnUpdate();
    protected virtual void OnUpdate() => CDUpdate();
    protected virtual void CDUpdate() => UpdateCDTimer();
    protected void UpdateCDMask()
    {
        if (cdMask == null) return;
        float duration = ResolveCooldown(fullCD);
        cdMask.fillAmount = duration > 0f ? Mathf.Clamp01(CD / duration) : 0f;
    }

    protected virtual void UpdateCDTimer()
    {
        if (GameAPP.developerMode)
        {
            CD = 0f;
            avaliable = true;
        }
        else if (CD > 0f)
        {
            CD = Mathf.Max(0f, CD - Time.deltaTime * coolSpeed);
            if (CD <= 0f) avaliable = true;
        }
        UpdateCDMask();
    }

    public float ResolveCooldown(float normalSeconds) => eventCooldown >= 0f ? eventCooldown : normalSeconds;
    public virtual void SetEventCooldown(float seconds, float remaining) { eventCooldown = seconds; CD = remaining; avaliable = remaining <= 0f; UpdateCDMask(); }
    public virtual void PickUp()
    {
        EnsureOriginCaptured();
        isPickUp = true;
        if (col != null) col.enabled = false;
        Transform targetParent = GameAPP.canvasUp != null ? GameAPP.canvasUp.transform : (board != null ? board.transform : null);
        if (defaultParent != null && transform.parent == defaultParent.transform)
            defaultSiblingIndex = transform.GetSiblingIndex();
        if (targetParent != null)
        {
            transform.SetParent(targetParent);
            transform.SetAsLastSibling();
        }
    }
    public virtual void PutDown()
    {
        isPickUp = false;
        if (col != null) col.enabled = true;
        if (defaultParent != null)
        {
            transform.SetParent(defaultParent.transform, false);
            if (defaultSiblingIndex >= 0) transform.SetSiblingIndex(defaultSiblingIndex);
        }
        transform.localRotation = defaultRotation;
        transform.localScale = defaultScale;
        if (transform is RectTransform rt) rt.anchoredPosition3D = defaultAnchoredPos;
        else transform.localPosition = defaultLocalPos;
    }
    public virtual bool OnClick(Mouse m) { if (!avaliable) return false; Use(m); return true; }
    public virtual void Use(Mouse m)
    {
        CD = Mathf.Max(0f, ResolveCooldown(fullCD));
        avaliable = CD <= 0f;
        PutDown();
        UpdateCDMask();
    }

    private void OnMouseEnter()
    {
        if (mouse != null && mouse.theItemOnMouse == null)
        {
            CursorChange.SetClickCursor();
        }
    }

    private void OnMouseExit()
    {
        CursorChange.SetDefaultCursor();
    }
}


