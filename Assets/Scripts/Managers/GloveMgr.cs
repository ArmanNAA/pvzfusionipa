using UnityEngine;

public class GloveMgr : MonoBehaviour
{
	public bool isPickUp;

	public GameObject defaultParent;

	private float fullCD = 10f;

	private float? eventCooldown;

	public float CD;

	public bool avaliable = true;

	public bool isZombie;

	private float coolSpeed = 1f;

	private RectTransform r;

	protected Mouse m;

	internal float CooldownDuration => eventCooldown ?? fullCD;

	// Legacy inputs and prefabs store elapsed time in CD.
	internal float CooldownRemaining => Mathf.Max(0f, CooldownDuration - CD);

	private void Start()
	{
		r = transform.childCount > 0 ? transform.GetChild(0) as RectTransform : null;
		m = GameAPP.board != null ? GameAPP.board.GetComponent<Mouse>() : null;
		if (GameAPP.theBoardType == 1)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 15:
			case 17:
				fullCD = 3f;
				break;
			case 39:
				fullCD = 20f;
				break;
			case 38:
				fullCD = 1.5f;
				break;
			}
		}
		else if (GameAPP.theBoardType == 10 && AdvantureConfig.data?._talents != null)
		{
			var talents = AdvantureConfig.data._talents;
			if (talents.Contains((TalentType)12)) coolSpeed += 0.1f;
			if (talents.Contains((TalentType)27)) coolSpeed += 0.1f;
			if (talents.Contains((TalentType)28)) coolSpeed += 0.2f;
		}
		SwitchStatus();
	}

	public void SwitchStatus()
	{
		if (TryGetComponent<Glove>(out var g))
		{
			g.isZombie = isZombie;
			g.SwitchStatus();
			if (TryGetComponent<UnityEngine.UI.Image>(out var img))
			{
				var sprite = isZombie ? g.zombieGlove : g.plantGlove;
				if (sprite != null) img.sprite = sprite;
			}
		}
	}

	internal void SetFullCooldown(float duration)
	{
		fullCD = Mathf.Max(0f, duration);
		eventCooldown = null;
	}

	public void PickUp()
	{
		isPickUp = true;
		GetComponent<BoxCollider2D>().enabled = false;
		base.transform.SetParent(GameAPP.canvasUp.transform);
	}

	public void PutDown()
	{
		isPickUp = false;
		GetComponent<BoxCollider2D>().enabled = true;
		base.transform.SetParent(defaultParent.transform, false);
		base.transform.localScale = Vector3.one;
		GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 0f);
	}

	private void OnMouseEnter()
	{
		if (m != null && !TouchSkillRouter.ModalOpen && m.theItemOnMouse == null)
		{
			CursorChange.SetClickCursor();
		}
	}

	private void OnMouseExit()
	{
		CursorChange.SetDefaultCursor();
	}

	private void Update()
	{
		CDUpdate();
		if (Input.GetKeyDown(KeyCode.Alpha2) && m != null && !TouchSkillRouter.ModalOpen
			&& GameAPP.theGameStatus == 0 && !isPickUp && avaliable && m.theItemOnMouse == null)
		{
			m.theItemOnMouse = base.gameObject;
			GameAPP.PlaySound(19);
			PickUp();
		}
	}

	internal void StartCooldown(float seconds)
	{
		CD = CooldownDuration - seconds;
		RefreshCooldownPresentation();
	}

	internal void SetEventCooldown(float duration, float remaining)
	{
		eventCooldown = duration;
		StartCooldown(remaining);
	}

	private void CDUpdate()
	{
		float duration = CooldownDuration;
		if (GameAPP.developerMode)
		{
			CD = duration;
		}
		else if (CD < duration)
		{
			float step = Time.deltaTime * coolSpeed;
			if (Lawnf.TravelAdvanced(1003)) step += Time.deltaTime;
			CD = Mathf.Min(duration, CD + step);
		}
		RefreshCooldownPresentation();
	}

	private void RefreshCooldownPresentation()
	{
		avaliable = CooldownRemaining <= 0f;
		if (r != null)
		{
			float duration = CooldownDuration;
			float fraction = duration > 0f ? Mathf.Clamp01(CD / duration) : 1f;
			r.anchoredPosition = new Vector2(0f, 75f * fraction);
		}
	}
}
