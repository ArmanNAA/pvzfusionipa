using UnityEngine;

namespace NewPVZ
{
    public sealed class ShootLayerBlend : StateMachineBehaviour
    {
        public const float activationWeight = 0.001f;
        private const float fadeIn = 0.075f;
        private const float fadeOut = 0.145f;

        private static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator == null) return;

            float length = Mathf.Max(0.0001f, stateInfo.length);
            float time = Mathf.Clamp01(stateInfo.normalizedTime) * length;
            float inWeight = SmoothStep(time / fadeIn);
            float outWeight = SmoothStep((length - time) / fadeOut);
            float weight = Mathf.Min(inWeight, outWeight);

            if (animator.IsInTransition(layerIndex))
            {
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(layerIndex);
                if (current.fullPathHash == stateInfo.fullPathHash)
                {
                    AnimatorTransitionInfo trans = animator.GetAnimatorTransitionInfo(layerIndex);
                    weight *= 1f - SmoothStep(trans.normalizedTime);
                }
            }

            animator.SetLayerWeight(layerIndex, Mathf.Max(activationWeight, weight));
        }

        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (animator != null)
                animator.SetLayerWeight(layerIndex, 0f);
        }
    }
}
