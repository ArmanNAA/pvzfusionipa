using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using PlantType = MixData.PlantType;

public class FearlessCattail : CattailPlant
{
	private GameObject missilePrefab;
	private GameObject missileTrailPrefab;
	private Vector3 groundTarget;
	private Vector3 salvoTarget;
	private int targetRow;
	private int salvoRow;
	private int launchedCount;
	private bool hasTarget;
	private bool firing;

	protected override void Awake()
	{
		base.Awake();
		missilePrefab = Resources.Load<GameObject>("Port41/Bullets_W6/Bullet_ultimateCattail");
		missileTrailPrefab = Resources.Load<GameObject>("plants/cattailplant/fearlesscattail/MissileTrail");
	}

	public override bool OnClicked(Mouse mouse)
	{
		if (thePlantHealth <= 0 || GameAPP.theGameStatus != 0)
		{
			return false;
		}
		this.CreateCannonTarget(mouse);
		return true;
	}

	public override void SetTargetByMouse(Mouse mouse)
	{
		if (thePlantHealth <= 0 || mouse == null || board == null)
		{
			return;
		}
		if (mouse.theMouseRow < 0 || mouse.theMouseRow >= board.roadNum ||
			mouse.theMouseColumn < 0 || mouse.theMouseColumn >= board.columnNum)
		{
			return;
		}

		Vector2 world = mouse.WorldPointerPosition;
		groundTarget = new Vector3(world.x, world.y, 0f);
		targetRow = mouse.theMouseRow;
		hasTarget = true;
	}

	protected override bool Shootable() => hasTarget && thePlantHealth > 0;

	protected override void UpdateAttackCountDown()
	{
		float workRate = hoverGardenPlant != null ? hoverGardenPlant.WorkRate : 1f;
		thePlantAttackCountDown -= Time.deltaTime * workRate;
	}

	protected override void PlantShootUpdate()
	{
		if (!hasTarget || thePlantHealth <= 0)
		{
			return;
		}

		UpdateAttackCountDown();
		if (firing || thePlantAttackCountDown > 0f)
		{
			return;
		}

		salvoTarget = groundTarget;
		salvoRow = targetRow;
		thePlantAttackCountDown = thePlantAttackInterval;
		launchedCount = 0;
		firing = true;
		if (anim != null)
		{
			anim.SetTrigger("shoot");
		}
	}

	protected override Bullet Shoot1() => null;

	protected override Bullet Shoot2() => null;

