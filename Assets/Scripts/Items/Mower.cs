using UnityEngine;

public class Mower : MonoBehaviour
{
    private readonly float speed = 5f;
    public bool started;
    protected LayerMask zombieLayer;

	public int theMowerRow;
	public int theMowerType;

	protected Board Lawn { get; private set; }
	public bool IsMoving { get; private set; }

	private bool inWater;
	private bool retiring;
	protected bool IsRetiring => retiring;
	private Rigidbody2D body;
	private Animator animator;

	private void Awake()
	{
		body = GetComponent<Rigidbody2D>();
		animator = GetComponent<Animator>();
	}

	public void Bind(Board lawn, MowerType type, int row)
	{
		Lawn = lawn;
		theMowerType = (int)type;
		theMowerRow = row;
		if (body == null)
			body = gameObject.AddComponent<Rigidbody2D>();
		body.gravityScale = 0f;
		body.constraints |= RigidbodyConstraints2D.FreezeRotation;
		if (!TryGetComponent<Collider2D>(out _))
		{
			// The two staged solar variants have a Rigidbody but lack a lane trigger.
			var trigger = gameObject.AddComponent<BoxCollider2D>();
			var scale = transform.lossyScale;
			trigger.size = new Vector2(1.15f / Mathf.Max(0.01f, Mathf.Abs(scale.x)),
				1.05f / Mathf.Max(0.01f, Mathf.Abs(scale.y)));
			trigger.isTrigger = true;
		}
	}

