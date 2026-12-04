using UnityEngine;

public class ScaredyNut : Plant
{
    private float timer;
    private float timer2;

    public GameObject head;
    private float _scaredTime;
    private float _braveCooldown;
    private bool _isScared;

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0) return;

        if (_braveCooldown > 0f)
        {
            _braveCooldown -= Time.fixedDeltaTime;
            SetNearZombieAnim(false);
            _isScared = false;
            return;
        }

        bool near = HasZombieIn3x3();
        _isScared = near;
        SetNearZombieAnim(near);
        if (head != null)
        {
            head.transform.localPosition = near ? new Vector3(0f, -0.25f, 0f) : Vector3.zero;
        }

        if (near)
        {
            _scaredTime += Time.fixedDeltaTime;
            if (_scaredTime >= 10f)
            {
                _scaredTime = 0f;
                _braveCooldown = 5f;
                PushBackAndDamageNearby();
            }
        }
        else
        {
            _scaredTime = 0f;
        }
    }

    public override void TakeDamage(int damage)
    {
        int finalDamage = _isScared ? Mathf.Max(1, damage / 2) : damage;
        base.TakeDamage(finalDamage);
    }

    private bool HasZombieIn3x3()
    {
        if (board == null) return false;
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(3.5f, 3.5f), 0f);
        foreach (Collider2D col in hits)
        {
            if (col.CompareTag("Zombie") && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && z.theStatus != 1)
            {
                return true;
            }
        }
        return false;
    }

    private void PushBackAndDamageNearby()
    {
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(3.5f, 3.5f), 0f);
        foreach (Collider2D col in hits)
        {
            if (col.CompareTag("Zombie") && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && z.theStatus != 1)
            {
                z.transform.Translate(0.6f, 0f, 0f);
                z.TakeDamage(0, 20);
            }
        }
        GameAPP.PlaySound(57, 0.5f);
    }

    private void SetNearZombieAnim(bool value)
    {
        if (anim != null)
        {
            anim.SetBool("NearZombie", value);
        }
    }

    private void Action()
    {
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        foreach (var col in Physics2D.OverlapBoxAll(center, new Vector2(3.5f, 3.5f), 0f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && Lawnf.InLandStatus(z.theStatus))
                z.TakeDamage(0, 20);
        }
        if (Board.Instance != null) CreateParticle.SetParticle(11, center, thePlantRow);
        GameAPP.PlaySound(57, 0.5f);
    }

    protected virtual void GetNearZombies()
    {
        if (HasZombieIn3x3())
        {
            timer += Time.fixedDeltaTime;
            if (timer >= 10f)
            {
                timer = 0f;
                Action();
            }
        }
        else
        {
            timer = 0f;
        }
    }
}
