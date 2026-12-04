using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AutoChess;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;
using Object = UnityEngine.Object;
using PlantType = MixData.PlantType;

public static class Port41Round26ProgressionTests
{
    private const int StarBudget = 108;
    private const int TalentCount = 47;

    public static void Run()
    {
        var prefab = Resources.Load<GameObject>(M13ProgressionView.TalentPrefabPath);
        Require(prefab != null, "E29 the authored talent tree prefab is present.");
        var authored = TalentRegistry.LoadAll().talentDatas.ToDictionary(entry => entry.id);
        var nodes = prefab.GetComponentsInChildren<TalentNode>(true).ToDictionary(node => node.id);
        Require(authored.Count == TalentCount && nodes.Keys.OrderBy(id => id).SequenceEqual(Enumerable.Range(0, TalentCount)),
            "E29 all 47 authored IDs 0–46 are represented by actual talent controls.");
        Require(CompleteStarlightProgress(authored.Values).GetStars() == StarBudget, "E29 original 108-star cap remains.");
        var batches = PlanBatches(nodes, authored);
        Require(batches.Count >= 2 && batches.SelectMany(batch => batch).Distinct().Count() == TalentCount,
            "E29 prerequisite-closed legal loadouts cover every talent.");

        const int pcRoundCount = 20;
        Require(RoundManager.MaxRounds == pcRoundCount, "E29 AutoChess has the 20 rounds authored for PC v4.2.");
        for (int round = 1; round <= pcRoundCount; round++)
        {
            RoundType pcType = round == 3 || round == 4 ? RoundType.Battle : RoundType.Award;
            Require(RoundManager.RoundTypeFor(round) == pcType, $"E29 AutoChess round {round} has the PC v4.2 type {pcType}.");
        }
        Debug.Log("[E29 PROGRESSION EDIT PASS] 47 authored talent controls, legal loadouts, 108 stars and all 20 AutoChess round types.");
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return Port41Round4PlayRunner.RunSuites(26,
            ("All talents through real purchases and resets", Port41Round22ModeTests.Flatten(TalentLoadouts(camera, input, capture))),
            ("AutoChess scaled rounds and real settlement", Port41Round22ModeTests.Flatten(ChessRounds(camera, input, capture))));
    }

    private static AdvantureData CompleteStarlightProgress(IEnumerable<TalentData> talents)
    {
        var completed = Enum.GetValues(typeof(AdvantureLevel)).Cast<AdvantureLevel>()
            .Where(level => level.ToString().Contains("_sub"))
            .Concat(talents.Select(talent => talent.needLevel).Where(level => (int)level > 0))
            .Distinct().ToList();
        return new AdvantureData { levelCompleted = completed };
    }

    private static int[] Prerequisites(TalentNode start)
    {
        var ids = new List<int>();
        for (var node = start; node != null; node = node.requireTalents)
        {
            Require(!ids.Contains(node.id), $"E29 the authored chain for talent {start.id} is acyclic.");
            ids.Add(node.id);
        }
        return ids.ToArray();
    }

    private static List<HashSet<int>> PlanBatches(
        Dictionary<int, TalentNode> nodes, Dictionary<int, TalentData> authored)
    {
        int Cost(IEnumerable<int> ids) => ids.Sum(id => authored[id].cost);
        var chains = nodes.ToDictionary(pair => pair.Key, pair => Prerequisites(pair.Value));
        int sun = (int)TalentType.更多阳光;
        int accuracy = (int)TalentType.射击训练;
        var batches = new List<HashSet<int>>();
        var remaining = authored.Keys.OrderByDescending(id => Cost(chains[id])).ThenBy(id => id).ToList();
        while (remaining.Count > 0)
        {
            // Each battle can verify both real resource and accuracy modifiers.
            var picked = new HashSet<int>(chains[sun].Concat(chains[accuracy]));
            foreach (int id in remaining)
            {
                var next = new HashSet<int>(picked);
                next.UnionWith(chains[id]);
                if (Cost(next) <= StarBudget) picked = next;
            }
            int count = remaining.RemoveAll(picked.Contains);
            Require(count > 0, "E29 all authored prerequisites fit into a legitimate resettable loadout.");
            batches.Add(picked);
        }
        return batches;
    }

