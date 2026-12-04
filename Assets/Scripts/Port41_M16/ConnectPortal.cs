using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ConnectPortal : MonoBehaviour
{
    public class PortalBall
    {
        public GameObject obj;
        public ConnectPortal owner;
        public Vector3 velocity;
        public int damage = 100;
        public float lifeTimer;

        public PortalBall(ConnectPortal portal)
        {
            owner = portal;
            damage = portal != null ? Mathf.Max(40, portal.damage) : 100;
            if (portal != null)
            {
                obj = portal.transform.childCount > 0 ? UnityEngine.Object.Instantiate(portal.transform.GetChild(0).gameObject, portal.transform.position, Quaternion.identity) : new GameObject("PortalBall");
                obj.transform.position = portal.transform.position + new Vector3(UnityEngine.Random.Range(-0.2f, 0.2f), UnityEngine.Random.Range(-0.2f, 0.2f), 0f);
                velocity = new Vector3(UnityEngine.Random.Range(3f, 5.5f), UnityEngine.Random.Range(-0.4f, 0.4f), 0f);
            }
        }

        public void OnFixedUpdate()
        {
            if (obj == null || owner == null) return;
            Vector3 pos = obj.transform.position;
            var hits = Physics2D.RaycastAll(pos, velocity.normalized, 0.6f, LayerMask.GetMask("Zombie"));
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider.TryGetComponent<Zombie>(out var z) && Lawnf.InLandStatus(z))
                {
                    z.TakeDamage(0, damage);
                    GameAPP.PlaySound(3);
                }
            }
        }

        public void OnUpdate()
        {
            if (obj == null) return;
            lifeTimer += Time.deltaTime;
            obj.transform.position += velocity * Time.deltaTime;
            obj.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
            if (lifeTimer > 4f && owner != null)
            {
                owner.AcceptBall(this);
            }
        }
    }

    public int shootCount = 3;
    public int damage = 120;
    public float lifeTime = 6f;
    public ConnectPortal linkedPortal;
    public readonly List<PortalBall> balls = new List<PortalBall>();
    private bool dying;

    public static void CreatePortalGroups(Board board = null)
    {
        CreatePortalGroups(2, 3, 0f, 6f, 120);
    }

    public static ConnectPortal CreatePortalGroups(int portalCount, int shootCount, float x, float lifeTime, int damage)
    {
        GameAPP.PlaySound(95);
        int count = Mathf.Clamp(portalCount, 1, 5);
        ConnectPortal first = null;
        ConnectPortal prev = null;
        for (int i = 0; i < count; i++)
        {
            float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, i % 5) : (1.5f - (i % 5) * 1.4f);
            var p = CreateSingleGroup(new Vector2(x, y));
            p.shootCount = Mathf.Max(1, shootCount);
            p.lifeTime = Mathf.Max(1f, lifeTime);
            p.damage = Mathf.Max(20, damage);
            if (prev != null) { prev.linkedPortal = p; p.linkedPortal = prev; }
            prev = p;
            first ??= p;
            Shooting(p, p.shootCount);
            p.Die(p.lifeTime);
        }
        return first;
    }

    private static ConnectPortal CreateSingleGroup(Vector2 center)
    {
        var go = new GameObject("ConnectPortal");
        go.transform.position = new Vector3(center.x, center.y, 0f);
        var portal = go.AddComponent<ConnectPortal>();
        float ly = Mouse.Instance != null ? Mouse.Instance.GetLandY(center.x, Mouse.Instance.GetRowFromY(center.y)) : center.y;
        go.transform.position = new Vector3(center.x, ly, 0f);
        return portal;
    }

    private void Start()
    {
        transform.localScale = Vector3.one;
        if (transform.childCount > 0) transform.GetChild(0).localPosition = Vector3.zero;
        CreateParticle.SetParticle(50, transform.position, 2);
        GameAPP.PlaySound(95);
    }

    private void Update()
    {
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            if (balls[i] == null) { balls.RemoveAt(i); continue; }
            balls[i].OnUpdate();
        }
    }

    private void FixedUpdate()
    {
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            if (balls[i] == null) { balls.RemoveAt(i); continue; }
            balls[i].OnFixedUpdate();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, 0.6f);
        if (linkedPortal != null) Gizmos.DrawLine(transform.position, linkedPortal.transform.position);
        if (transform.childCount > 0) transform.GetChild(0).localPosition = Vector3.zero;
    }

    public void Shoot()
    {
        var ball = new PortalBall(this);
        balls.Add(ball);
        GameAPP.PlaySound(30);
    }

    public async void AcceptBall(PortalBall ball)
    {
        if (ball == null) return;
        await UniTask.Yield();
        balls.Remove(ball);
        if (ball.obj != null) Destroy(ball.obj);
        if (linkedPortal != null && !linkedPortal.dying)
            GameAPP.PlaySound(95);
    }

    public async void Die()
    {
        if (dying) return;
        dying = true;
        await UniTask.Yield();
        int row = Mouse.Instance != null ? Mouse.Instance.GetRowFromY(transform.position.y) : 2;
        if (Board.Instance != null)
            new BoardAction(Board.Instance).CreateCherryExplode(transform.position, row, damage: damage);
        for (int i = 0; i < balls.Count; i++)
            if (balls[i]?.obj != null) Destroy(balls[i].obj);
        balls.Clear();
        Destroy(gameObject);
    }

    public async void Die(float timer)
    {
        float delay = Mathf.Max(0.05f, timer);
        await UniTask.Delay(TimeSpan.FromSeconds(delay));
        if (this != null && gameObject != null) Die();
    }

    public static async void Shooting(ConnectPortal connectPortal, int count)
    {
        if (connectPortal == null) return;
        for (int i = 0; i < count; i++)
        {
            if (connectPortal == null || connectPortal.dying) return;
            connectPortal.Shoot();
            await UniTask.Delay(TimeSpan.FromSeconds(0.2f));
        }
    }
}
