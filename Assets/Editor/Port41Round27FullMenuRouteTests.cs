using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GameLevel;
using GameLevel.RogueShooting;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round27FullMenuRouteTests
{
    public static void Run()
    {
        Port41ContentBootstrap.ResetForTests();
        Port41ContentBootstrap.ForceRegisterInEditorOrTests();
        LevelManager.Active();
        MixData.InitMixData();
        ExploreDataManager.LoadData();

        VerifyPrefabButtonsAndCatalogs();
        VerifyLegacyBindingsAcrossAllMenus();
        VerifyExploreContracts();
        VerifyEndlessShootingDeck();
        VerifySavedCardGroupPersistence();
        VerifyJigsawClipColors();
        VerifyR27ReviewerBugRegressions();

        Debug.Log("[E30 PASS] All 280 prefab buttons, dynamic menus, ExploreMenu, EndlessShooting 14-card deck, SavedCardGroup persistence, JigsawClip colors, and R27 bug-fix regressions verified.");
    }

    internal static Dictionary<(int levelType, int levelNumber), List<string>> CollectAllPrefabButtonPairs()
    {
        string prefabDir = Path.Combine(Application.dataPath, "Resources/ui/prefabs");
        var pairs = new Dictionary<(int, int), List<string>>();
        foreach (string path in Directory.GetFiles(prefabDir, "*.prefab").OrderBy(p => p))
        {
            string file = Path.GetFileName(path);
            string text = File.ReadAllText(path);
            foreach (string block in text.Split(new[] { "--- !u!114" }, StringSplitOptions.RemoveEmptyEntries).Skip(1))
            {
                if (!block.Contains("buttonNumber:") || !block.Contains("levelType:")) continue;
                var ltMatch = Regex.Match(block, @"^\s*levelType:\s*(-?\d+)", RegexOptions.Multiline);
                var bnMatch = Regex.Match(block, @"^\s*buttonNumber:\s*(-?\d+)", RegexOptions.Multiline);
                if (!ltMatch.Success || !bnMatch.Success) continue;
                int lt = int.Parse(ltMatch.Groups[1].Value);
                int bn = int.Parse(bnMatch.Groups[1].Value);
                if (bn <= 0) continue;
                if (!pairs.TryGetValue((lt, bn), out var sources))
                    pairs[(lt, bn)] = sources = new List<string>();
                if (!sources.Contains(file)) sources.Add(file);
            }
        }
        return pairs;
    }

    private static void VerifyPrefabButtonsAndCatalogs()
    {
        var pairs = CollectAllPrefabButtonPairs();
        Require(pairs.Count == 280, $"E30 expected 280 unique prefab (levelType, buttonNumber) pairs, got {pairs.Count}.");

        foreach (var kv in pairs)
        {
            int lt = kv.Key.levelType;
            int bn = kv.Key.levelNumber;
            VerifyRouteResolvable((LevelType)lt, bn, string.Join(",", kv.Value));
        }

        // TravelAdvanture 1..19 & 1000..1025
        var travelAll = Enum.GetValues(typeof(TravelAdvanture)).Cast<TravelAdvanture>().ToArray();
        Require(travelAll.Length == 45, $"E30 expected 45 TravelAdvanture entries, got {travelAll.Length}.");
        foreach (var ta in travelAll)
        {
            Require(LevelManager.TryGetLevelData(LevelType.TravelAdvanture, (int)ta, out var td) && td != null,
                $"E30 TravelAdvanture {(int)ta} ({ta}) missing from LevelManager.");
            Require(CanLoadSceneBackground(td.SceneType), $"E30 TravelAdvanture {(int)ta} scene {td.SceneType} missing.");
        }

        // SkinLevel 1..3 & 10..13
        foreach (SkinLevel sk in Enum.GetValues(typeof(SkinLevel)))
        {
            Require(LevelManager.TryGetLevelData(LevelType.SkinLevel, (int)sk, out var sd) && sd != null,
                $"E30 SkinLevel {(int)sk} ({sk}) missing from LevelManager.");
            Require(CanLoadSceneBackground(sd.SceneType), $"E30 SkinLevel {(int)sk} scene {sd.SceneType} missing.");
        }

        // NewAdvanture Snow 1..9 & NightSnow 10..18
        for (int n = 1; n <= 18; n++)
        {
            Require(LevelManager.TryGetLevelData(LevelType.NewAdvanture, n, out var nd) && nd != null,
                $"E30 NewAdvanture {n} missing from LevelManager.");
            Require(CanLoadSceneBackground(nd.SceneType), $"E30 NewAdvanture {n} scene {nd.SceneType} missing.");
        }

        // Abyss 1..15
        for (int a = 1; a <= 15; a++)
        {
            Require(LevelManager.TryGetLevelData(LevelType.AbyssRealm, a, out var ad) && ad != null,
                $"E30 Abyss {a} missing from LevelManager.");
            Require(CanLoadSceneBackground(ad.SceneType), $"E30 Abyss {a} scene {ad.SceneType} missing.");
        }

        // Treasure 152..155 & 182
        foreach (int tr in new[] { 152, 153, 154, 155, 182 })
        {
            Require(LevelManager.TryGetLevelData(LevelType.Challenge, tr, out var trd) && trd != null,
                $"E30 Treasure Challenge {tr} missing from LevelManager.");
        }

        // RogueShooting_hellMode override check
        Require(LevelManager.TryGetLevelData(LevelType.Challenge, 194, out var hell) && hell is RogueShooting_hellMode,
            "E30 Challenge 194 resolves RogueShooting_hellMode.");
        var onStartMethod = typeof(RogueShooting_hellMode).GetMethod("OnBoardStart", BindingFlags.Instance | BindingFlags.Public);
        Require(onStartMethod != null
            && onStartMethod.DeclaringType == typeof(RogueShooting_hellMode)
            && onStartMethod.GetBaseDefinition().DeclaringType == typeof(GameLevel.LevelData),
            "E30 RogueShooting_hellMode.OnBoardStart properly overrides GameLevel.LevelData.OnBoardStart.");

        // Survival special catalog entries 30, 39, 40, 41
        foreach (int sv in new[] { 30, 39, 40, 41 })
        {
            Require(LevelManager.TryGetLevelData(LevelType.Survival, sv, out var svd) && svd != null,
                $"E30 Survival {sv} missing from LevelManager.");
        }

        // Explore packaged levels
        Require(ExploreDataManager.levelDataDic.Count >= 204,
            $"E30 expected >= 204 Explore JSON levels, got {ExploreDataManager.levelDataDic.Count}.");
        foreach (var pt in ExploreDataManager.levelDataDic.Keys)
        {
            Require(LevelManager.TryGetLevelData(LevelType.Explore, (int)pt, out _),
                $"E30 Explore {(int)pt} ({pt}) missing from LevelManager.");
        }

        // Travel survival scenes beyond round 10
        for (int round = 1; round <= 24; round++)
        {
            var sc = MapData_cs.GetTravelSceneType(round);
            Require(CanLoadSceneBackground(sc), $"E30 Travel round {round} scene {sc} missing.");
            var nextSc = MapData_cs.GetNewSceneTypeFromOld(sc);
            Require(CanLoadSceneBackground(nextSc), $"E30 Travel new scene {nextSc} for round {round} missing.");
        }
    }

    private static void VerifyRouteResolvable(LevelType lt, int bn, string source)
    {
        if (lt == LevelType.TowerLevel || (lt == LevelType.Survival && (bn == 11 || bn == 31 || bn == 32)))
        {
            int mapLvl = lt == LevelType.Survival ? (bn == 31 ? 9 : bn == 32 ? 18 : bn) : bn;
            string mapPath = TowerData.GetTowerMap(mapLvl);
            Require(Resources.Load<GameObject>(mapPath) != null, $"E30 Tower ({(int)lt},{bn}) [{source}] missing prefab {mapPath}.");
            return;
        }
        if (lt == LevelType.Challenge)
        {
            switch ((ChallengeLevel)bn)
            {
                case ChallengeLevel.ZumaGame:
                    Require(Resources.Load<GameObject>("zuma/background/Background") != null, "E30 Zuma background missing.");
                    return;
                case ChallengeLevel.FruitNinjia:
                case ChallengeLevel.FruitNinjia2:
                    Require(Resources.Load<GameObject>("ui/prefabs/FruitNinjaMenu") != null, "E30 FruitNinjaMenu missing.");
                    return;
                case ChallengeLevel.Bejeweled:
                case ChallengeLevel.Bejeweled2:
                case ChallengeLevel.Game2048:
                case ChallengeLevel.Snake:
                case ChallengeLevel.LoonGame:
                    Require(CanLoadSceneBackground(SceneType.Day), $"E30 MiniGame {(ChallengeLevel)bn} Day missing.");
                    return;
                case ChallengeLevel.BubbleGame:
                    Require(CanLoadSceneBackground(SceneType.Day_bubble), "E30 BubbleGame Day_bubble missing.");
                    return;
                case ChallengeLevel.Chess:
                    Require(CanLoadSceneBackground(SceneType.Chess), "E30 Chess scene missing.");
                    return;
                case ChallengeLevel.BilliardBall:
                    Require(CanLoadSceneBackground(SceneType.BilliardBallDay), "E30 BilliardBallDay missing.");
                    return;
                case ChallengeLevel.BilliardBall2:
                case ChallengeLevel.BilliardBall3:
                    Require(CanLoadSceneBackground(SceneType.BilliardBallMidDay), "E30 BilliardBallMidDay missing.");
                    return;
            }
        }
        if (LevelManager.TryGetLevelData(lt, bn, out var ld) && ld != null)
        {
            Require(CanLoadSceneBackground(ld.SceneType), $"E30 Catalog ({(int)lt},{bn}) [{source}] scene {ld.SceneType} missing.");
            return;
        }
        if (lt == LevelType.Advanture || lt == LevelType.Challenge || lt == LevelType.Survival)
        {
            var scene = (SceneType)UIMgr.GetSceneType((int)lt, bn);
            Require(CanLoadSceneBackground(scene), $"E30 Standard ({(int)lt},{bn}) [{source}] scene {scene} missing.");
            return;
        }
        throw new InvalidOperationException($"E30 Unroutable prefab button ({(int)lt},{bn}) in {source}.");
    }

    private static bool CanLoadSceneBackground(SceneType scene)
    {
        string p = GameLevel.Scene.SceneManager.GetBackgroundPath(scene);
        if (!string.IsNullOrEmpty(p) && Resources.Load<GameObject>(p) != null) return true;
        return scene switch
        {
            SceneType.Day => Resources.Load<GameObject>("Background/background1") != null,
            SceneType.Night => Resources.Load<GameObject>("Background/background2") != null,
            SceneType.Pool => Resources.Load<GameObject>("Background/background3") != null,
            SceneType.Day_6 => Resources.Load<GameObject>("Background/SixRow/Day") != null,
            SceneType.Night_6 => Resources.Load<GameObject>("Background/SixRow/Night") != null,
            _ => false
        };
    }

    private static void VerifyLegacyBindingsAcrossAllMenus()
    {
        var bindLegacy = typeof(UIMgr).Assembly.GetType("Round17MenuBindings")
            ?.GetMethod("BindLegacy", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Require(bindLegacy != null, "E30 Round17MenuBindings.BindLegacy method missing.");
        foreach (string prefabName in new[]
        {
            "ChallengeMenu", "SurvivalMenu", "HotLevelMenu", "TowerMenu",
            "TravelChallengeMenu", "TravelGameMenu", "TravelMenu",
            "GardenProtectionMenu", "ExploreMenu", "TravelAdvantureMenu"
        })
        {
            var prefab = Resources.Load<GameObject>($"ui/prefabs/{prefabName}");
            Require(prefab != null, $"E30 missing prefab ui/prefabs/{prefabName}.");
            var inst = Object.Instantiate(prefab);
            try
            {
                var menu = inst.GetComponent<BaseMenu>();
                Require(menu != null, $"E30 {prefabName} has BaseMenu.");
                bindLegacy.Invoke(null, new object[] { menu, prefabName });
                foreach (var btn in inst.GetComponentsInChildren<Advanture_Btn>(true))
                {
                    if (!btn.enabled && btn.GetComponent<TheButton>() != null) continue;
                    Require(!btn.enabled && btn.GetComponent<UIButton>() != null,
                        $"E30 {prefabName} Advanture_Btn ({btn.levelType},{btn.buttonNumber}) must bind UIButton.");
                }
                foreach (var fb in inst.GetComponentsInChildren<FirstBtns>(true))
                    Require(!fb.enabled && fb.GetComponent<UIButton>() != null, $"E30 {prefabName} FirstBtns must bind UIButton.");
                foreach (var bk in inst.GetComponentsInChildren<BackToIndex>(true))
                    Require(!bk.enabled && bk.GetComponent<UIButton>() != null, $"E30 {prefabName} BackToIndex must bind UIButton.");
                foreach (var pb in inst.GetComponentsInChildren<PageBtn>(true))
                    Require(!pb.enabled && pb.GetComponent<UIButton>() != null, $"E30 {prefabName} PageBtn must bind UIButton.");
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }
    }

    private static void VerifyExploreContracts()
    {
        var prefab = Resources.Load<GameObject>("ui/prefabs/ExploreMenu");
        Require(prefab != null, "E30 ExploreMenu prefab missing.");
        var go = Object.Instantiate(prefab);
        try
        {
            var menu = go.GetComponent<ExploreMenu>();
            Require(menu != null, "E30 ExploreMenu component missing.");
            typeof(ExploreMenu).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);
            Require(menu.UpperScene == SceneType.Day && menu.LowerScene == SceneType.Night,
                "E30 ExploreMenu starts on Day / Night.");
            Require(menu.upperWindows.Count == 6 && menu.lowerWindows.Count == 6,
                $"E30 ExploreMenu populates 6 Day & 6 Night slots ({menu.upperWindows.Count}/{menu.lowerWindows.Count}).");
            Require((MixData.data[0, 6] > 0 ? MixData.data[0, 6] : MixData.data[6, 0]) == 1018, "E30 Peashooter + SmallPuff resolves 1018.");
            var pea = menu.upperWindows[0];
            menu.ClickWindow(pea);
            var fused = menu.lowerWindows[0];
            Require(!fused.basicPlant && fused.selfType == 6 && fused.targetType == (PlantType)1018 && !fused.disabled,
                $"E30 ExploreEnterWindow preserved selfType=6, fused=1018 (got basic={fused.basicPlant}, self={fused.selfType}, target={fused.targetType}, disabled={fused.disabled}).");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void VerifyEndlessShootingDeck()
    {
        var go = new GameObject("E30_EndlessShooting", typeof(EndlessShooting));
        try
        {
            var es = go.GetComponent<EndlessShooting>();
            es.GetCards();
            Require(es.cardOnBank.Count == 14, $"E30 EndlessShooting deck expected 14 cards, got {es.cardOnBank.Count}.");
            Require(es.cardOnBank[12] == PlantType.Present && es.cardOnBank[13] == PlantType.LilyPad,
                "E30 EndlessShooting trailing cards must be Present & LilyPad.");
            var first12 = es.cardOnBank.Take(12).ToList();
            Require(first12.Distinct().Count() == 12
                && !first12.Contains(PlantType.SunFlower)
                && !first12.Contains(PlantType.LilyPad)
                && !first12.Contains(PlantType.Present),
                "E30 EndlessShooting first 12 cards are distinct and exclude SunFlower/LilyPad/Present.");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void VerifySavedCardGroupPersistence()
    {
        Require(typeof(SavedCardGroup).IsSerializable && typeof(SavedCard).IsSerializable,
            "E30 SavedCardGroup and SavedCard must be [Serializable].");
        string tempDir = Port41VerificationPaths.Scratch("Port41-E30-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        GameObject saveGo = null;
        var prevSaveInstance = SaveInfo.Instance;
        try
        {
            using (EvolutionSaveProfiles.UseTestDirectory(tempDir))
            {
                saveGo = new GameObject("E30_SaveInfo", typeof(SaveInfo));
                var save = saveGo.GetComponent<SaveInfo>();
                typeof(SaveInfo).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(save, null);
                GameAPP.config ??= new GameConfig();
                GameAPP.config.EnsureDefaults();
                GameAPP.config.savedCardGroups.Clear();
                GameAPP.config.savedCardGroups.Add(new SavedCardGroup
                {
                    name = "卡组1",
                    savedCards = new List<SavedCard>
                    {
                        new SavedCard { plantType = PlantType.Peashooter, extra = false },
                        new SavedCard { plantType = PlantType.SunFlower, extra = false },
                        new SavedCard { plantType = PlantType.CherryBomb, extra = true }
                    }
                });
                save.SavePlayerData();
                GameAPP.config.savedCardGroups.Clear();
                typeof(SaveInfo).GetMethod("LoadPlayerData", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(save, null);
                Require(GameAPP.config.savedCardGroups.Count == 1
                    && GameAPP.config.savedCardGroups[0].name == "卡组1"
                    && GameAPP.config.savedCardGroups[0].savedCards.Count == 3
                    && GameAPP.config.savedCardGroups[0].savedCards[2].extra,
                    "E30 SaveInfo persists and reloads SavedCardGroups cleanly.");
                GameAPP.config.savedCardGroups.Clear();
                typeof(SaveInfo).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(save, null);
            }
        }
        finally
        {
            if (saveGo != null) Object.DestroyImmediate(saveGo);
            SaveInfo.Instance = prevSaveInstance;
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    private static void VerifyJigsawClipColors()
    {
        var prefab = Resources.Load<GameObject>("jigsaw/JigSawClip");
        Require(prefab != null, "E30 jigsaw/JigSawClip prefab missing.");
        var go = Object.Instantiate(prefab);
        try
        {
            var clip = go.GetComponent<JigsawClip>();
            Require(clip != null, "E30 JigsawClip component missing.");
            var colors = new HashSet<Color>();
            for (int jt = 2; jt <= 7; jt++)
            {
                clip.jigsawType = (JigsawType)jt;
                clip.RefreshPreview();
                Color expected = JigsawManager.GetJigColor((JigsawType)jt);
                Require(clip.r != null && clip.r.color == expected,
                    $"E30 JigsawClip type {jt} expected color {expected}, got {clip.r?.color}.");
                colors.Add(clip.r.color);
            }
            Require(colors.Count == 6 && !colors.Contains(Color.white),
                "E30 JigsawClip applies 6 distinct non-white buff colors.");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }

    private static void VerifyR27ReviewerBugRegressions()
    {
        // Bug 1: 7-row Tower 19 SetBoxData resizes all row arrays, marks water lane 3, remaps Tower Endless 31 section before music, and clamps VisualRow(6) to 5.
        int prevType = GameAPP.theBoardType;
        int prevLevel = GameAPP.theBoardLevel;
        var prevBoard = GameAPP.board;
        var prevTowerMgr = TowerManager.Instance;
        GameObject towerGo = null;
        try
        {
            towerGo = new GameObject("E30_TowerBoxTest", typeof(Board), typeof(TowerManager));
            GameAPP.board = towerGo;
            var board = towerGo.GetComponent<Board>();
            var tm = towerGo.GetComponent<TowerManager>();
            TowerManager.Instance = tm;

            GameAPP.theBoardType = (int)LevelType.TowerLevel;
            GameAPP.theBoardLevel = 19;
            TowerData.SetBoxData(board, 19);
            Require(board.roadNum == 7
                && board.roadType.Length == 7
                && board.mowerArray.Length == 7
                && board.fireLineArray.Length == 7
                && board.iceRoadX.Length == 7
                && board.iceRoadFadeTime.Length == 7
                && board.disAllowSetZombie.Length == 7
                && board.roadType[3] == 1 && board.roadType[1] == 0,
                $"E30 Tower 19 resizes all row arrays to 7 and sets water roadType[3]=1 (roadNum={board.roadNum}, len={board.roadType?.Length}).");

            var visualRowMethod = typeof(Board).GetMethod("VisualRow", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            int vr6 = (int)visualRowMethod.Invoke(board, new object[] { 6 });
            Require(vr6 == 5, $"E30 7-row Board.VisualRow(6) clamps to 5 (zombie5), got {vr6}.");

            GameAPP.theBoardType = (int)LevelType.Survival;
            GameAPP.theBoardLevel = 31;
            TowerData.SetBoxData(board, 31);
            Require(tm.musicType == (MusicType)2,
                $"E30 Tower Endless (3,31) resolves section 0 musicType=2, got {tm.musicType}.");

            // Bug 2: Classic Adventure 28..36 -> NightPool, 37..45 -> Roof
            for (int lvl = 28; lvl <= 36; lvl++)
                Require(UIMgr.GetSceneType(0, lvl) == (int)SceneType.NightPool,
                    $"E30 Adventure (0,{lvl}) must route to NightPool, got {UIMgr.GetSceneType(0, lvl)}.");
            for (int lvl = 37; lvl <= 45; lvl++)
                Require(UIMgr.GetSceneType(0, lvl) == (int)SceneType.Roof,
                    $"E30 Adventure (0,{lvl}) must route to Roof, got {UIMgr.GetSceneType(0, lvl)}.");

            // Bug 3: InGameUIMgr.ResolveLevelTitle across modes
            var resolveTitle = typeof(InGameUIMgr).GetMethod("ResolveLevelTitle", BindingFlags.Static | BindingFlags.NonPublic);
            Require(resolveTitle != null, "E30 InGameUIMgr.ResolveLevelTitle exists.");
            string CheckTitle(int bt, int bl)
            {
                GameAPP.theBoardType = bt;
                GameAPP.theBoardLevel = bl;
                return (string)resolveTitle.Invoke(null, null);
            }
            string exploreTitle = CheckTitle((int)LevelType.Explore, 1018);
            Require(exploreTitle.StartsWith("探索模式：") && !exploreTitle.Contains("冒险模式"),
                $"E30 Explore 1018 title expected 探索模式：..., got '{exploreTitle}'.");
            string hoverTitle = CheckTitle((int)LevelType.Survival, 41);
            Require(hoverTitle == "生存模式：超级叠叠乐", $"E30 HoverGarden title expected 生存模式：超级叠叠乐, got '{hoverTitle}'.");
            string revTitle = CheckTitle((int)LevelType.Survival, 27);
            Require(revTitle == "生存模式：反转泳池（无尽）", $"E30 ReversalPool title expected 生存模式：反转泳池（无尽）, got '{revTitle}'.");
            string t19Title = CheckTitle((int)LevelType.TowerLevel, 19);
            Require(t19Title == "塔防模式：第19关", $"E30 Tower 19 title expected 塔防模式：第19关, got '{t19Title}'.");
            string lsTitle = CheckTitle((int)LevelType.Challenge, (int)ChallengeLevel.LightShadow);
            Require(lsTitle == "光影交错", $"E30 LightShadow title expected 光影交错, got '{lsTitle}'.");
        }
        finally
        {
            if (towerGo != null) Object.DestroyImmediate(towerGo);
            GameAPP.board = prevBoard;
            TowerManager.Instance = prevTowerMgr;
            GameAPP.theBoardType = prevType;
            GameAPP.theBoardLevel = prevLevel;
        }

        // Bug 4: ExploreMenu bottom subcaptions unclipped & locked basic plant does not hit 敬请期待
        var explorePrefab = Resources.Load<GameObject>("ui/prefabs/ExploreMenu");
        var exploreGo = Object.Instantiate(explorePrefab);
        var prevDev = GameAPP.developerMode;
        GameObject textGo = null;
        var prevTextInst = InGameText.Instance;
        try
        {
            var menu = exploreGo.GetComponent<ExploreMenu>();
            typeof(ExploreMenu).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);
            foreach (string hintPath in new[] { "RandomLevel/Text (TMP)", "EditMode/Text (TMP)" })
            {
                var rt = exploreGo.transform.Find(hintPath) as RectTransform;
                Require(rt != null && rt.sizeDelta.y >= 30f && rt.anchoredPosition.y <= -44f,
                    $"E30 ExploreMenu {hintPath} sized cleanly (size={rt?.sizeDelta}, pos={rt?.anchoredPosition}).");
                foreach (var tmp in rt.GetComponentsInChildren<TMP_Text>(true))
                    Require(tmp.fontSize <= 24f, $"E30 ExploreMenu {hintPath}/{tmp.name} fontSize={tmp.fontSize} <= 24.");
            }
            textGo = new GameObject("E30_InGameText", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(InGameText));
            var igText = textGo.GetComponent<InGameText>();
            InGameText.Instance = igText;
            var tmpLabel = textGo.GetComponent<TextMeshProUGUI>();
            typeof(InGameText).GetField("t", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(igText, tmpLabel);

            bool prevUnlock = GameAPP.unlockMixPlant[1018];
            try
            {
                GameAPP.developerMode = false;
                GameAPP.unlockMixPlant[1018] = false;
                PlantDataManager.UpdateUnlockStatus();
                var lockedBasic = menu.upperWindows[0];
                lockedBasic.basicPlant = true;
                lockedBasic.selfType = 1018;
                lockedBasic.SetDisable(true);
                menu.ClickWindow(lockedBasic);
                Require(tmpLabel.text == "该植物尚未解锁",
                    $"E30 clicking locked basic Explore slot shows '该植物尚未解锁', got '{tmpLabel.text}'.");
            }
            finally
            {
                GameAPP.unlockMixPlant[1018] = prevUnlock;
                PlantDataManager.UpdateUnlockStatus();
            }
        }
        finally
        {
            GameAPP.developerMode = prevDev;
            InGameText.Instance = prevTextInst;
            if (textGo != null) Object.DestroyImmediate(textGo);
            Object.DestroyImmediate(exploreGo);
        }
    }
}
