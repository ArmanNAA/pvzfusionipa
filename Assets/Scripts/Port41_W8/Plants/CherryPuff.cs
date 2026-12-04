using UnityEngine;

public class CherryPuff : DoomPuff
{
    public GameObject bombPrefab;

    protected override void Awake()
    {
        base.Awake();
        Transform sh = transform.Find("Shoot");
        if (sh == null) sh = transform.Find("shoot");
        if (sh == null && transform.Find("Shadow") == null)
        {
            var shadowGo = new GameObject("Shadow");
            shadowGo.transform.SetParent(transform, false);
        }
    }

    protected override void Start()
    {
        base.Start();
    }

    protected Zombie FindNearestZombieInRange(float rangeX = 14f, bool anyRow = false)
    {
        return Lawnf.GetNearestZombie(transform.position, anyRow ? -1 : thePlantRow, rangeX);
    }

    public new virtual void Explode() => base.Explode();

    protected override void ExplodeCore()
    {
        if (board == null) return;
        GameAPP.PlaySound(40);
        ScreenShake.TriggerShake(0.1f);
        Vector3 position = shadow != null ? shadow.transform.position : transform.position;
        position.y += 0.7f;
        bool attachedBomb = false;
        new BoardAction(board).CreateCherryExplode(position, thePlantRow, CherryBombType.Bullet,
            attackDamage, thePlantType, target =>
            {
                if (!attachedBomb)
                    attachedBomb = TryAttachBomb(target);
            });
    }

    protected void SetBomb(Zombie zombie)
    {
        TryAttachBomb(zombie);
    }

    private bool TryAttachBomb(Zombie zombie)
    {
        if (board == null || bombPrefab == null || zombie == null
            || zombie.GetComponentInChildren<TimeBomb>() != null
            || !zombie.TryGetComponent<Collider2D>(out var collider)
            || !bombPrefab.TryGetComponent<TimeBomb>(out _))
            return false;

        GameObject instance = Instantiate(bombPrefab, collider.bounds.center, Quaternion.identity, board.transform);
        TimeBomb bomb = instance.GetComponent<TimeBomb>();
        instance.transform.SetParent(zombie.transform, true);
        bomb.zombie = zombie;
        bomb.damage = attackDamage;
        bomb.fromType = thePlantType;
        return true;
    }

    public virtual void SetBomb()
    {
        SetBomb(FindNearestZombieInRange(4.0f));
    }
}
