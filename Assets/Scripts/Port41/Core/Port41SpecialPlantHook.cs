using UnityEngine;

public class Port41SpecialPlantHook : MonoBehaviour
{
    private Plant _plant;
    private int _lastHealth;
    private bool _triggered;
    private float _biteCooldown;

    private void Awake()
    {
        _plant = GetComponent<Plant>();
    }

    private void Start()
    {
        if (_plant != null)
        {
            _lastHealth = _plant.thePlantHealth;
        }
    }

    private void Update()
    {
        if (_plant == null || GameAPP.theGameStatus != 0 || _triggered)
        {
            return;
        }
        if (_biteCooldown > 0f)
        {
            _biteCooldown -= Time.deltaTime;
        }
        if (_plant.thePlantHealth < _lastHealth)
        {
            _lastHealth = _plant.thePlantHealth;
            if (_biteCooldown <= 0f)
            {
                _biteCooldown = 0.25f;
                OnDamagedByZombie();
            }
        }
        else if (_plant.thePlantHealth > _lastHealth)
        {
            _lastHealth = _plant.thePlantHealth;
        }
    }

    private void OnDamagedByZombie()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, new Vector2(2.2f, 1.5f), 0f);
        foreach (Collider2D col in hits)
        {
            if (!col.CompareTag("Zombie") || !col.TryGetComponent<Zombie>(out var z))
            {
                continue;
            }
            if (z.isMindControlled || z.theStatus == 1 || z.theZombieRow != _plant.thePlantRow)
            {
                continue;
            }
            if (z.theAttackTarget != null && z.theAttackTarget != gameObject)
            {
                continue;
            }
            int type = _plant.thePlantType;
            if (type == 1189)
            {
                // 寒冰坚果: chill + 10 freeze level on bite
                z.SetCold(10f);
                z.AddfreezeLevel(10);
            }
            else if (type == 1235)
            {
                // 火焰坚果: 20 fire damage + Jalaed
                z.SetJalaed();
                z.TakeDamage(1, 20);
            }
            else if (type == 1333)
            {
                // 樱桃魅惑菇: hypnotize biter + small cherry burst + consume self
                _triggered = true;
                z.SetMindControl(true);
                if (GameAPP.particlePrefab[14] != null && Board.Instance != null)
                {
                    GameObject fx = Object.Instantiate(GameAPP.particlePrefab[14], transform.position, Quaternion.identity, Board.Instance.transform);
                    if (fx.TryGetComponent<BombCherry>(out var bc))
                    {
                        bc.bombRow = _plant.thePlantRow;
                        bc.bombType = 2;
                    }
                }
                GameAPP.PlaySound(40, 0.5f);
                _plant.Die();
                return;
            }
        }
    }
}
