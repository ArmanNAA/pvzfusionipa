using UnityEngine;
using UnityEngine.UI;

public class ShovelMgr : MonoBehaviour
{
	public bool isPickUp;

	public GameObject defaultParent;

	protected Mouse m;

	private BoxCollider2D hitbox;
	private Image cooldownMask;

	internal float CooldownDuration { get; private set; }
	internal float CooldownRemaining { get; private set; }

	private void Awake()
	{
		hitbox = GetComponent<BoxCollider2D>();
		if (TryGetComponent<Shovel>(out var authored))
			cooldownMask = authored.cdMask;
	}

	private void Start()
	{
		m = GameAPP.board != null ? GameAPP.board.GetComponent<Mouse>() : null;
	}

	public void PickUp()
	{
		isPickUp = true;
		if (hitbox != null) hitbox.enabled = false;
		base.transform.SetParent(GameAPP.canvasUp.transform);
	}

	public void PutDown()
	{
		isPickUp = false;
		if (hitbox != null) hitbox.enabled = CooldownRemaining <= 0f;
		base.transform.SetParent(defaultParent.transform, false);
		base.transform.localScale = Vector3.one;
		GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 0f);
	}

	private void OnMouseEnter()
	{
		if (CooldownRemaining <= 0f && m != null && !TouchSkillRouter.ModalOpen && m.theItemOnMouse == null)
		{
			CursorChange.SetClickCursor();
		}
	}

	private void OnMouseExit()
	{
		CursorChange.SetDefaultCursor();
	}

	internal void SetEventCooldown(float duration, float remaining)
	{
		CooldownDuration = duration;
		CooldownRemaining = remaining;
		RefreshCooldownPresentation();
	}

	private void RefreshCooldownPresentation()
	{
		if (hitbox != null)
			hitbox.enabled = !isPickUp && CooldownRemaining <= 0f;
		if (cooldownMask != null)
			cooldownMask.fillAmount = CooldownDuration > 0f ? CooldownRemaining / CooldownDuration : 0f;
	}

	private void Update()
	{
		if (CooldownRemaining > 0f)
		{
			CooldownRemaining = GameAPP.developerMode ? 0f : Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
			RefreshCooldownPresentation();
		}
		if (Input.GetKeyDown(KeyCode.Alpha1) && m != null && !TouchSkillRouter.ModalOpen
			&& GameAPP.theGameStatus == 0 && !isPickUp && CooldownRemaining <= 0f && m.theItemOnMouse == null)
		{
			m.theItemOnMouse = base.gameObject;
			GameAPP.PlaySound(21);
			PickUp();
		}
	}
}