	protected virtual void Update()
	{
		if (retiring || !IsMoving)
			return;
		var lawn = Lawn != null ? Lawn : Board.Instance;
		if (lawn == null)
			return;
		int lastColumn = Mathf.Max(0, lawn.columnNum - 1);
		float lastColumnX = lawn.SceneLayout?.WorldX(lastColumn) ?? Lawnf.GetBoxXFromColumn(lastColumn);
		// PC retirement uses boardMaxX plus two world units, regardless of camera pan.
		if (transform.position.x > lastColumnX + 2.35f + 2f)
		{
			Die();
			return;
		}
		if (theMowerType == (int)MowerType.PoolMower || theMowerType == (int)MowerType.Cleaner)
			MoveWaterUpdate();
	}

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (BulletHitFilter.TryResolveZombie(collision, out var zombie))
            TrySweep(zombie);
    }

	public bool TrySweep(Zombie zombie)
	{
		var lawn = Lawn != null ? Lawn : Board.Instance;
		if (retiring || GameAPP.theGameStatus != 0 || lawn == null || zombie == null || zombie.board != lawn
			|| zombie.theZombieRow != theMowerRow || zombie.isMindControlled || zombie.theStatus == (int)ZombieStatus.Dying
			|| zombie.IsAwaitingVisibleEntrance)
			return false;

		var type = (ZombieType)zombie.theZombieType;
		if (type is ZombieType.ZombieBoss or ZombieType.ZombieBoss2 or ZombieType.UltimateSnowZombie
			or ZombieType.HorseBoss or ZombieType.SummonedHorse or ZombieType.FootballBoss
			or ZombieType.JacksonDriverBoss or ZombieType.UltimateFootballDrownBoss)
			return false;
		if (!IsMoving && (zombie.beforeDying || type is ZombieType.BungiZombie or ZombieType.GoldBungiZombie))
			return false;

		StartMove();
		zombie.Die(1);
		return true;
	}

	protected bool TryTriggerAnimation(string parameter)
	{
		if (!HasParameter(parameter, AnimatorControllerParameterType.Trigger))
			return false;
		animator.SetTrigger(parameter);
		return true;
	}

	private bool HasParameter(string name, AnimatorControllerParameterType parameterType)
	{
		if (animator == null || animator.runtimeAnimatorController == null)
			return false;
		foreach (var parameter in animator.parameters)
			if (parameter.name == name && parameter.type == parameterType)
				return true;
		return false;
	}

	public void Die()
	{
		if (retiring)
			return;
		retiring = true;
		RemoveFromLane();
		foreach (var hitbox in GetComponents<Collider2D>())
			hitbox.enabled = false;
		Destroy(gameObject, 0.5f);
	}

	private void OnDestroy() => RemoveFromLane();

	private void RemoveFromLane()
	{
		var lawn = Lawn != null ? Lawn : Board.Instance;
		if (lawn == null || lawn.mowerArray == null)
			return;
		for (int slot = 0; slot < lawn.mowerArray.Length; slot++)
			if (ReferenceEquals(lawn.mowerArray[slot], gameObject))
				lawn.mowerArray[slot] = null;
	}

    private void FixedUpdate()
    {
        if (retiring || !IsMoving || body == null || GameAPP.theGameStatus != 0) return;
        Vector3 pos = transform.position;
        float vx = inWater ? speed * 0.85f : speed;
        if (Lawn?.SceneLayout != null)
        {
            float targetY = Lawn.SceneLayout.HeightAtX(theMowerRow, pos.x) - 0.4f;
            float vy = (targetY - pos.y) / Mathf.Max(0.01f, Time.fixedDeltaTime);
            body.velocity = new Vector2(vx, Mathf.Clamp(vy, -6f, 6f));
        }
        else
        {
            body.velocity = new Vector2(vx, body.velocity.y);
        }
    }

    public void MoveWaterUpdate()
    {
        var lawn = Lawn;
        if (GameAPP.theGameStatus != 0 || lawn == null || theMowerRow < 0 || theMowerRow >= lawn.roadNum)
            return;
        var layout = lawn.SceneLayout;
        float sampleX = transform.position.x - 1f;
        if (sampleX < (layout?.Bounds.xMin ?? -6.1f))
            return;
        int col = layout?.NearestColumn(sampleX) ?? Mathf.Clamp(Lawnf.GetColumnFromX(sampleX), 0, lawn.columnNum - 1);
        bool nextInWater = lawn.GetBoxType(col, theMowerRow) is BoxType.Water or BoxType.River;
        if (nextInWater != inWater)
        {
            inWater = nextInWater;
            if (HasParameter("inWater", AnimatorControllerParameterType.Bool))
                animator.SetBool("inWater", inWater);
            else
                TryTriggerAnimation(inWater ? "EnterWater" : "BackToLand");
            if (inWater)
            {
                Vector3 pos = transform.position;
                Lawnf.SetWaterSplat(pos, new Vector2(0.5f, 0.5f), theMowerRow);
                if (ParticleManager.Instance != null)
                    ParticleManager.Instance.SetParticle(ParticleType.WaterSplats, pos + Vector3.up * 0.4f, theMowerRow);
                else if (GameAPP.particlePrefab[32] != null)
                    Instantiate(GameAPP.particlePrefab[32], pos + Vector3.up * 0.5f, Quaternion.identity, Lawn.transform);
            }
            GameAPP.PlaySound(71);
        }
    }

    public void StartMove()
    {
        if (IsMoving || retiring) return;
        IsMoving = true;
        started = true;
        if (theMowerType == (int)MowerType.LawnMower)
            GameAPP.PlaySound(136);
        else if (theMowerType == (int)MowerType.PoolMower || theMowerType == (int)MowerType.Cleaner)
            GameAPP.PlaySound(137);
        if (Lawn != null)
        {
            if (Lawn.boardStatistics != null) Lawn.boardStatistics.mowerUsedCount++;
            Lawn.boardSpawner.MowerStart(theMowerRow, Lawn.theWave);
        }
        if (HasParameter("isMoving", AnimatorControllerParameterType.Bool))
            animator.SetBool("isMoving", true);
        if (HasParameter("Speed", AnimatorControllerParameterType.Float))
            animator.SetFloat("Speed", 1f);
        TryTriggerAnimation("move");
        if (body != null)
            body.velocity = new Vector2(speed, body.velocity.y);
    }
}
