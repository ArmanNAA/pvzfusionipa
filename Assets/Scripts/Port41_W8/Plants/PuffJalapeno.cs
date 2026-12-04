using UnityEngine;

public class PuffJalapeno : Plant
{
    private bool armed;
    private bool detonated;

    protected override void OnFixedUpdate()
    {
        if (armed || board == null || shadow == null) return;
        foreach (var hit in Physics2D.OverlapCircleAll(shadow.transform.position, 1f, zombieLayer))
        {
            if (!hit.TryGetComponent<Zombie>(out var zombie) || zombie.theZombieRow != thePlantRow || zombie.isMindControlled) continue;
            armed = true;
            anim.Play("explode");
            GameAPP.PlaySound(39, .5f);
            return;
        }
    }

    public void AnimExplode()
    {
        if (detonated || board == null) return;
        detonated = true;
        board.boardAction.CreateFireLine(thePlantRow, attackDamage, fromType: thePlantType);
        Die();
    }

    public override bool OnCrash()
    {
        AnimExplode();
        return true;
    }
}