    private static IEnumerator TalentLoadouts(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        string directory = Port41VerificationPaths.Scratch("port41-e29-talents-" + Guid.NewGuid().ToString("N"));
        var profile = EvolutionSaveProfiles.UseTestDirectory(directory);
        try
        {
            var authored = TalentRegistry.LoadAll().talentDatas.ToDictionary(talent => talent.id);
            var seeded = CompleteStarlightProgress(authored.Values);
            Require(EvolutionModeSaves.Current.SaveStarAdventure(seeded), "E29 disposable Starlight completion record is saved.");
            SaveInfo.Instance.ReloadStarAdventureData();
            Require(AdvantureConfig.data.RestStar == StarBudget, "E29 loadout character starts without purchased talents and with the 108-star cap.");
            yield return EnterBattle(LevelType.StarAdvanture, (int)AdvantureLevel.Day1, camera, input);
            int baselineSun = Board.Instance.theSun;
            float baselineStrike = Board.Instance.bulletStrikeP, baselineDamage = Board.Instance.bulletStrikeMultiplier;
            yield return ReturnToTitle();

            var prefabNodes = Resources.Load<GameObject>(M13ProgressionView.TalentPrefabPath)
                .GetComponentsInChildren<TalentNode>(true).ToDictionary(node => node.id);
            var plans = PlanBatches(prefabNodes, authored);
            var exercised = new HashSet<int>();
            for (int batch = 0; batch < plans.Count; batch++)
            {
                yield return OpenTalentTree();
                var menu = Object.FindObjectOfType<AdvantureStarMenu>();
                var nodes = menu.GetComponentsInChildren<TalentNode>(true)
                    .Where(node => node.data != null).ToDictionary(node => node.id);
                var selected = plans[batch];
                foreach (int id in selected.OrderBy(id => Prerequisites(nodes[id]).Length).ThenBy(id => id))
                {
                    var node = nodes[id];
                    if (menu.talents != null && menu.talents.parent is RectTransform viewport)
                    {
                        Vector2 local = viewport.InverseTransformPoint(node.transform.position);
                        menu.talents.anchoredPosition -= local;
                    }
                    yield return null;
                    yield return Tap(input, camera, node.HitGraphic ?? node.GetComponent<Graphic>());
                    Require(AdvantureConfig.data.talents.Contains(node.TalentType), $"E29 real talent {id} is purchased.");
                }

                int spent = selected.Sum(id => authored[id].cost);
                Require(AdvantureConfig.data.RestStar == StarBudget - spent && spent <= StarBudget &&
                    selected.SetEquals(AdvantureConfig.data.talents.Select(talent => (int)talent)),
                    "E29 purchase checked exact authored prices and prerequisite-closed loadout.");
                capture?.Invoke($"r26-talent-loadout-{batch + 1}");
                SaveInfo.Instance.ReloadStarAdventureData();
                Require(selected.SetEquals(AdvantureConfig.data.talents.Select(talent => (int)talent))
                    && AdvantureConfig.data.RestStar == StarBudget - spent, "E29 each purchased loadout and balance survive reload.");

                yield return ReturnToTitle();
                yield return EnterBattle(LevelType.StarAdvanture, (int)AdvantureLevel.Day1, camera, input);
                var live = Board.Instance;
                Require(authored.Keys.All(id => AdvantureConfig.data.CheckTalent((TalentType)id) == selected.Contains(id)),
                    "E29 every owned flag and every absent flag are correct in actual Starlight combat.");
                int TalentBonus(TalentType talent, int amount) => selected.Contains((int)talent) ? amount : 0;
                int perSunGrant = TalentBonus(TalentType.光合作用III, 5);
                int sunBonus = TalentBonus(TalentType.更多阳光, 25 + perSunGrant)
                    + TalentBonus(TalentType.光合作用, 50 + perSunGrant)
                    + TalentBonus(TalentType.光合作用II, 75 + perSunGrant);
                float strikeBonus = TalentBonus(TalentType.射击训练, 10) + TalentBonus(TalentType.精准打击, 20)
                    + TalentBonus(TalentType.精准打击II, 20);
                float damageBonus = selected.Contains((int)TalentType.精准打击III) ? 0.5f : 0f;
                Require(live.theSun == baselineSun + sunBonus && Mathf.Approximately(live.bulletStrikeP, baselineStrike + strikeBonus)
                    && Mathf.Approximately(live.bulletStrikeMultiplier, baselineDamage + damageBonus),
                    $"E29 loadout {batch + 1} applies its real combat starting values. Sun {live.theSun}/{baselineSun + sunBonus}, "
                    + $"strike {live.bulletStrikeP}/{baselineStrike + strikeBonus}, strike multiplier {live.bulletStrikeMultiplier}/{baselineDamage + damageBonus}.");
                exercised.UnionWith(selected);
                capture?.Invoke($"r26-talent-combat-{batch + 1}");

                yield return ReturnToTitle();
                yield return OpenTalentTree();
                var starMenu = Object.FindObjectOfType<AdvantureStarMenu>();
                var resetBtn = starMenu.transform.Find("ResetAward")?.GetComponent<UIButton>();
                Require(resetBtn != null && resetBtn.HitGraphic != null, "E29 AdvantureStarMenu exposes native ResetAward button.");
                yield return Tap(input, camera, resetBtn.HitGraphic);
                SaveInfo.Instance.ReloadStarAdventureData();
                Require(AdvantureConfig.data.talents.Count == 0 && AdvantureConfig.data.RestStar == StarBudget,
                    "E29 tapping ResetAward refunds only the current loadout and saves the reset.");
                if (batch == plans.Count - 1) capture?.Invoke("r26-talent-reset");
                Debug.Log($"[E29 TALENT LOADOUT] Batch {batch + 1}: {selected.Count} authentic purchases, {spent}/{StarBudget} stars, save/combat/reset checked.");
                yield return ReturnToTitle();
            }

            Require(exercised.SetEquals(authored.Keys), "E29 all 47 authored talents were touched, acquired, saved, loaded and active in their respective battles.");
            yield return EnterBattle(LevelType.StarAdvanture, (int)AdvantureLevel.Day1, camera, input);
            Require(Board.Instance.theSun == baselineSun && Mathf.Approximately(Board.Instance.bulletStrikeP, baselineStrike)
                && Mathf.Approximately(Board.Instance.bulletStrikeMultiplier, baselineDamage),
                "E29 reset removes the actual talent modifiers in the next battle.");
            yield return ReturnToTitle();
            Debug.Log("[E29 TALENTS LIVE PASS] All 47 authored talents purchased across legal loadouts with persistent resets and real combat modifiers.");
        }
        finally
        {
            input.Release();
            profile.Dispose();
            SaveInfo.Instance?.ReloadStarAdventureData();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    private static IEnumerator OpenTalentTree()
    {
        Object.FindObjectOfType<MainMenu>().EnterNormalMenu("AdvantureStarMenu");
        yield return WaitFor(() => Object.FindObjectOfType<AdvantureStarMenu>() != null, "E29 the actual talent menu opens");
        var menu = Object.FindObjectOfType<AdvantureStarMenu>();
        Require(menu != null && menu.talents != null && menu.GetComponent<M13ProgressionView>() == null,
            "E29 the native AdvantureStarMenu opens cleanly.");
        yield return null;
    }

    private static IEnumerator ChessRounds(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        string directory = Port41VerificationPaths.Scratch("port41-e29-chess-" + Guid.NewGuid().ToString("N"));
        using var profile = AutoChessSaveSystem.UseTestSaveDirectory(directory);
        Action close = null;
        float speed = Time.timeScale;
        try
        {
            var title = Object.FindObjectOfType<MainMenu>();
            Require(M16ModeMenuEntry.TryLaunch(title, M16ModeMenuEntry.Mode.AutoChess, out close, out var error),
                $"E29 authored AutoChess entry opens ({error}).");
            yield return WaitFor(() => AutoChessUI.Instance != null && AutoChessSaveSystem.Instance != null,
                "E29 chess board and real save system are accessible");
            yield return null;
            var board = Board.Instance;
            var round = RoundManager.Instance;
            var economy = EconomyManager.Instance;
            int row = board.roadNum - 1;
            var pcStages = new[] { "1-1", "1-2", "1-3", "1-4", "1-6", "1-7", "1-8", "1-9", "2-1", "2-2",
                "2-4", "2-5", "2-6", "2-7", "3-1", "3-2", "3-4", "3-5", "3-6", "3-7" };
            Require(round.rounds.Count == pcStages.Length && pcStages.Select((stage, index) =>
                    round.rounds.TryGetValue(index + 1, out var definition) && definition.Item2 == stage).All(matches => matches),
                "E29 the live round controller loads all PC v4.2 stage labels in order.");

            // Start from a legitimate field of three earned three-star chess pieces.
            // The R25 gate separately exercises the full buy/deploy/merge pipeline.
            Directory.CreateDirectory(directory);
            var saved = new AutoChessSaveSystem.SaveData
            {
                saveName = "E29 scaled round formation",
                currentRound = 1,
                currentPhase = RoundPhase.Preparation,
                health = 100, gold = 10, level = 3,
                plantsOnBoard = new[] { 1, 3, 5 }.Select(column => new AutoChessSaveSystem.PlantSaveData
                {
                    thePlantType = PlantType.ElectricOnion, theColumn = column, theRow = row, starLevel = 3
                }).ToList()
            };
            File.WriteAllText(Path.Combine(directory, "slot_0.json"), JsonUtility.ToJson(saved));
            Require(AutoChessSaveSystem.Instance.LoadGame(0), "E29 actual save loading deploys the seeded legal formation.");
            yield return null;
            var team = Lawnf.GetAllPlants(board).Where(plant => plant != null && plant.thePlantRow == row).ToArray();
            Require(team.Length == 3 && team.All(plant => plant.isActiveAndEnabled && plant.GetLevel() == 2),
                "E29 all three real saved actors retain their ranks and can attack.");

            int payouts = 0, lastIncome = 0;
            economy.OnIncomeReceived += income => { payouts++; lastIncome = income; };
            Time.timeScale = 3f;
            var start = AutoChessUI.Instance.GetComponentsInChildren<Button>().Single(button => button.name == "开战");
            for (int number = 1; number <= 3; number++)
            {
                yield return WaitFor(() => round.currentRound == number && round.currentPhase == RoundPhase.Preparation && start.IsInteractable(),
                    $"E29 real settlement timer advances to preparation {number}", 15f);
                Require(economy.CurrentRound == number && payouts == number - 1,
                    "E29 progressing to preparation does not duplicate settlement income.");
                int gold = economy.CurrentGold;
                yield return Port41Round25ChessTests.TapControl(camera, input, start);
                var roster = RoundManager.OpponentsFor(number, RoundManager.RoundTypeFor(number));
                var enemies = new List<Zombie>();
                var spawnedTypes = new List<int>();
                Require(round.currentPhase == RoundPhase.Battle, $"E29 the start control begins battle {number}.");
                if (number == 1)
                {
                    enemies.AddRange(Lawnf.GetAllZombies(board).Where(zombie => zombie != null && zombie.theStatus != 1 &&
                        !zombie.isMindControlled));
                    Require(enemies.Count == 1 && enemies[0].theZombieRow == row,
                        "E29 the opening opponent enters the deployed team's lane.");
                    spawnedTypes.Add(enemies[0].theZombieType);
                }
                else
                {
                    int firstWave = (number - 1) * 5 + 1;
                    int lastWave = number * 5;
                    for (int wave = firstWave; wave <= lastWave; wave++)
                    {
                        // Let the actual board create each wave and the actual round controller settle.
                        // Shorten later wave waits and retire their actors to keep the live check bounded.
                        if (wave > firstWave) board.newZombieWaveCountDown = -.01f;
                        yield return WaitFor(() => board.theWave == wave, $"E29 battle {number} schedules wave {wave}");
                        Require(board.boardEntity.waveZombies.TryGetValue(wave, out var spawned) && round.currentPhase == RoundPhase.Battle
                            && spawned.Count > 0 && spawned.All(zombie => zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled
                                && !board.disAllowSetZombie[zombie.theZombieRow]),
                            $"E29 wave {wave} spawns hostile actors in allowed lanes before the round settles.");
                        enemies.AddRange(spawned);
                        spawnedTypes.AddRange(spawned.Select(zombie => zombie.theZombieType));
                        if (number == 2 && wave == firstWave) capture?.Invoke("r26-autochess-scaled-battle");
                        foreach (var zombie in spawned.ToArray())
                            if (zombie != null && zombie.theStatus != 1 && !zombie.isMindControlled) zombie.Die(2);
                    }
                }
                Require(spawnedTypes.OrderBy(id => id)
                    .SequenceEqual(roster.Select(id => (int)id).OrderBy(id => id)),
                    $"E29 battle {number} spawns its configured roster across the scheduled waves.");
                yield return WaitFor(() => round.currentPhase == RoundPhase.Settlement, $"E29 battle {number} plays out", 15f);
                Require(round.lastRoundWon && board.theWave == number * 5 && board.boardTag.disableSummonZombie
                    && enemies.All(zombie => zombie == null || zombie.theStatus == 1)
                    && economy.WinStreak == number && payouts == number && lastIncome > 0
                    && economy.CurrentGold == gold + lastIncome,
                    $"E29 battle {number} clears its live opponents and issues exactly one win payout.");
                if (number == 3) capture?.Invoke("r26-autochess-round-3-settlement");
            }
            Require(AutoChessSaveSystem.Instance.SaveGame(1, "E29 third-round win"), "E29 real third-round settlement can be saved.");
            var checkpoint = JsonUtility.FromJson<AutoChessSaveSystem.SaveData>(File.ReadAllText(Path.Combine(directory, "slot_1.json")));
            Require(checkpoint.currentRound == 3 && checkpoint.currentPhase == RoundPhase.Settlement && checkpoint.winStreak == 3,
                "E29 persisted economy and round controller agree after three wins.");

            // Sample the first wave of a later award round on the actual Pool layout.
            close();
            close = null;
            Time.timeScale = 1f;
            yield return ReturnToTitle();
            var poolTitle = Object.FindObjectOfType<MainMenu>();
            Require(M16BoardPreview.TryOpen(SceneType.Pool, poolTitle.transform.parent,
                () => { if (poolTitle != null) poolTitle.gameObject.SetActive(true); },
                out var preview, out var poolError), $"E29 real Pool chess layout opens ({poolError}).");
            close = preview.Close;
            poolTitle.gameObject.SetActive(false);
            board = preview.GetComponent<Board>();
            var poolChess = new GameLevel.AutoChessLevel();
            poolChess.OnBoardAwake(board);
            poolChess.OnBoardStart(board);
            GameAPP.theGameStatus = (int)GameAPP.GameStatus.InGame;
            Require(board.SceneLayout.Type == SceneType.Pool && board.roadType.Count(type => type == 1) == 2
                && Enumerable.Range(0, board.roadNum).Where(lane => board.roadType[lane] == 1)
                    .All(lane => board.disAllowSetZombie[lane]), "E29 the actual Pool chess layout blocks its two water lanes.");
            round = RoundManager.Instance;
            round.currentRound = 9;
            round.ChangeStatus(RoundPhase.Preparation);
            yield return null;
            round.ChangeStatus(RoundPhase.Battle);
            yield return WaitFor(() => board.theWave == 46, "E29 Pool round ten begins with wave 46");
            var poolWave = Lawnf.GetAllZombies(board).Where(zombie => zombie != null
                && zombie.theStatus != 1 && !zombie.isMindControlled).ToArray();
            Require(round.currentRound == 10 && round.currentPhase == RoundPhase.Battle
                && round.rounds[10].Item1 == RoundType.Award && poolWave.Length > 0
                && poolWave.All(zombie => zombie.theZombieRow > 0 && board.roadType[zombie.theZombieRow] != 1 &&
                    !board.disAllowSetZombie[zombie.theZombieRow]), "E29 the award round spawns its first wave in the permitted Pool lanes.");
            capture?.Invoke("r26-autochess-pool-wave");
            Debug.Log("[E29 AUTOCHESS LIVE PASS] Opening combat win, wave-scheduled settlements, economy, save and Pool lane policy.");
        }
        finally
        {
            input.Release();
            close?.Invoke();
            Time.timeScale = speed;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        yield return ReturnToTitle();
    }
}
