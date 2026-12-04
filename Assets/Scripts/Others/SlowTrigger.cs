using UnityEngine;

public class SlowTrigger : UIButton
{
    public bool clicked;
    public bool follow;
    public float clickedTimer;
    public float coolTimer;
    public RectTransform maskValue;
    private readonly float maxCoolTime = 15f;
    private Collider2D col;
    private Animator anim;

	public static SlowTrigger Instance;

    private void Awake()
    {
        Instance = this;
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
    }

    private void AnimHit()
    {
        Vector3 pos = transform.position;
        int mask = LayerMask.GetMask("Zombie");
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 1.8f, mask);
        foreach (var hit in hits)
        {
            if (hit != null && hit.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
            {
                z.SetCold(4f);
            }
        }
        if (Board.Instance != null)
            CreateParticle.SetParticle(24, pos, 2);
        GameAPP.PlaySound(67);
        if (maskValue != null) maskValue.anchoredPosition = new Vector2(maskValue.anchoredPosition.x, 0f);
        if (col != null) col.enabled = true;
    }

    private void Clicking()
    {
        coolTimer = Mathf.Min(maxCoolTime, coolTimer + Time.deltaTime);
        if (maskValue != null)
        {
            float ratio = 1f - Mathf.Clamp01(coolTimer / Mathf.Max(0.01f, maxCoolTime));
            maskValue.anchoredPosition = new Vector2(maskValue.anchoredPosition.x, -ratio * 80f);
        }
        if (coolTimer >= maxCoolTime)
        {
            if (col != null) col.enabled = true;
            CursorChange.SetDefaultCursor();
        }
    }

    protected override void OnMouseUp()
    {
        base.OnMouseUp();
        if (rectTransform != null) rectTransform.anchoredPosition = originPosition;
        clicked = false;
        follow = false;
    }

    protected override void OnMouseUpAsButton()
    {
        base.OnMouseUpAsButton();
        TriggerSlow();
    }

    private void TriggerSlow()
    {
        if (GameAPP.theGameStatus != 0) return;
        bool slow = !Mathf.Approximately(Time.timeScale, 0.2f);
        clicked = slow;
        Time.timeScale = slow ? 0.2f : (GameAPP.gameSpeed > 0f ? GameAPP.gameSpeed : 1f);
        if (col != null) col.enabled = true;
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0)
        {
            if (clicked && Time.timeScale > 0f && Mathf.Approximately(Time.timeScale, 0.2f))
                Time.timeScale = GameAPP.gameSpeed > 0f ? GameAPP.gameSpeed : 1f;
            clicked = false;
            return;
        }
        Clicking();
    }
}
