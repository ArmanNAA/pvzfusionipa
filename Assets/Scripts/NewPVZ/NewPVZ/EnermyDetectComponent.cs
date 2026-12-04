using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public class EnermyDetectComponent : EntityComponent
    {
        public override string Name => "索敌组件";

        public override void InitComponent()
        {
            Entity?.RegisterNotice(NoticeType.ReadyToShoot, this);
        }

        public override void HandleNotice(NoticeType noticeType)
        {
            if (noticeType != NoticeType.ReadyToShoot || Entity == null || Entity.board == null)
                return;

            var zombies = Entity.board.zombies;
            if (zombies == null) return;

            float myX = Entity.transform.position.x;
            for (int i = 0; i < zombies.Count; i++)
            {
                ZombieEntity z = zombies[i];
                if (z != null && z.isActiveAndEnabled && z.IsThreat && z.theRow == Entity.theRow && z.transform.position.x >= myX)
                {
                    Entity.Notice(NoticeType.StartShoot);
                    return;
                }
            }
        }
    }
}
