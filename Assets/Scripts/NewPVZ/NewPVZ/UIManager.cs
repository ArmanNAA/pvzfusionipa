using System.Collections.Generic;
using UnityEngine;

namespace NewPVZ
{
    public class UIManager
    {
        public static UIManager Instance => GameAPP.UIManager;
        private readonly Transform canvas;
        private readonly Dictionary<MenuType, GameObject> menuPrefabs;
        private readonly Stack<BaseMenu> menuStack = new Stack<BaseMenu>();

        public BaseMenu Current => menuStack.TryPeek(out var top) ? top : null;

        public UIManager()
        {
            var canvasObj = GameObject.Find("Canvas");
            if (canvasObj != null) canvas = canvasObj.transform;
            menuPrefabs = Lawnf.GetDict<MenuType, GameObject>("second/ui/prefabs/");
        }

        private BaseMenu GetMenu(MenuType menuType)
        {
            if (!menuPrefabs.TryGetValue(menuType, out var prefab) || prefab == null)
                return null;
            var go = Object.Instantiate(prefab, canvas);
            return go.GetComponent<BaseMenu>();
        }

        public T Push<T>(MenuType menuType) where T : BaseMenu
        {
            var menu = GetMenu(menuType) as T;
            if (menu == null) return null;
            if (menuStack.TryPeek(out var prev) && prev != null)
                prev.OnCover();
            menuStack.Push(menu);
            menu.BindingButtons();
            menu.OnEnter();
            return menu;
        }

        public BaseMenu Push(MenuType menuType)
        {
            var menu = GetMenu(menuType);
            if (menu == null) return null;
            if (menuStack.TryPeek(out var prev) && prev != null)
                prev.OnCover();
            menuStack.Push(menu);
            menu.BindingButtons();
            menu.OnEnter();
            return menu;
        }

        public void Pop()
        {
            if (menuStack.TryPop(out var top) && top != null)
            {
                top.OnExit();
                Object.Destroy(top.gameObject);
            }
            if (menuStack.TryPeek(out var next) && next != null)
                next.OnDiscover();
        }

        public void PopAll()
        {
            while (menuStack.Count > 0)
            {
                if (menuStack.TryPop(out var top) && top != null)
                {
                    top.OnExit();
                    Object.Destroy(top.gameObject);
                }
            }
        }
    }
}
