using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class AnimComponent : EntityComponent
    {
        private const string shootTrigger = "shoot";

        private Animator anim;
        private Vector2 accumulatedRootMotionDelta;

        public override string Name => "动画组件";

        public override void InitComponent()
        {
            if (Entity == null) return;
            anim = Entity.Animator;
            Entity.RegisterNotice(NoticeType.StartShoot, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType == NoticeType.StartShoot && anim != null && anim.runtimeAnimatorController != null)
                anim.SetTrigger(shootTrigger);
        }

        public void OnAnimMove(Vector2 delta)
        {
            accumulatedRootMotionDelta += delta;
        }

        public override void OnFixedUpdate(float dt)
        {
            if (accumulatedRootMotionDelta == Vector2.zero)
                return;

            Vector2 delta = accumulatedRootMotionDelta;
            accumulatedRootMotionDelta = Vector2.zero;
            if (Entity != null && Entity.TryGetEntityComponent(out MovementComponent movement) && movement != null)
                movement.Move(delta);
        }
    }
}
