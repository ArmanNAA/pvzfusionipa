using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using PlantType = MixData.PlantType;
using Towards = Corner.Towards;
using BulletType = CreateBullet.BulletType;
using Layer = PlaceRule.Layer;
using BoardTag = Board.BoardTag;
using RhythmLevelData = RhythmGame.RhythmLevelData;
using EvolutionConfig = PlantEvolution.PlantEvolutionConfigLoader.EvolutionConfig;
using GameLevel;
using GameLevel.Scene;
using GameLevel.IZ;
using GameLevel.EventNodes;
using GameLevel.OnLine;

namespace GameLevel
{
    public abstract class NightSnowLevelData : LevelData
    {
        public virtual int BirdCount => 0;
        public override LevelType LevelType => (LevelType)8;
        public override bool Passed
        {
            get
            {
                var progress = GameAPP.config?.levelComplete;
                return GameAPP.developerMode
                    || (progress != null && progress.TryGetClearanceRate(LevelType, LevelNumber, out float rate) && rate > 0f)
                    || ReadCleared(LevelNumber);
            }
        }
        public override SceneType SceneType => (SceneType)40;

        protected NightSnowLevelData() { }

        private const string ProgressFile = "night-snow-progress.json";

        [Serializable]
        private sealed class RouteProgress
        {
            public RouteProgress() { }
            public List<int> completed = new List<int>();
        }

        public static bool ReadCleared(int level)
        {
            if (level >= 1 && level <= 9) return SnowAdvantureLevelData.ArrivedStage > level;
            return EvolutionSaveProfiles.Current.LegacySaves().Load<RouteProgress>(ProgressFile).completed?.Contains(level) == true;
        }

        public static bool SaveCleared(int level)
        {
            if (!LevelManager.TryGetLevelData(LevelType.NewAdvanture, level, out var entry) || !(entry is NightSnowLevelData))
                return false;
            var saves = EvolutionSaveProfiles.Current.LegacySaves();
            var progress = saves.Load<RouteProgress>(ProgressFile);
            progress.completed ??= new List<int>();
            if (!progress.completed.Contains(level)) progress.completed.Add(level);
            return saves.TrySave(ProgressFile, progress);
        }

        internal static bool SaveRouteProgress(bool cleared)
        {
            var progress = new RouteProgress();
            if (cleared)
            {
                var clears = GameAPP.config?.levelComplete;
                for (int stage = 1; stage <= 9; stage++)
                    if (clears != null && (!clears.TryGetClearanceRate(LevelType.NewAdvanture, stage, out float rate) || rate <= 0f))
                        clears.LevelVictory(LevelType.NewAdvanture, stage);
                LevelManager.Active();
                progress.completed.AddRange(LevelManager.registry.PredefinedLevels.Values
                    .OfType<NightSnowLevelData>()
                    .Select(level => level.LevelNumber)
                    .OrderBy(level => level));
            }
            bool saved = EvolutionSaveProfiles.Current.LegacySaves()
                .TrySave(ProgressFile, progress, preservePrevious: cleared);
            return cleared ? saved : CheckAdv.ResetCampaign() && saved;
        }

        private static bool BoardIsLive(Board board) => board != null && board == Board.Instance
            && board.isActiveAndEnabled && !board.over;

        private IEnumerator LimitDifficulty(Board board)
        {
            if (Passed) yield break;
            float nextNotice = 0f;
            while (BoardIsLive(board))
            {
                if (GameAPP.difficulty > 3)
                {
                    GameAPP.difficulty = 3;
                    if (GameAPP.config != null) GameAPP.config.difficulty = 3;
                    foreach (var control in UnityEngine.Object.FindObjectsOfType<DifficultyMgr>())
                        if (control.TryGetComponent<Slider>(out var slider)) slider.SetValueWithoutNotify(3f);
                    if (Time.unscaledTime >= nextNotice)
                    {
                        (InGameText.Instance ?? InGameText.EnsureToastHost())?.ShowText("你必须通关一次才能选择更高难度", 3f, -400f);
                        nextNotice = Time.unscaledTime + 3f;
                    }
                }
                yield return null;
            }
        }

