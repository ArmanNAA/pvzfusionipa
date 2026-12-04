using UnityEngine;

public class Pumpkin : WallNut
{
    private float _thornsCooldown;

    protected override void Awake()
    {
        base.Awake();
        isPumpkin = true;
        isNut = true;
    }

    protected override void Start()
    {
        base.Start();
        isPumpkin = true;
        isNut = true;
    }

    protected override void ReplaceSprite()
    {
        if (transform.childCount < 3)
        {
            return;
        }
        bool s0 = thePlantHealth >= thePlantMaxHealth * 2 / 3;
        bool s1 = !s0 && thePlantHealth >= thePlantMaxHealth / 3;
        bool s2 = !s0 && !s1;
        transform.GetChild(0).gameObject.SetActive(s0);
        transform.GetChild(1).gameObject.SetActive(s1);
        transform.GetChild(2).gameObject.SetActive(s2);
    }

    protected override void PlantUpdate()
    {
        base.PlantUpdate();
        if (_thornsCooldown > 0f)
        {
            _thornsCooldown -= Time.deltaTime;
        }
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        base.OnTriggerStay2D(collision);
        if (thePlantType == 1088 && _thornsCooldown <= 0f && collision != null && collision.CompareTag("Zombie"))
        {
            if (collision.TryGetComponent<Zombie>(out var z) && z.theZombieRow == thePlantRow && z.theAttackTarget == gameObject && !z.isMindControlled && z.theStatus != 1)
            {
                _thornsCooldown = 1f;
                z.TakeDamage(0, 50);
            }
        }
    }
}
