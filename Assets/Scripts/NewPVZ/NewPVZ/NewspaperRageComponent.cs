using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public sealed class NewspaperRageComponent : EntityComponent
    {
        private const float walkClipSpeed = 0.18446809f;
        private static readonly int losePaper = Animator.StringToHash("losePaper");
        private static readonly int angry = Animator.StringToHash("angry");

        private ZombieEntity zombie;
        private Animator animator;
        private EatComponent eat;
        private bool losingPaper;

        public override string Name => "读报僵尸激怒组件";

        public override void InitComponent()
        {
            zombie = Entity as ZombieEntity;
            if (zombie == null) return;

            animator = zombie.Animator;
            zombie.Speed = Random.Range(0.2875f, 0.4625f) / walkClipSpeed;
            zombie.RegisterNotice(NoticeType.SecondArmorBroken, this);
            zombie.RegisterNotice(NoticeType.AnimNewspaperAngry, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (zombie == null || animator == null || !zombie.isActiveAndEnabled)
                return;

            if (noticeType == NoticeType.SecondArmorBroken)
            {
                if (losingPaper) return;
                losingPaper = true;

                if (eat == null) eat = zombie.GetEntityComponent<EatComponent>();
                eat?.SetBitingEnabled(false);

                MovementComponent movement = zombie.GetEntityComponent<MovementComponent>();
                if (movement != null && movement.rb != null)
                    movement.rb.velocity = Vector2.zero;

                animator.CrossFadeInFixedTime(losePaper, 0.1f, 0, 0f);
                GameAPP.audioManager?.PlaySound(SoundType.NewspaperRip, 0.5f);
            }
            else if (noticeType == NoticeType.AnimNewspaperAngry)
            {
                zombie.Speed = Random.Range(1.1125f, 1.1375f) / walkClipSpeed;
                animator.SetBool(angry, true);
                if (eat == null) eat = zombie.GetEntityComponent<EatComponent>();
                eat?.SetBitingEnabled(true);

                if (CanPlayAngrySound())
                    GameAPP.audioManager?.PlaySound(SoundType.NewspaperRargh, 0.5f);
            }
        }

        private bool CanPlayAngrySound()
        {
            if (zombie == null || zombie.board == null) return true;
            var zombies = zombie.board.zombies;
            int activeCount = 0;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieEntity z = zombies[i];
                if (z != null && z.team == Team.AI && !z.HasLostHead && !z.IsDead)
                {
                    activeCount++;
                    if (activeCount > 10)
                        return false;
                }
            }
            return true;
        }
    }
}
