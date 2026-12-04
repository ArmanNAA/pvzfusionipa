using UnityEngine;

namespace NewPVZ
{
    public class BaseMenu : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        protected CanvasGroup group => canvasGroup;

        public bool Interactable
        {
            get => canvasGroup != null && canvasGroup.interactable;
            set
            {
                if (canvasGroup == null) return;
                canvasGroup.interactable = value;
                canvasGroup.blocksRaycasts = value;
            }
        }

        protected virtual void Awake()
        {
            if (!TryGetComponent(out canvasGroup))
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public virtual void BindingButtons() { }

        public virtual void OnCover()
        {
            Interactable = false;
        }

        public virtual void OnDiscover()
        {
            Interactable = true;
        }

        public virtual void OnEnter() { }
        public virtual void OnExit() { }

        public void Pop() => GameAPP.UIManager?.Pop();
        public void PopAll() => GameAPP.UIManager?.PopAll();
    }
}