	public void LaunchMissile(int index)
	{
		if (!firing || index != launchedCount || index < 0 || index > 1)
		{
			return;
		}
		if (!this.IsPlantActive() || thePlantHealth <= 0 || board == null)
		{
			return;
		}

		launchedCount++;
		Transform launchPoint = index == 0 ? (shoot != null ? shoot : transform) : (shoot2 != null ? shoot2 : transform);
		Vector3 spawnPos = launchPoint.position;

		GameObject missileObj = new GameObject("FearlessCattailMissile");
		missileObj.transform.SetParent(board.transform, false);
		missileObj.transform.position = spawnPos;

		if (missilePrefab != null)
		{
			GameObject art = UnityEngine.Object.Instantiate(missilePrefab, missileObj.transform);
			art.name = "Art";
			art.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 0f, 90f));
			Transform artShadow = art.transform.Find("Shadow");
			if (artShadow != null)
			{
				artShadow.gameObject.SetActive(false);
			}
			foreach (MonoBehaviour script in art.GetComponentsInChildren<MonoBehaviour>(true))
			{
				if (script != null)
				{
					script.enabled = false;
					UnityEngine.Object.Destroy(script);
				}
			}
			foreach (Renderer r in art.GetComponentsInChildren<Renderer>(true))
			{
				if (r != null)
				{
					r.sortingLayerName = "bullet11";
				}
			}
		}

		if (missileTrailPrefab != null)
		{
			GameObject trail = UnityEngine.Object.Instantiate(missileTrailPrefab, missileObj.transform);
			trail.name = "MissileTrail";
			if (!trail.TryGetComponent<SortingGroup>(out var trailSg))
			{
				trailSg = trail.AddComponent<SortingGroup>();
			}
			if (TryGetComponent<SortingGroup>(out var plantSg))
			{
				trailSg.sortingLayerID = plantSg.sortingLayerID;
				trailSg.sortingOrder = plantSg.sortingOrder - 1;
			}
		}

		foreach (MonoBehaviour script in missileObj.GetComponentsInChildren<MonoBehaviour>(true))
		{
			if (script != null)
			{
				script.enabled = false;
			}
		}
		foreach (Rigidbody2D rb in missileObj.GetComponentsInChildren<Rigidbody2D>(true))
		{
			if (rb != null)
			{
				rb.simulated = false;
			}
		}
		foreach (Collider2D collider in missileObj.GetComponentsInChildren<Collider2D>(true))
		{
			collider.enabled = false;
		}
		foreach (ParticleSystem ps in missileObj.GetComponentsInChildren<ParticleSystem>(true))
		{
			if (ps != null)
			{
				ps.Play(true);
			}
		}

		GameAPP.PlaySound(107, 0.5f, 1f);
		ScreenShake.TriggerShake(0.12f);

		int baseDmg = attackDamage;
		int speedDamage = Lawnf.Multiply(baseDmg, attackSpeedAdder);
		int missileDamage = baseDmg + Lawnf.Multiply(speedDamage, 1f + 0.75f * this.GetShootingLevel());

		CancellationToken token = board.GetCancellationTokenOnDestroy();
		FlyMissile(missileObj, board, spawnPos, salvoTarget, salvoRow, (PlantType)thePlantType, token, missileDamage, zombieLayer).Forget();
	}

	public void FinishSalvo()
	{
		firing = false;
	}

	public override void DieEventMustExecute(DieReason reason = DieReason.Default)
	{
		firing = false;
		base.DieEventMustExecute(reason);
	}

	private static void MissileBlast(Board board, Vector2 target, int row, PlantType fromType, int damage,
		LayerMask zombieMask, float radius, ParticleType particle)
	{
		var damaged = new HashSet<Zombie>();
		foreach (var hit in Physics2D.OverlapCircleAll(target, radius, zombieMask))
		{
			if (BulletHitFilter.TryResolveZombie(hit, out var zombie) && zombie.board == board &&
				zombie.Alive && !zombie.isMindControlled && damaged.Add(zombie))
				zombie.TakeSourcedDamage(DamageType.Carred, damage, fromType);
		}
		CreateParticle.SetParticle((int)particle, target, row);
	}

	private static async UniTask FlyMissile(
		GameObject projectile,
		Board flightBoard,
		Vector3 start,
		Vector3 target,
		int row,
		PlantType fromType,
		CancellationToken token,
		int damage,
		LayerMask zombieMask)
	{
		if (projectile == null)
		{
			return;
		}

		ParticleSystem[] particles = projectile.GetComponentsInChildren<ParticleSystem>(true);
		bool[] resumeParticles = new bool[particles.Length];
		bool particlesPaused = false;

		float distX = Mathf.Abs(start.x - target.x);
		float riseTime = 0.65f;
		float cruiseTime = Mathf.Clamp(distX * 0.25f, 0.65f, 1.65f);
		float diveTime = 0.7f;
		float totalTime = riseTime + cruiseTime + diveTime;

		float dirSign = target.x > start.x ? -1f : 1f;
		float backX = Mathf.Min(0.45f, distX * 0.18f);
		float frontX = Mathf.Min(cruiseTime, distX * 0.22f);
		float climbCtrlX = Mathf.Min(0.85f, (distX - backX - frontX) / 3f);

		float cruiseY = Mathf.Max(start.y, target.y) + 3.6f;
		Vector3 pRiseEnd = new Vector3(start.x + dirSign * backX, cruiseY, 0f);
		Vector3 pDiveStart = new Vector3(target.x - dirSign * frontX, cruiseY, 0f);

		float flightElapsed = 0f;
		while (flightElapsed < totalTime)
		{
			if (projectile == null || flightBoard == null)
			{
				return;
			}

			bool paused = GameAPP.theGameStatus != 0;
			SetParticlesPaused(particles, resumeParticles, paused, ref particlesPaused);
			if (!paused)
			{
				flightElapsed += Time.deltaTime;
				Vector3 pos;
				Vector3 vel;

				if (flightElapsed < riseTime)
				{
					float u = Mathf.Clamp01(flightElapsed / riseTime);
					float eased = u * u;
					Vector3 b = start + Vector3.up * 0.65f;
					Vector3 c = new Vector3(pRiseEnd.x - dirSign * 0.55f, pRiseEnd.y, 0f);
					pos = MissileCurve(start, b, c, pRiseEnd, eased, out vel);
				}
				else if (flightElapsed < riseTime + cruiseTime)
				{
					float u = Mathf.Clamp01((flightElapsed - riseTime) / cruiseTime);
					Vector3 b = new Vector3(pRiseEnd.x + dirSign * 0.55f, pRiseEnd.y, 0f);
					Vector3 c = new Vector3(pDiveStart.x - dirSign * (climbCtrlX > 0f ? climbCtrlX : 0.55f), pDiveStart.y, 0f);
					pos = MissileCurve(pRiseEnd, b, c, pDiveStart, u, out vel);
				}
				else
				{
					float u = Mathf.Clamp01((flightElapsed - riseTime - cruiseTime) / diveTime);
					float eased = u * u;
					float step = Mathf.Min(frontX, climbCtrlX);
					Vector3 b = new Vector3(pDiveStart.x + dirSign * step, pDiveStart.y - 0.55f, 0f);
					Vector3 c = target + Vector3.up * 1.15f;
					pos = MissileCurve(pDiveStart, b, c, target, eased, out vel);
				}

				projectile.transform.position = pos;
				if (vel.sqrMagnitude > 0.0001f)
				{
					float angleDeg = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
					projectile.transform.rotation = Quaternion.AngleAxis(angleDeg - 90f, Vector3.forward);
				}
			}

			await UniTask.Yield(PlayerLoopTiming.Update, token);
		}

		if (projectile == null || flightBoard == null)
		{
			return;
		}

		projectile.transform.position = target;

		MissileBlast(flightBoard, target, row, fromType, damage, zombieMask, 5f, ParticleType.Doom_fire);
		if (Lawnf.TravelAdvanced(AdvBuff.Shooting_无畏猫质变))
		{
			MissileBlast(flightBoard, target, row, fromType, damage, zombieMask, 10f, ParticleType.Doom_fire_big);
		}
		ScreenShake.TriggerShake(0.15f);
		GameAPP.PlaySound(41, 0.5f, 1f);

		foreach (Renderer r in projectile.GetComponentsInChildren<Renderer>(true))
		{
			if (r != null) r.enabled = false;
		}
		foreach (ParticleSystem ps in particles)
		{
			if (ps != null)
			{
				ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}

		float cleanupElapsed = 0f;
		while (cleanupElapsed < 1.6f)
		{
			if (projectile == null || flightBoard == null)
			{
				return;
			}
			bool paused = GameAPP.theGameStatus != 0;
			SetParticlesPaused(particles, resumeParticles, paused, ref particlesPaused);
			if (!paused)
			{
				cleanupElapsed += Time.deltaTime;
			}
			await UniTask.Yield(PlayerLoopTiming.Update, token);
		}

		if (projectile != null)
		{
			UnityEngine.Object.Destroy(projectile);
		}
	}

	private static void SetParticlesPaused(ParticleSystem[] particles, bool[] resumeParticles, bool shouldPause, ref bool paused)
	{
		if (paused == shouldPause || particles == null)
		{
			return;
		}
		for (int i = 0; i < particles.Length; i++)
		{
			ParticleSystem ps = particles[i];
			if (ps == null) continue;
			if (shouldPause)
			{
				bool playing = ps.isPlaying;
				if (i < resumeParticles.Length) resumeParticles[i] = playing;
				if (playing) ps.Pause(true);
			}
			else if (i < resumeParticles.Length && resumeParticles[i])
			{
				ps.Play(true);
			}
		}
		paused = shouldPause;
	}

	private static Vector3 MissileCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float progress, out Vector3 velocity)
	{
		float t = Mathf.Clamp01(progress);
		float u = 1f - t;
		velocity = 3f * u * u * (b - a) + 6f * u * t * (c - b) + 3f * t * t * (d - c);
		return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
	}
}
