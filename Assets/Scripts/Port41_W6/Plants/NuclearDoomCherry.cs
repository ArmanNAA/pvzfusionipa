using System.Collections.Generic;
using UnityEngine;

public class NuclearDoomCherry : Plant
{
    public GameObject radiationPrefab;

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
        Invoke(nameof(AnimExplode), 0.75f);
    }

    public virtual void AnimExplode() { DoPortExplosion(2.5f); }
    public override void AttributeEvent()
    {
        if (GameAPP.theGameStatus != 0) return;
        Board b = board != null ? board : Board.Instance;
        int dmg = Mathf.Max(1800, attackDamage);
        if (b != null)
        {
            new BoardAction(b).SetDoom(thePlantColumn, thePlantRow, false, position: transform.position, damage: dmg);
            Doom.SetDoom(b, transform.position, DoomType.Nuclear);
        }
        if (radiationPrefab != null && b != null)
        {
            b.boardAction.CreateRadiation(radiationPrefab, transform.position, dmg, (MixData.PlantType)thePlantType);
        }
        Vector3 shootPos = transform.position + new Vector3(0f, 0.5f, 0f);
        for (int i = 0; i < 8; i++)
        {
            float rad = i * 45f * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Port41BulletHelper.SpawnDirectionalBullet(shootPos.x, shootPos.y, thePlantRow, dir, 3, dmg, 8f, true);
        }
    }

    protected void DoPortExplosion(float radius = 2.5f)
    {
        if (board != null && board.zombieArray != null)
        {
            int dmg = Mathf.Max(300, Port41ContentBootstrap.GetPlantAttackDamage(this, 3600));
            var list = new List<GameObject>(board.zombieArray);
            foreach (GameObject zGo in list)
            {
                if (zGo == null || !zGo.TryGetComponent<Zombie>(out var z)) continue;
                if (z.theStatus == 1 || z.isMindControlled) continue;
                if (Vector2.Distance(z.transform.position, transform.position) <= radius)
                {
                    z.TakeDamage(10, dmg);
                }
            }
        }
        GameAPP.PlaySound(40);
        Die(0);
    }
}
