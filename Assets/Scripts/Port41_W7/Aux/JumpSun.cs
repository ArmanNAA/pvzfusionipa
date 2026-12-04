using System.Collections.Generic;
using UnityEngine;

public class JumpSun : MonoBehaviour
{
    private bool dying;
    public List<Zombie> zombies;
    public Board board;
    public int damage;
    public int live;
    public float speed;

    protected virtual void Start()
    {
        if (board == null) board = Board.Instance;
        zombies = new List<Zombie>(Lawnf.GetAllZombies(board));
        if (speed <= 0f) speed = 7f;
        if (live <= 0) live = 5;
        if (damage <= 0) damage = 120;
    }
    public virtual void Die()
    {
        if (dying) return;
        dying = true;
        CreateParticle.SetParticle(11, transform.position, 0);
        Destroy(gameObject);
    }

    protected virtual void Update()
    {
        if (GameAPP.theGameStatus != 0 || dying) return;
        zombies.RemoveAll(z => z == null || z.theStatus == 1);
        if (zombies.Count == 0 || live <= 0)
        {
            Die();
            return;
        }
        Zombie target = zombies[0];
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);
        if (Vector2.Distance(transform.position, target.transform.position) <= 0.45f)
        {
            target.TakeDamage(0, damage);
            if (CreateItem.Instance != null) CreateItem.Instance.SetCoin(0, 0, 0, 0, target.transform.position);
            GameAPP.PlaySound(16, 0.5f, 1f);
            if (ParticleManager.Instance != null) ParticleManager.Instance.SetParticle(84, target.transform.position, target.theZombieRow);
            zombies.RemoveAt(0);
            live--;
        }
    }
}
