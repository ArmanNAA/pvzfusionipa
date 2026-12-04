using System.Collections.Generic;
using UnityEngine;

public class WaterJackboxJumpZombie : Zombie
{
    public GameObject box;

    [SerializeField] private List<Transform> changeSprites = new List<Transform>();

    protected override void Awake()
    {
        base.Awake();
        inWater = true;
    }

    public override void Die(int reason = 0) => base.Die(reason == 1 ? 1 : 2);

    public override bool CanAttack(IDamageable target) => false;

    protected override void BodyTakeDamage(int theDamage)
    {
        if (this == null) return;
        theHealth -= theDamage;
        if (changeSprites != null && changeSprites.Count > 0)
        {
            foreach (var part in changeSprites)
                if (part != null) Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), part.gameObject);
        }
        else
        {
            Lawnf.ChangeSprite(theHealth, Mathf.Max(1f, theMaxHealth), gameObject);
        }
    }

    protected override void DieEvent()
    {
        if (board == null || board != Board.Instance) return;
        Lawnf.ZombieExplode(Position + Vector2.up * 0.5f, 2.5f,
            isMindControlled ? 1000000 : 1800, !isMindControlled, isMindControlled);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || theStatus == 1 || collision == null || board == null) return;
        if (!collision.TryGetComponent<Plant>(out var p) || p.Team == Team || p.thePlantRow != theZombieRow) return;

        Die();
        bool extra = Lawnf.TravelDebuff(8) || Lawnf.TravelDebuff(9);
        if (box == null) return;

        int rows = Mathf.Max(1, board.roadNum);
        for (int r = 0; r < rows; r++)
        {
            Vector3 spawnPos = (shadow != null ? shadow.transform.position : transform.position) + Vector3.up * 0.5f;
            var go = Instantiate(box, spawnPos, Quaternion.identity, board.transform);
            if (go != null && go.TryGetComponent<JackboxBomb>(out var jb))
            {
                jb.theRow = r;
                jb.isMindConrolled = isMindControlled;
                jb.board = board;
                jb.damageToPlant = (extra ? 2 : 1) * 500;
                jb.damage = (extra ? 2 : 1) * 1800;
                jb.v = new Vector3(Random.Range(-3f, 3f), Random.Range(5f, 8f) + (rows - r), 0f);
            }
        }
    }
}
