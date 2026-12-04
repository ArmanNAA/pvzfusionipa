using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class Tanglekelp : Plant
{
    private SpriteRenderer main;
    private int grabSort;

	protected Zombie TargetZombie;

	private Collider2D[] colliders;
    private bool grabCommitted;
    private bool grabStarted;
    private bool retiring;
    private Zombie heldTarget;
    private Collider2D heldCollider;
    private float heldOriginSpeed;

	private Vector2 range = new Vector2(2f, 2f);

	private float existTime;

	private readonly float floatStrength = 0.05f;

	private readonly float frequency = 1.2f;

	protected GameObject grab;

    protected override void Awake()
    {
        base.Awake();
        Transform g = transform.Find("Grab");
        if (g != null)
        {
            grab = g.gameObject;
            if (grab.TryGetComponent<SortingGroup>(out var sg)) sg.sortAtRoot = true;
            if (g.childCount > 1 && g.GetChild(1).TryGetComponent<SpriteMask>(out var mask))
                mask.isCustomRangeActive = true;
        }
    }

	protected override void Update()
	{
		base.Update();
		PostionUpdate();
	}

	private void PostionUpdate()
	{
		existTime += Time.deltaTime;
		float num = Mathf.Sin(existTime * frequency) * floatStrength;
		base.transform.position = startPos + Vector3.up * num;
	}

	protected override void FixedUpdate()
	{
		base.FixedUpdate();
        GrabUpdate();
    }


	protected virtual void Grab()
	{
		if (grabStarted || retiring || !grabCommitted && TargetZombie == null) return;
		grabStarted = true;
		Zombie target = TargetZombie;
		if (!CanGrabTarget(target) || grab == null || grab.transform.childCount == 0)
		{
			Die();
			return;
		}

		Vector2 position = GrabPosition(target);
		GameAPP.PlaySound(71);
		bool largeSplash = target.theZombieType == 14 || target.theZombieType == 200;
		SetWaterSplat(position + Vector2.down * (largeSplash ? 0.3f : 0.1f), Vector2.one * (largeSplash ? 1f : 0.27f));
		StartCoroutine(MoveObject(grab.transform.GetChild(0).gameObject, isZombie: false));
		StartCoroutine(MoveObject(target.gameObject, isZombie: true));
	}

	private void SetLayer()
	{
		string layer = $"zombie{thePlantRow}";
		foreach (Transform item in grab.transform.GetChild(0))
		{
			if (!item.TryGetComponent<SpriteRenderer>(out var sprite)) continue;
			sprite.sortingLayerName = layer;
			sprite.sortingOrder += TargetZombie.baseLayer + 29 - baseLayer;
		}
		if (grab.transform.childCount > 1 && grab.transform.GetChild(1).TryGetComponent<SpriteMask>(out var mask))
		{
			int layerId = SortingLayer.NameToID(layer);
			mask.frontSortingOrder = TargetZombie.baseLayer + 40;
			mask.frontSortingLayerID = layerId;
			mask.backSortingOrder = TargetZombie.baseLayer;
			mask.backSortingLayerID = layerId;
		}
	}

	public override void Die(int reason = 0)
	{
		if (retiring) return;
		retiring = true;
		Zombie target = TargetZombie;
		if (CanGrabTarget(target))
		{
			Vector2 position = GrabPosition(target);
			bool largeSplash = target.theZombieType == 14 || target.theZombieType == 200;
			SetWaterSplat(position + Vector2.up * (largeSplash ? -0.2f : 0.2f), Vector2.one * (largeSplash ? 1f : 0.27f));
			FinishDrag(target);
		}
		base.Die(reason);
	}

	protected virtual IEnumerator MoveObject(GameObject obj, bool isZombie)
	{
		Zombie target = isZombie && obj != null ? obj.GetComponent<Zombie>() : null;
		float time = 0f;
		while (time < 0.5f)
		{
			if (retiring || (isZombie && !CanGrabTarget(target))) yield break;
			if (obj != null)
				obj.transform.position += Vector3.down * Time.deltaTime;
			time += Time.deltaTime;
			yield return null;
		}
		if (retiring) yield break;
		if (isZombie)
		{
			if (CanGrabTarget(target)) FinishDrag(target);
			yield break;
		}
		GameAPP.PlaySound(71);
		Vector2 position = shadow != null ? shadow.transform.position : transform.position;
		SetWaterSplat(position + Vector2.down * 0.2f, new Vector2(0.4f, 0.4f));
		Die();
	}

	protected GameObject SetWaterSplat(Vector2 position, Vector2 scale)
	{
		if (board == null) return null;
		GameObject prefab = GameAPP.particlePrefab?[206];
		if (prefab == null) prefab = Resources.Load<GameObject>("particle/anim/water/WaterSplashPrefab");
		GameObject splash = null;
		if (prefab != null)
		{
			splash = Instantiate(prefab, position, Quaternion.identity, board.transform);
			SetParticleLayer(splash);
			splash.transform.localScale = scale;
		}
		GameObject spray = GameAPP.particlePrefab?[32];
		if (spray != null) Instantiate(spray, position, Quaternion.identity, board.transform);
		return splash;
	}

	private void SetParticleLayer(GameObject particle)
	{
		foreach (Transform item in particle.transform)
		{
			if (item.TryGetComponent<SpriteRenderer>(out var sprite))
				sprite.sortingLayerName = $"particle{thePlantRow}";
		}
	}

	private void OnDrawGizmosSelected()
	{
		Gizmos.color = Color.red;
		Gizmos.DrawWireCube(shadow != null ? shadow.transform.position : transform.position, range);
		colliders = Physics2D.OverlapBoxAll(startPos, range, 0f);
		Collider2D[] array = colliders;
		foreach (Collider2D obj in array)
		{
			Gizmos.color = Color.green;
			Gizmos.DrawSphere(obj.bounds.center, 0.1f);
		}
	}

    private void FinishDrag(Zombie target)
    {
        target.Die(2);
        AdvantureMission.TryAddCount(AdvantureLevel.Pool4);
    }

    private bool CanGrabTarget(Zombie target)
    {
        return target != null && board != null && target.board == board && target.theStatus != 1 &&
            !target.isMindControlled && target.gameObject.activeInHierarchy;
    }

    private static Vector2 GrabPosition(Zombie target)
    {
        return target.shadow != null ? target.shadow.transform.position : target.transform.position;
    }

    private void OnDestroy()
    {
        if (heldTarget == null || heldTarget.theStatus == 1) return;
        if (heldTarget.theOriginSpeed == 0f) heldTarget.theOriginSpeed = heldOriginSpeed;
        if (heldCollider != null) heldCollider.enabled = true;
    }

    public virtual void Crashed(int level = 0, int soundID = 0, Zombie zombie = null)
    {
        if (TravelRoguePlant.HasCrushProtection(this)) return;
        base.Crashed();
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (CanGrabTarget(TargetZombie))
            FinishDrag(TargetZombie);
    }

    protected virtual void GrabPrepare()
    {
        if (grab == null || TargetZombie == null) return;
        if (grab.TryGetComponent<SortingGroup>(out var sg))
        {
            sg.sortingLayerName = $"zombie{thePlantRow}";
            sg.sortingOrder = TargetZombie.baseLayer + 29;
            grabSort = sg.sortingOrder;
        }
    }

    protected virtual void GrabUpdate()
    {
		if (grabCommitted || TargetZombie != null || board == null || GameAPP.theGameStatus != 0 ||
			shadow == null || grab == null || grab.transform.childCount == 0 || anim == null) return;

		colliders = Physics2D.OverlapBoxAll(shadow.transform.position, range, 0f);
		foreach (Collider2D contact in colliders)
		{
			if (contact == null || !contact.TryGetComponent<Zombie>(out var zombie) || !CanGrabTarget(zombie) ||
				zombie.theZombieRow != thePlantRow || board.GetBoxType(zombie.Column, thePlantRow) != BoxType.Water ||
				TypeMgr.IsGargantuar(zombie.theZombieType) || TypeMgr.IsBossZombie(zombie.theZombieType)) continue;

			TargetZombie = zombie;
			heldTarget = zombie;
			grabCommitted = true;
			heldOriginSpeed = zombie.theOriginSpeed;
			zombie.theOriginSpeed = 0f;
			heldCollider = contact;
			heldCollider.enabled = false;
			anim.SetTrigger("grab");
			SetLayer();
			GrabPrepare();
			Vector2 position = GrabPosition(zombie);
			grab.transform.position = position + new Vector2(-0.75f, 0.25f);
			GameAPP.PlaySound(62);
			if (zombie.theZombieType != 14)
				SetWaterSplat(position + Vector2.down * 0.2f, new Vector2(0.27f, 0.27f));
			GameAPP.PlaySound(71);
			break;
		}
    }

    protected void ReleaseGrab()
    {
        if (CanGrabTarget(heldTarget) && !heldTarget.beforeDying)
        {
            if (heldCollider != null) heldCollider.enabled = true;
            heldTarget.theOriginSpeed = heldOriginSpeed;
        }
        heldTarget = null;
        heldCollider = null;
        TargetZombie = null;
        grabCommitted = false;
        grabStarted = false;
    }

    protected virtual IEnumerator Moving()
    {
        Zombie target = TargetZombie;
        if (!CanGrabTarget(target)) yield break;
        if (target.TryGetComponent<SortingGroup>(out var zsg))
        {
            zsg.sortingLayerName = $"zombie{thePlantRow}";
            zsg.sortingOrder = target.baseLayer + 10;
        }
        float elapsed = 0f;
        Vector3 zStart = target.transform.position;
        Transform grabChild = grab != null && grab.transform.childCount > 0 ? grab.transform.GetChild(0) : null;
        Vector3 gStart = grabChild != null ? grabChild.position : transform.position;
        while (elapsed < 0.7f && !retiring && CanGrabTarget(target))
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / 0.7f);
            target.transform.position = Vector3.Lerp(zStart, zStart + Vector3.down * 1.4f, t);
            if (grabChild != null)
                grabChild.position = Vector3.Lerp(gStart, gStart + Vector3.down * 1.4f, t);
            yield return new WaitForFixedUpdate();
        }
        if (retiring) yield break;
        if (CanGrabTarget(target)) FinishDrag(target);
        Die();
    }
}