        private static void FitPlotText(SpriteRenderer sprite, Camera camera)
        {
            if (sprite == null || sprite.sprite == null || camera == null) return;
            Bounds b = sprite.sprite.bounds;
            if (b.size.x <= 0f || b.size.y <= 0f) return;
            float h = camera.orthographicSize * 2f;
            float w = h * camera.aspect;
            float s = Mathf.Min(w / b.size.x, h / b.size.y);
            sprite.transform.localScale = new Vector3(s, s, 1f);
            sprite.transform.localPosition = new Vector3(0f, 0f, camera.nearClipPlane + 1f);
        }

        public override void OnAnimUIOver(Board board)
        {
            if (board == null || Board.Instance != board || !board.isActiveAndEnabled) return;
            base.OnAnimUIOver(board);
            if (board.theInGameUI != null && GameAPP.canvasUp != null
                && board.theInGameUI.transform is RectTransform hud)
            {
                // The imported lawn layers sort above Default. Keep this board's
                // actual battle controls on the existing projected upper canvas.
                hud.SetParent(GameAPP.canvasUp.transform, false);
                InGameHudControls.Stretch(hud);
            }
            var lanes = Enumerable.Range(0, board.roadNum).ToList();
            int count = Mathf.Min(BirdCount, lanes.Count);
            for (int i = 0; i < count; i++)
            {
                int index = UnityEngine.Random.Range(0, lanes.Count);
                int row = lanes[index];
                lanes.RemoveAt(index);
                int column = UnityEngine.Random.Range(Mathf.Max(0, board.columnNum - 5), Mathf.Max(1, board.columnNum - 1));
                board.createPlant?.SetPlant(column, row, (int)PlantType.SnowBird, isFreeSet: true);
            }
            board.StartCoroutine(StartLegions(board));
        }

        public override void OnBoardAwake(Board board)
        {
            base.OnBoardAwake(board);
            if (board == null) return;
            board.boardTag.isNight = true;
            foreach (var particles in board.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (particles.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group))
                {
                    // Imported weather used a sorting layer ID absent from this project.
                    // Put the snow over terrain and below the authored ScreenSpaceCamera HUD.
                    group.sortingLayerName = "up";
                    particles.sortingLayerName = "up";
                }
            board.StartCoroutine(LimitDifficulty(board));
            string tutorial = LevelNumber switch
            {
                10 => "tumbleSnow",
                12 => "swordShroom",
                14 => "shieldShroom",
                17 => "lichen",
                _ => null
            };
            if (tutorial != null) ShowPlotText(board, "background/plottext/NightSnow_" + tutorial);
        }

        protected void ShowPlotText(Board board, string path)
        {
            if (board == null || string.IsNullOrEmpty(path)) return;
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return;
            var instance = UnityEngine.Object.Instantiate(prefab, board.transform, false);
            var renderer = instance.GetComponentInChildren<SpriteRenderer>();
            if (renderer != null) FitPlotText(renderer, Camera.main);
            UnityEngine.Object.Destroy(instance, 4f);
        }

        private static IEnumerator StartLegions(Board board)
        {
            yield return new WaitForSeconds(5f);
            for (int row = 0; BoardIsLive(board) && row < board.roadNum; row++)
            {
                board.StartCoroutine(MaintainLegion(board, row));
                yield return new WaitForSeconds(30f);
            }
        }

        private static IEnumerator MaintainLegion(Board board, int row)
        {
            while (BoardIsLive(board))
            {
                var legion = board.createPlant?.SetPlant(0, row, (int)PlantType.Legion, isFreeSet: true);
                while (legion != null && BoardIsLive(board)) yield return null;
                yield return new WaitForSeconds(30f);
            }
        }
    }
}
