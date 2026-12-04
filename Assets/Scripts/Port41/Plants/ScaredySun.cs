using UnityEngine;

public class ScaredySun : Producer
{
    private bool _isScared;
    private float _baseInterval = 25f;

    protected override void Start()
    {
        base.Start();
        if (thePlantProduceInterval > 0f)
        {
            _baseInterval = thePlantProduceInterval;
        }
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus != 0) return;
        Vector2 pos = shadow != null ? new Vector2(shadow.transform.position.x, shadow.transform.position.y + 0.5f) : (Vector2)transform.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(pos, new Vector2(2.5f, 2.5f), 0f);
        bool scared = false;
        foreach (Collider2D col in hits)
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && z.theStatus != 1)
            {
                scared = true;
                break;
            }
        }
        _isScared = scared;
        if (anim != null) anim.SetBool("NearZombie", scared);
    }

    protected override void ProduceSun()
    {
        base.ProduceSun();
        if (_isScared)
        {
            thePlantProduceInterval = _baseInterval;
        }
        else
        {
            float next = thePlantProduceInterval - 0.5f * Mathf.Max(5f, thePlantProduceInterval);
            thePlantProduceInterval = Mathf.Max(10f, next);
        }
    }

    protected virtual void GetNearZombies()
    {
        Vector2 center = shadow != null ? (Vector2)shadow.transform.position : (Vector2)transform.position;
        foreach (var col in Physics2D.OverlapBoxAll(center, new Vector2(3.5f, 3.5f), 0f))
        {
            if (col != null && col.TryGetComponent<Zombie>(out var z) && !z.isMindControlled && z.theStatus != 1)
                return;
        }
    }

    public override void ProducerUpdate()
    {
        thePlantProduceCountDown -= Time.deltaTime;
        base.ProducerUpdate();
    }
}
