using System;
using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

[DefaultExecutionOrder(100)]
internal sealed class LongDoomNutTrap : MonoBehaviour
{
	private struct VisualPose
	{
		public Transform node;
		public Vector3 position;
		public Vector3 scale;
		public Quaternion rotation;
	}

	private const float SettleDuration = 0.28f;

	private LongDoomCaltrop owner;
	private BigWallNut ball;
	private float animatorSpeed;
	private bool rootMotion;
	private Vector3 anchor;
	private LongDoomSmoke smoke;
	private float motionTime;
	private Vector3 entry;
	private float roundTime;
	private float sink;
	private readonly List<VisualPose> visualPoses = new List<VisualPose>();
	private readonly Dictionary<Zombie, double> nextHits = new Dictionary<Zombie, double>();
	private long recoilPercentRemainder;

	internal Vector3 Anchor => anchor;

	internal bool Held =>
		owner != null && owner.thePlantHealth > 0 && owner.gameObject.activeInHierarchy &&
		ball != null && ball.thePlantHealth > 0 && ball.gameObject.activeInHierarchy;

	internal float Footprint
	{
		get
		{
			if (ball == null) return 0.65f;
			Collider2D col = ball.GetComponent<Collider2D>();
			return col != null ? Mathf.Max(0.65f, col.bounds.size.x) : 0.65f;
		}
	}

	internal int StorageCost => LongDoomCaltrop.StorageCost(ball);

	internal bool FitsGrowth(int stacks)
	{
		return ball is not BigDoomNutBall doomBall || doomBall.TrappedGrowthStacks <= stacks;
	}

	internal void Initialize(LongDoomCaltrop source, BigWallNut roller, Vector3 stop, bool restored)
	{
		owner = source;
		ball = roller;
		if (ball == null) return;

		if (ball is BigDoomNutBall doomBall)
		{
			doomBall.doomSpikeWeakened = true;
			doomBall.doomCaltropTrap = this;
		}
		else
		{
			LongDoomCaltrop.MarkDoomSpikeWeakened(ball, true);
		}

		entry = ball.transform.position;
		anchor = stop;
		if (restored)
			motionTime = SettleDuration;

		Animator anim = ball.GetComponent<Animator>();
		if (anim != null)
		{
			roundTime = anim.GetCurrentAnimatorStateInfo(0).normalizedTime;
			anim.Play("Round", 0, roundTime);
			anim.Update(0f);
			animatorSpeed = anim.speed;
			rootMotion = anim.applyRootMotion;
			anim.speed = 0f;
			anim.applyRootMotion = false;
		}

		CacheVisuals();

		Transform shadowTr = ball.shadow != null ? ball.shadow.transform : ball.transform;
		smoke = LongDoomSmoke.Attach(ball.transform, shadowTr, 0.35f);
		Bounds bounds = new Bounds(shadowTr.position, Vector3.zero);
		Renderer[] renderers = ball.GetComponentsInChildren<Renderer>(false);
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer r = renderers[i];
			if (r != null && r.enabled && r.gameObject.activeInHierarchy && r.name != "Shadow")
				bounds.Encapsulate(r.bounds);
		}

