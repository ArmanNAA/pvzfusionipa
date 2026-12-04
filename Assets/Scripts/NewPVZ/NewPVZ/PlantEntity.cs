using System;
using UnityEngine;

namespace NewPVZ
{
    public class PlantEntity : GameEntity
    {
        public PlantType thePlantType;
        [Header("种植判定状态")]
        public bool isAsleep;
        public bool isWakingUp;
        public bool isBeingGrabbed;
        public bool isOffGround;

        internal event Action<PlantEntity> Removed;
        internal event Action<Vector3> Moved;

        private void AnimShoot() => Notice(NoticeType.AnimShoot);

        public void InitText()
        {
            if (board == null || board.healthDisplay == null) return;
            PlaceLayer layer = PlantPlacementRules.GetPlaceLayer(thePlantType);
            if ((uint)((int)layer - 3) > 2u)
                board.healthDisplay.Register(this);
        }

        internal void NotifyMoved(Vector3 offset) => Moved?.Invoke(offset);
        private void NotifyRemoved() => Removed?.Invoke(this);

        protected override void OnDeath()
        {
            NotifyRemoved();
            if (board != null)
            {
                board.UnregisterPlant(this);
                board.healthDisplay?.Unregister(this, true);
            }
            Notice(NoticeType.PlantDied);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            NotifyRemoved();
            if (board != null)
            {
                board.UnregisterPlant(this);
                board.healthDisplay?.Unregister(this, true);
            }
        }

        public void SetSleeping(bool asleep)
        {
            isAsleep = asleep;
            Animator anim = Animator;
            if (anim == null || anim.runtimeAnimatorController == null || !anim.isActiveAndEnabled) return;
            foreach (AnimatorControllerParameter param in anim.parameters)
            {
                if (param.name == "isAsleep" || param.name == "Asleep")
                    anim.SetBool(param.nameHash, asleep);
            }
        }
    }
}
