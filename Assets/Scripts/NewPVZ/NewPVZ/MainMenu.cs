using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NewPVZ
{
    public class MainMenu : BaseMenu
    {
        public TextMeshProUGUI worldNumber;
        public TextMeshProUGUI stageNumber;
        public TheButton adventure;
        public TheButton challenge;
        public TheButton puzzle;
        public TheButton survival;
        public TheButton toNormalPvz;
        public TheButton option;
        public TheButton help;
        [SerializeField] private TheButton almanac;

        public override void OnEnter()
        {
            UpdateAdventureStage();
            GameAPP.audioManager?.PlayMusic(MusicType.MainMenu, null);
        }

        public override void OnDiscover()
        {
            if (group != null)
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            UpdateAdventureStage();
        }

        private void UpdateAdventureStage()
        {
            if (stageNumber != null)
                stageNumber.text = "1";
        }

        private void BleepButton(TheButton button)
        {
            if (button == null) return;
            if (button.onEnter == null) button.onEnter = new UnityEngine.Events.UnityEvent();
            button.onEnter.AddListener(() => GameAPP.audioManager?.PlaySound(SoundType.Bleep));
        }

        public override void BindingButtons()
        {
            BleepButton(adventure);
            BleepButton(challenge);
            BleepButton(survival);
            BleepButton(puzzle);
            BleepButton(almanac);
            BleepButton(toNormalPvz);
            BleepButton(option);
            BleepButton(help);

            adventure?.onClick?.AddListener(() => GameAPP.UIManager?.Push(MenuType.AdventureMenu));
            challenge?.onClick?.AddListener(() => SecondCheckMenu.Show("敬请期待", null));
            survival?.onClick?.AddListener(() => SecondCheckMenu.Show("敬请期待", null));
            puzzle?.onClick?.AddListener(() => SecondCheckMenu.Show("敬请期待", null));
            almanac?.onClick?.AddListener(() =>
            {
                if (GameAPP.UIManager != null && GameAPP.UIManager.Current == this)
                    GameAPP.UIManager.Push(MenuType.AlmanacMenu);
            });
            toNormalPvz?.onClick?.AddListener(ReturnToNormalPvz);
            option?.onClick?.AddListener(() =>
            {
                if (GameAPP.UIManager?.Push(MenuType.PauseMenu) is PauseMenu pauseMenu)
                    pauseMenu.ShowAsMainMenu();
            });
            help?.onClick?.AddListener(() =>
            {
                if (GameAPP.UIManager?.Push(MenuType.SecondCheckMenu) is SecondCheckMenu checkMenu)
                {
                    checkMenu.SetTitle("这一个独立的版本，融合原版的特性在这里不一定生效");
                    checkMenu.Confirm(null);
                }
            });
        }

        private static void ReturnToNormalPvz()
        {
            SceneManager.LoadScene(0);
            Type appType = Type.GetType("GameAPP, Assembly-CSharp");
            if (appType == null) return;

            object obj = appType.GetField("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
                      ?? appType.GetField("gameAPP", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null);

            if (obj is Component comp && comp != null && comp.gameObject != null && !comp.gameObject.activeSelf)
                comp.gameObject.SetActive(true);
            else if (obj is GameObject go && go != null && !go.activeSelf)
                go.SetActive(true);
        }
    }
}