		if (smoke != null)
		{
			smoke.WorldHeight = Mathf.Max(0.15f, bounds.min.y + bounds.size.y * 0.57f - shadowTr.position.y);
			smoke.RiseDistance = SettleDuration;
			smoke.PuffScale = 0.75f;
			smoke.Order = 60;
		}
	}

	private void CacheVisuals()
	{
		visualPoses.Clear();
		if (ball == null) return;

		Transform ballRoot = ball.transform;
		Renderer[] renderers = ball.GetComponentsInChildren<Renderer>(false);
		for (int i = 0; i < renderers.Length; i++)
		{
			Renderer r = renderers[i];
			if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.name == "Shadow")
				continue;

			Transform visual = r.transform;
			while (visual.parent != null && visual.parent != ballRoot)
				visual = visual.parent;

			if (visual == ballRoot || visual.name == "Shadow")
				continue;

			bool exists = false;
			for (int j = 0; j < visualPoses.Count; j++)
			{
				if (visualPoses[j].node == visual)
				{
					exists = true;
					break;
				}
			}
			if (exists) continue;

			visualPoses.Add(new VisualPose
			{
				node = visual,
				position = visual.localPosition,
				scale = visual.localScale,
				rotation = visual.localRotation,
			});
		}
	}

	private void LateUpdate()
	{
		if (!Held)
		{
			Release();
			return;
		}

		Animator anim = ball.GetComponent<Animator>();
		if (anim != null)
		{
			anim.speed = 0f;
			anim.applyRootMotion = false;
		}

		float prevTime = motionTime;
		if (GameAPP.theGameStatus == 0)
			motionTime += Time.deltaTime;

		float t = Mathf.Clamp01(motionTime / SettleDuration);
		float oneMinusT = 1f - t;
		float settle = 1f - oneMinusT * oneMinusT;

		if (prevTime < SettleDuration && anim != null)
		{
			RestoreVisuals();
			float dist = anchor.x - entry.x;
			float radius = Mathf.Max(0.1f, Footprint);
			anim.Play("Round", 0, roundTime + (dist * settle) / (radius * Mathf.PI));
			anim.Update(0f);
			CacheVisuals();
		}

		Vector3 pos = Vector3.Lerp(entry, anchor, settle);
		ball.AdjustPosition(pos);
		sink = settle * 0.13f;

		float wobbleWeight = Mathf.Clamp01((motionTime - SettleDuration) * 3f);
		float wobble = Mathf.Sin(motionTime * 2.2f) * wobbleWeight;
		Quaternion wobbleRot = Quaternion.Euler(0f, 0f, wobble * 1.2f);
		float sx = 1f - wobble * 0.005f;
		float sy = 1f + wobble * 0.009f;

		Transform ballTr = ball.transform;
		Transform pivotTr = ball.shadow != null ? ball.shadow.transform : ballTr;
		Vector3 localPivot = ballTr.InverseTransformPoint(pivotTr.position);
		Vector3 downLocal = ballTr.InverseTransformVector(Vector3.down * sink);

		for (int i = 0; i < visualPoses.Count; i++)
		{
			VisualPose pose = visualPoses[i];
			if (pose.node == null) continue;

			Vector3 rel = new Vector3(
				(pose.position.x - localPivot.x) * sx,
				(pose.position.y - localPivot.y) * sy,
				pose.position.z - localPivot.z);
			Vector3 rotated = wobbleRot * rel;
			pose.node.localPosition = new Vector3(
				localPivot.x + rotated.x - downLocal.x,
				localPivot.y + rotated.y - downLocal.y,
				localPivot.z + rotated.z - downLocal.z);
			pose.node.localRotation = wobbleRot * pose.rotation;
			pose.node.localScale = new Vector3(pose.scale.x * sx, pose.scale.y * sy, pose.scale.z);
		}

		Rigidbody2D rb = ball.GetComponent<Rigidbody2D>();
		if (rb != null)
		{
			rb.position = ballTr.position;
			rb.velocity = Vector2.zero;
		}

		ball.thePlantColumn = Lawnf.GetColumnFromX(ballTr.position.x);
		ball.thePlantRow = owner.thePlantRow;
	}

	private void OnTriggerStay2D(Collider2D collision)
	{
		if (!Held || GameAPP.theGameStatus != 0 || collision == null)
			return;

		if (!collision.TryGetComponent<Zombie>(out var zombie) || zombie == null)
			return;

		if (zombie.board != owner.board || !zombie.Alive || zombie.beforeDying || zombie.theZombieRow != owner.thePlantRow)
			return;

		if (!CanHit(zombie))
			return;

		double now = Time.fixedTimeAsDouble;
		if (nextHits.TryGetValue(zombie, out double allowAt) && allowAt > now + 1e-6)
			return;

		nextHits[zombie] = now + 0.02;

		int baseRoll = ball is BigDoomNutBall doomBall ? doomBall.GetRollDamageInternal() : ball.dmg;
		int spiked = ApplyDoomSpikeDamage(ball, baseRoll);
		if (ball.jala && zombie.HasBuff(EffectType.Jala))
			spiked *= 2;

		int totalDamage = (int)Math.Min(int.MaxValue, Math.Max(1L, spiked + (long)owner.attackDamage * 2L / 100L));
		bool isLeader = TypeMgr.IsLeaderZombie(zombie.theZombieType);

		long dealt;
		if (ball is BigDoomNutBall doomRoller)
		{
			doomRoller.ApplyTrappedRollHit(zombie);
			dealt = zombie.TakeBigDoomNutRollDamage(totalDamage, doomRoller);
		}
		else
		{
			long before = Math.Max(0L, (long)zombie.theHealth) + Math.Max(0, zombie.theFirstArmorHealth);
			zombie.TakeSourcedDamage(DamageType.MaxDamage, totalDamage, (PlantType)ball.thePlantType);
			long after = Math.Max(0L, (long)zombie.theHealth) + Math.Max(0, zombie.theFirstArmorHealth);
			dealt = Math.Max(0L, before - after);
		}

		ball.onCrash?.Invoke(zombie);

		if (dealt <= 0L || !Held)
			return;

		long recoil = dealt;
		if (!isLeader)
		{
			long sum = recoilPercentRemainder + dealt;
			recoilPercentRemainder = sum % 20L;
			recoil = sum / 20L;
		}

		if (recoil <= 0L) return;
		owner.TakeBallDamage((int)Math.Min(int.MaxValue, recoil), ball, DamageType.Normal, (PlantType)(-1), false);
	}

	private static int ApplyDoomSpikeDamage(BigWallNut nut, int raw)
	{
		if (nut == null) return raw;
		double factor;
		if (nut is BigDoomNutBall)
		{
			int cost = Math.Max(1, LongDoomCaltrop.StorageCost(nut));
			if (cost >= 100)
			{
				double extra = cost - 100;
				factor = extra >= 200.0
					? 0.02
					: ((extra * 0.026 + 1.0) * 0.1) / (extra * 0.15 + 1.0);
			}
			else
			{
				factor = Math.Min(1.0, 10.0 / cost);
			}
		}
		else
		{
			factor = 0.1;
		}
		return (int)Math.Max(1.0, Math.Min(int.MaxValue, Math.Floor(raw * factor + 1e-6)));
	}

	private static bool CanHit(Zombie zombie)
	{
		if (zombie == null) return false;
		if (zombie.theStatus is 10 or 12 or 20 or 21 or 22 or 23 or 24 or 44) return false;
		if (zombie.theZombieType is 44 or 46 or 231 or 260 or 261 or 339) return false;
		return zombie is not UltimateSnowZombie snow || !snow.boss;
	}

	internal bool RedirectDamage(int damage, object source, DamageType type, PlantType reportType, bool fix)
	{
		if (!Held) return false;
		if (source is Gargantuar garg)
		{
			owner.TakeHammerDamage(damage, garg);
			return true;
		}
		owner.TakeBallDamage(damage, source, type, reportType, fix);
		return true;
	}

	internal void Crashed(int level, int sound, Zombie source)
	{
		if (!Held || source is not Gargantuar garg)
			return;
		int hammerDamage = Math.Max(1, garg.level) * 500;
		owner.TakeHammerDamage(hammerDamage, garg);
	}

	internal LongDoomSavedBall Save()
	{
		if (ball == null) return null;

		Vector3 offset = owner != null ? anchor - owner.transform.position : Vector3.zero;
		return new LongDoomSavedBall
		{
			type = (PlantType)ball.thePlantType,
			ulti = ball.ulti,
			jala = ball.jala,
			damage = ball.dmg,
			health = ball.thePlantHealth,
			maxHealth = ball.thePlantMaxHealth,
			attributeCount = ball.GetAttributeCount(),
			doomStacks = ball is BigDoomNutBall doomBall ? doomBall.TrappedGrowthStacks : 0,
			scale = ball.transform.localScale,
			hasAnchor = true,
			anchorOffset = offset,
		};
	}

	internal void Release()
	{
		RestoreVisuals();

		if (ball != null && ball.thePlantHealth > 0 && sink > 0f)
		{
			LongDoomNutRise rise = ball.GetComponent<LongDoomNutRise>() ?? ball.gameObject.AddComponent<LongDoomNutRise>();
			List<Transform> nodes = new List<Transform>(visualPoses.Count);
			for (int i = 0; i < visualPoses.Count; i++)
				nodes.Add(visualPoses[i].node);
			rise.Initialize(nodes, sink);
		}
		visualPoses.Clear();

		if (owner != null && ball != null)
			owner.RememberReleased(ball);

		if (ball != null)
		{
			if (ball is BigDoomNutBall doomBall && doomBall.doomCaltropTrap == this)
				doomBall.doomCaltropTrap = null;

			Animator anim = ball.GetComponent<Animator>();
			if (anim != null)
			{
				anim.speed = animatorSpeed;
				anim.applyRootMotion = rootMotion;
			}
			ball.startPos = ball.transform.position;
		}

		if (owner != null)
			owner.Forget(this);

		if (smoke != null)
			Destroy(smoke.gameObject);

		owner = null;
		enabled = false;
		Destroy(this);
	}

	private void OnDestroy()
	{
		RestoreVisuals();

		if (ball != null)
		{
			if (ball is BigDoomNutBall doomBall && doomBall.doomCaltropTrap == this)
				doomBall.doomCaltropTrap = null;

			Animator anim = ball.GetComponent<Animator>();
			if (anim != null)
			{
				anim.speed = animatorSpeed;
				anim.applyRootMotion = rootMotion;
			}
		}

		if (smoke != null)
			Destroy(smoke.gameObject);

		if (owner != null)
			owner.Forget(this);
	}

	private void RestoreVisuals()
	{
		for (int i = 0; i < visualPoses.Count; i++)
		{
			VisualPose pose = visualPoses[i];
			if (pose.node == null) continue;
			pose.node.localPosition = pose.position;
			pose.node.localScale = pose.scale;
			pose.node.localRotation = pose.rotation;
		}
	}

	private void OnDisable()
	{
		if (owner != null)
			Release();
	}
}
