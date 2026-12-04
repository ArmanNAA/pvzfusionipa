using System;
using TMPro;

namespace NewPVZ
{
    public class SecondCheckMenu : BaseMenu
    {
        public TextMeshProUGUI title;
        public TheButton confirm;
        public TheButton cancel;
        private Action onConfirm;

        public override void BindingButtons()
        {
            if (confirm != null)
            {
                if (confirm.onClick == null) confirm.onClick = new UnityEngine.Events.UnityEvent();
                confirm.onClick.AddListener(OnConfirmClicked);
            }
            if (cancel != null)
            {
                if (cancel.onClick == null) cancel.onClick = new UnityEngine.Events.UnityEvent();
                cancel.onClick.AddListener(Pop);
            }
        }

        private void OnConfirmClicked()
        {
            var action = onConfirm;
            onConfirm = null;
            Pop();
            action?.Invoke();
        }

        public void Confirm(Action action) => onConfirm = action;

        public void SetTitle(string text)
        {
            if (title != null) title.text = text;
        }

        public static void Show(string text, Action action = null)
        {
            if (GameAPP.UIManager?.Push(MenuType.SecondCheckMenu) is SecondCheckMenu menu)
            {
                menu.SetTitle(text);
                menu.Confirm(action);
            }
        }
    }
}
