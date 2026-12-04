using UnityEngine;

public class Spider_raising : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (animator == null || !animator.TryGetComponent<Zombie>(out var zombie) || zombie.theStatus == (int)ZombieStatus.Dying)
            return;

        zombie.ChangeStatus((int)ZombieStatus.Flying);
        GameAPP.PlaySound(43, 0.5f, 1f);
        Vector3 position = zombie.shadow != null ? zombie.shadow.transform.position : zombie.transform.position;
        CreateParticle.SetParticle(ParticleType.MachineExplode, position, zombie.theZombieRow);
    }
}
