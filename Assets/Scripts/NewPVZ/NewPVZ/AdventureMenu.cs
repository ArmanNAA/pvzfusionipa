using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NewPVZ.GameLevel;
using UnityEngine;

namespace NewPVZ
{
    public class AdventureMenu : BaseMenu
    {
        private static readonly Vector2 lockedIconSize = new Vector2(80f, 80f);

        public LevelEntrance entrancePrefab;
        public TheButton exit;
        public TheButton resetProgress;
        public TheButton passAll;
        public RectTransform levelLayout;

        private readonly List<(LevelEntrance entrance, string name, Vector2 iconSize, Vector3 iconScale)> entrances =
            new List<(LevelEntrance, string, Vector2, Vector3)>();
        private Sprite lockedIcon;

        public override void BindingButtons()
        {
            exit?.onClick?.AddListener(Pop);
            resetProgress?.onClick?.AddListener(() => ChangeProgress(true));
            passAll?.onClick?.AddListener(() => ChangeProgress(false));

            lockedIcon = Resources.Load<Sprite>("ui/spirte/lock");

            if (levelLayout != null)
            {
                foreach (LevelEntrance entrance in Lawnf.GetChilds<LevelEntrance>(levelLayout.transform))
                {
                    if (entrance == null) continue;
                    LevelData data = GameAPP.levelManager?.GetLevelData(entrance.level);
                    string levelName = data != null ? data.LevelName : entrance.level.ToString();
                    Vector2 iconSize = entrance.icon != null ? entrance.icon.rectTransform.sizeDelta : lockedIconSize;
                    Vector3 iconScale = entrance.icon != null ? entrance.icon.transform.localScale : Vector3.one;
                    entrances.Add((entrance, levelName, iconSize, iconScale));
                    Level lvl = entrance.level;
                    entrance.onClick?.AddListener(() => SelectLevel(lvl));
                    if (data == null)
                        Debug.LogWarning($"未找到关卡数据: {entrance.level}");
                }
            }
        }

        public override void OnEnter()
        {
            RefreshEntrances();
            GameAPP.levelManager?.ShowAdventureRewards();
        }

        public override void OnDiscover()
        {
            if (group != null)
            {
                group.interactable = true;
                group.blocksRaycasts = true;
            }
            RefreshEntrances();
        }

        private void ChangeProgress(bool reset)
        {
            if (GameAPP.UIManager == null || GameAPP.UIManager.Current != this) return;
            DaytimeProgress progress = GameAPP.levelManager?.Progress;
            if (progress == null) return;

            bool ok = reset ? progress.ResetProgress() : progress.PassAll();
            if (!ok)
            {
                GameAPP.audioManager?.PlaySound(SoundType.Buzzer, 0.5f);
                return;
            }
            RefreshEntrances();
        }

        private void SelectLevel(Level level)
        {
            if (GameAPP.UIManager == null || GameAPP.UIManager.Current != this) return;
            DaytimeProgress progress = GameAPP.levelManager?.Progress;
            if (progress != null && progress.IsLevelUnlocked(level))
            {
                if (GameAPP.levelManager != null && !GameAPP.levelManager.ShowAdventureRewards())
                    GameAPP.levelManager.EnterLevelFromMenu(level).Forget();
            }
            else
            {
                GameAPP.audioManager?.PlaySound(SoundType.Buzzer, 0.5f);
            }
        }

        private void RefreshEntrances()
        {
            DaytimeProgress progress = GameAPP.levelManager?.Progress;
            foreach (var (entrance, name, iconSize, iconScale) in entrances)
            {
                if (entrance == null) continue;
                bool unlocked = progress == null || progress.IsLevelUnlocked(entrance.level);
                if (entrance.icon != null)
                {
                    entrance.icon.overrideSprite = unlocked ? null : lockedIcon;
                    entrance.icon.rectTransform.sizeDelta = unlocked ? iconSize : lockedIconSize;
                    entrance.icon.transform.localScale = unlocked ? iconScale : Vector3.one;
                }
                if (entrance.trophy != null)
                    entrance.trophy.SetActive(progress != null && progress.IsLevelCompleted(entrance.level));
                if (entrance.levelName != null)
                    entrance.levelName.text = unlocked ? name : "未解锁";
            }
        }
    }
}
