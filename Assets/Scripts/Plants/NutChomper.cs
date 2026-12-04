using UnityEngine;

public class NutChomper : Chomper
{
	private Sprite backCrack1;

	private Sprite backCrack2;

	private Sprite headCrack1;

	private Sprite headCrack2;

	private Sprite originBack;

	private Sprite originHead;

	private SpriteRenderer back;

	private SpriteRenderer head;

	private bool cracked1;

	private bool cracked2;

	protected override void Start()
	{
		base.Start();
		ReplaceSprite();
	}

	protected override void Swallow()
	{
		base.Swallow();
		Recover(1000);
	}

	public override void Recover(int health)
	{
		base.Recover(health);
		ReplaceSprite();
	}

	public override void TakeDamage(int damage)
	{
		base.TakeDamage(damage);
		ReplaceSprite();
	}

	private void ReplaceSprite()
	{
		if (head == null || back == null) return;
		if (thePlantHealth > thePlantMaxHealth * 2 / 3)
		{
			head.sprite = originHead;
			back.sprite = originBack;
			cracked1 = false;
			cracked2 = false;
		}
		if (thePlantHealth > thePlantMaxHealth / 3 && thePlantHealth < thePlantMaxHealth * 2 / 3)
		{
			head.sprite = headCrack1 != null ? headCrack1 : originHead;
			back.sprite = backCrack1 != null ? backCrack1 : originBack;
			cracked2 = false;
			if (!cracked1)
			{
				ShowCrackEffect();
				cracked1 = true;
			}
		}
		if (thePlantHealth < thePlantMaxHealth / 3)
		{
			head.sprite = headCrack2 != null ? headCrack2 : originHead;
			back.sprite = backCrack2 != null ? backCrack2 : originBack;
			if (!cracked2)
			{
				ShowCrackEffect();
				cracked2 = true;
			}
		}
	}

	private void ShowCrackEffect()
	{
		var prefab = GameAPP.particlePrefab[13];
		if (board != null && prefab != null)
			Object.Instantiate(prefab, head.transform.position, Quaternion.identity, board.transform);
	}

	protected override void Awake()
	{
		base.Awake();
		back = transform.Find("Wallnut_body")?.GetComponent<SpriteRenderer>();
		head = transform.Find("head")?.GetComponent<SpriteRenderer>();
		if (back == null || head == null) return;

		originBack = back.sprite;
		originHead = head.sprite;
		backCrack1 = Resources.Load<Sprite>("plants/_mixer/nutchomper/cracked1_back");
		backCrack2 = Resources.Load<Sprite>("plants/_mixer/nutchomper/cracked2_back");
		headCrack1 = Resources.Load<Sprite>("plants/_mixer/nutchomper/cracked1_head");
		headCrack2 = Resources.Load<Sprite>("plants/_mixer/nutchomper/cracked2_head");
	}
}
