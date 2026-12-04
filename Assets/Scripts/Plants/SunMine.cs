using System.Collections;
using UnityEngine;

public class SunMine : PotatoMine
{
	private bool dying;

	protected override void Update()
	{
		base.Update();
		if (!dying && GameAPP.theGameStatus == 0)
		{
			ProducerUpdate();
		}
	}

	public override void ProducerUpdate()
	{
		thePlantProduceCountDown -= Time.deltaTime;
		if (!(thePlantProduceCountDown < 0f))
		{
			return;
		}
		thePlantProduceCountDown = thePlantProduceInterval;
		thePlantProduceCountDown += Random.Range(-2, 3);
		StartCoroutine(SunBright());
		Invoke(nameof(ProduceSun), 0.5f);
	}

	private IEnumerator SunBright()
	{
		var nextFrame = new WaitForFixedUpdate();
		for (float brightness = 1f; brightness < 4f; brightness += 0.1f)
		{
			SetBrightness(gameObject, brightness);
			yield return nextFrame;
		}
		for (float brightness = 4f; brightness > 1f; brightness -= 0.1f)
		{
			SetBrightness(gameObject, brightness);
			yield return nextFrame;
		}
		SetBrightness(gameObject, 1f);
	}

	protected virtual void ProduceSun()
	{
		GameAPP.PlaySound(Random.Range(3, 5), 0.3f);
		CreateCoin.Instance?.SetCoin(thePlantColumn, thePlantRow, 0, 0);
	}

	public override void Die(int reason = 0)
	{
		if (dying) return;
		dying = true;
		base.Die(reason);
		if (reason == (int)DieReason.ByFreeze || reason == (int)DieReason.Hid || reason == (int)DieReason.Wheel)
			return;

		var coins = CreateCoin.Instance;
		if (coins == null) return;
		coins.SetCoin(thePlantColumn, thePlantRow, 0, 0);
		coins.SetCoin(thePlantColumn, thePlantRow, 0, 0);
	}
}
