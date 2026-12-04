using System.Collections.Generic;
using UnityEngine;

public class FootballDolphin : Zombie
{
    protected override void Awake()
    {
        base.Awake();
    }

    public override void Tick(float dt) => base.Tick(dt);

    public virtual void CanAttack()
    {
        if (theStatus == 1 || board == null) return;
        if (anim != null && isAttacking) anim.SetBool("isAttacking", true);
    }
    public override bool CanAttack(IDamageable target) => theFirstArmor == null && base.CanAttack(target);

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theFirstArmor == null) base.OnTriggerStay2D(collision);
    }

    protected override int FirstArmorTakeDamage(int damage)
    {
        int absorbed = Mathf.Min(damage, theFirstArmorHealth);
        theFirstArmorHealth -= absorbed;
        if (theFirstArmorHealth > 0)
        {
            FirstArmorBroken();
        }
        else
        {
            FirstArmorFall();
            Destroy(theFirstArmor);
            theFirstArmor = null;
            theFirstArmorType = 0;
            UpdateHealthText();
        }
        return damage - absorbed;
    }

    public virtual void FirstArmorBroken()
    {
        if (theFirstArmor == null) return;

        Transform helmet = theFirstArmor.transform;
        if (helmet.childCount < 2 || !theFirstArmor.TryGetComponent<SpriteRenderer>(out var original))
        {
            Lawnf.ChangeSprite(theFirstArmorHealth, Mathf.Max(1, theFirstArmorMaxHealth), theFirstArmor);
            return;
        }

        CrackStatus stage = Lawnf.GetCrackStatus(theFirstArmorHealth, theFirstArmorMaxHealth);
        original.enabled = stage == CrackStatus.Good;
        helmet.GetChild(0).gameObject.SetActive(stage == CrackStatus.Normal);
        helmet.GetChild(1).gameObject.SetActive(stage == CrackStatus.Bad);
    }
    protected override void OnFixedUpdate()
    {
        base.OnFixedUpdate();
        if (GameAPP.theGameStatus != 0 || board == null || isMindControlled ||
            theStatus == (int)ZombieStatus.Dying)
            return;

        float x = Position.x;
        var layout = board.SceneLayout;
        int column = layout != null ? layout.NearestColumn(x) : Lawnf.GetColumnFromX(x);
        int lastColumn = layout != null ? layout.Columns - 1 : board.boxType.GetLength(0) - 1;
        bool turnRight = column <= 1;
        bool turnLeft = column >= lastColumn;
        var state = this.GetExtraState();
        if ((!turnRight || state.towards == 1) && (!turnLeft || state.towards != 1)) return;

        Vector2 position = Position;
        transform.rotation = Quaternion.Euler(0f, turnRight ? 180f : 0f, 0f);
        state.towards = turnRight ? 1 : 0;
        AdjustPosition(position);
        if (theFirstArmor != null)
        {
            theFirstArmorHealth = theFirstArmorMaxHealth;
            FirstArmorBroken();
        }
        UpdateHealthText();
    }
}
