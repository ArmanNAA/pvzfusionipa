using System.Collections.Generic;
using UnityEngine;

public class SquashZombie : Zombie
{
    public Transform squashHead;
    public GameObject squashPrefab;

    private bool detached;

    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CanAttack()
    {
        var a = anim; if (a != null) a.SetBool("isAttacking", false); // 4.1 non-biting guard
    }
    public virtual void Progress1()
    {
        if (GameAPP.theGameStatus != 0) return;
    }


    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (detached || GameAPP.theGameStatus != 0 || board == null || board != Board.Instance
            || theStatus == (int)ZombieStatus.Dying || beforeDying || theHealth <= 0f || isMindControlled
            || squashHead == null || squashPrefab == null || !squashPrefab.TryGetComponent<ZombieSquash>(out var prefab)
            || collision == null || !collision.TryGetComponent<Plant>(out var plant)
            || plant.board != board || plant.thePlantRow != theZombieRow || plant.thePlantHealth <= 0
            || TypeMgr.BigNut(plant.thePlantType))
            return;

        detached = true;
        anim?.CrossFade("idle", 0.1f);
        ZombieSquash head = Instantiate(prefab, squashHead.position, Quaternion.identity, board.transform);
        head.Initialize(this, plant.thePlantColumn, plant.thePlantRow);
        squashHead.gameObject.SetActive(false);
        theHealth = Mathf.Min(theHealth, theMaxHealth / 3f);
    }
}
