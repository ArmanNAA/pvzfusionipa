using UnityEngine;

namespace NewPVZ
{
    [System.Serializable]
    public abstract class EntityComponent
    {
        public GameEntity Entity;
        public bool enabled = true;

        public abstract string Name { get; }

        public virtual void InitComponent() { }
        public virtual void OnUpdate(float dt) { }
        public virtual void OnFixedUpdate(float dt) { }
        public virtual void OnTriggerEnter(Collider2D collider) { }
        public virtual void OnFertizer() { }
        public virtual void HandleNotice(NoticeType noticeType) { }

        protected void RegisterNotice(NoticeType noticeType)
        {
            Entity?.RegisterNotice(noticeType, this);
        }
    }
}
