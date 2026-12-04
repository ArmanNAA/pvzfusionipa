using UnityEngine;

public class Lava : GridItem
{
    private int zombieLayer;

    public int theColumn;
    public int theRow;
    public int damage = 50;
    public float interval = 1f;

    private float timer;
    public override bool BlocksPlanting => false;

    protected override void Start()
    {
        base.Start();
        if (itemType == 25)
        {
            theColumn = theItemColumn;
            theRow = theItemRow;
        }
        else
        {
            theItemColumn = theColumn;
            theItemRow = theRow;
        }
    }

    protected override void Update()
    {
        if (GameAPP.theGameStatus != 0 || board == null || IsRetiring)
            return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = interval;

        foreach (var contact in Physics2D.OverlapCircleAll(transform.position, 1f, zombieLayer))
        {
            if (contact == null || !contact.TryGetComponent<Zombie>(out var zombie)
                || zombie.theZombieRow != theRow || !BulletHitFilter.CanHitGroundZombie(zombie))
                continue;
            zombie.TakeDamage((int)DamageType.Shieldless, damage);
        }
    }

    private void Awake()
    {
        zombieLayer = LayerMask.GetMask("Zombie");
        // An occupied tile starts burning on the first simulation tick.
        // Later ticks retain the authored damage interval.
        timer = 0f;
        if (damage <= 0) damage = 50;
        if (interval <= 0f) interval = 1f;
        if (TryGetComponent<Animator>(out var animation) && animation.runtimeAnimatorController != null)
        {
            foreach (var parameter in animation.parameters)
            {
                if (parameter.name != "Speed" || parameter.type != AnimatorControllerParameterType.Float)
                    continue;
                animation.SetFloat(parameter.nameHash, Random.Range(0.8f, 1.2f));
                break;
            }
        }
        itemType = 25;
    }
}
