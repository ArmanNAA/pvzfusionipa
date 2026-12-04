using UnityEngine;

public static class Port41GarlicStatusHelper
{
    public static int ApplyGarlicHit(Zombie z, int bonusPerStack = 20, bool forceSwitchRow = false)
    {
        if (z == null) return 0;
        var st = z.gameObject.GetComponent<Port41GarlicStatus>();
        if (st == null)
        {
            st = z.gameObject.AddComponent<Port41GarlicStatus>();
        }
        int extra = st.stacks * bonusPerStack;
        st.stacks = Mathf.Min(10, st.stacks + 1);
        z.SetCold(1.5f);
        if (forceSwitchRow && z.board != null && z.board.roadNum > 1)
        {
            int dst = z.theZombieRow <= 0 ? 1 : (z.theZombieRow >= z.board.roadNum - 1 ? z.board.roadNum - 2 : (Random.value < 0.5f ? z.theZombieRow - 1 : z.theZombieRow + 1));
            z.ChangeRow(dst);
        }
        return extra;
    }
}

public class Port41GarlicStatus : MonoBehaviour
{
    public int stacks;
    private float _poisonTimer = 1f;
    private Zombie _z;

    private void Awake()
    {
        _z = GetComponent<Zombie>();
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0 || _z == null || _z.theStatus == 1 || stacks <= 0) return;
        _poisonTimer -= Time.deltaTime;
        if (_poisonTimer <= 0f)
        {
            _poisonTimer = 1f;
            _z.TakeDamage(1, stacks * 5);
        }
    }
}

public class Bullet_garlicKernal : Bullet_kernal
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact == null || !contact.TryGetComponent<Zombie>(out var target))
        {
            Die();
            return;
        }

        GameAPP.PlaySound(Random.Range(98, 100), 0.5f, 1f);
        target.TakeSourcedDamage(DamageType.Shieldless, Damage + 20 * target.PoisonLevel, fromType);
        target.AddPoisonLevel();
        Die();
    }
}
