using UnityEngine;
using UnityEngine.Events;

namespace HuaLun
{
    public class HuaLunManager : BaseMenu
    {
        [SerializeField] private TheButton homeButton;

        public TheButton HomeButton => homeButton;

        protected override void Awake()
        {
            base.Awake();
            foreach (var control in GetComponentsInChildren<TheButton>(true))
            {
                // 普攻 and 战技 are shipped as inert HUD affordances. Let them
                // receive and release pointer input without attaching combat.
                if (control == null || control.HitGraphic == null) continue;
                control.HitGraphic.raycastTarget = true;
                var position = control.transform.localPosition;
                position.z = 0f;
                control.transform.localPosition = position;
                UISafeAreaAdapter.EnsureTouchTarget(control.HitGraphic);
            }
            if (homeButton != null)
            {
                homeButton.theEvent ??= new UnityEvent();
                if (homeButton.theEvent.GetPersistentEventCount() == 0)
                    homeButton.theEvent.AddListener(BackToMainMenu);
            }
        }
    }
}
