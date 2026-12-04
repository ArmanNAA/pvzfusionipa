using UnityEngine;

namespace NewPVZ
{
    public sealed class PoleVaultState : StateMachineBehaviour
    {
        private PoleVaultComponent vault;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator == null) return;
            ZombieEntity zombie = animator.GetComponentInParent<ZombieEntity>();
            vault = zombie != null ? zombie.GetEntityComponent<PoleVaultComponent>() : null;
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            vault?.UpdateVault(stateInfo.normalizedTime);
        }
    }
}
