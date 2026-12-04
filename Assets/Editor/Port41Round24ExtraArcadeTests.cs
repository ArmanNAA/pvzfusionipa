using System;
using System.Collections;
using System.Linq;
using GameLevel;
using UnityEngine;
using UnityEngine.UI;
using static Port41EngineeringTests;
using static Port41Round23FullParityTests;

public static class Port41Round24ExtraArcadeTests
{
    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        try
        {
            yield return VerifyScaryPot(camera, input, capture);
            yield return VerifyConveyor(camera, input, capture);
            Debug.Log("[E27 ARCADE ACTIONS PASS] Scary Pot touch clear and trophy save, plus Night conveyor packet placement and consumption.");
        }
        finally
        {
            input.Release();
        }
    }

    private static IEnumerator VerifyScaryPot(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        yield return EnterBattle(LevelType.Challenge, (int)ChallengeLevel.ScaryPot, camera, input);
        var board = Board.Instance;
        Require(board != null && board.boardTag.isScaryPot && !board.boardTag.pvpScaryPot,
            "E27 enters the standard Scary Pot challenge.");
        var bigSun = Resources.Load<GameObject>("Items/Sun/BigSun");
        Require(bigSun != null && GameAPP.coinPrefab[(int)ItemType.BigSun] == bigSun,
            "E27 enemy drops resolve the authored Big Sun prefab through the battle resource catalog.");
        int initialCount = Lawnf.GetScaryPotNum(board);
        Require(initialCount == 25, $"E27 the authored five-by-five Scary Pot board starts with 25 pots, got {initialCount}.");

        var plantPot = FindPot(board, camera, pot => pot.thePlantType >= 0);
        var plant = (id: plantPot.Pot.thePlantType, column: plantPot.Pot.theItemColumn, row: plantPot.Pot.theItemRow);
        yield return Touch(input, plantPot.Point, plantPot.Point);
        yield return WaitFor(() => Lawnf.GetScaryPotNum(board) == initialCount - 1,
            "E27 a lawn touch shatters exactly one plant pot", 3f);
        var dropped = UnityEngine.Object.FindObjectsOfType<DroppedCard>()
            .FirstOrDefault(c => c != null && c.gameObject.activeInHierarchy && c.theSeedType == plant.id);
        Require(dropped != null, "E27 shattering a plant pot drops its zero-cost seed packet.");
        Physics2D.SyncTransforms();
        var droppedCollider = dropped.GetComponentInChildren<Collider2D>();
        Vector2 dropScreen = camera.WorldToScreenPoint(droppedCollider != null ? droppedCollider.bounds.center : dropped.transform.position);
        yield return Touch(input, dropScreen, dropScreen);
        yield return Touch(input, plantPot.Point, plantPot.Point);
        Require(Lawnf.GetAllPlants(board).Any(value => value.thePlantType == plant.id
                && value.thePlantColumn == plant.column && value.thePlantRow == plant.row),
            "E27 tapping the dropped zero-cost packet and cell places its authored plant.");

        var zombiePot = FindPot(board, camera, pot => pot.theZombieType >= 0
            && GameAPP.zombiePrefab[pot.theZombieType] != null);
        var zombie = (id: zombiePot.Pot.theZombieType, row: zombiePot.Pot.theItemRow);
        yield return Touch(input, zombiePot.Point, zombiePot.Point);
        yield return WaitFor(() => Lawnf.GetScaryPotNum(board) == initialCount - 2
            && Lawnf.GetAllZombies(board).Any(value => value.theZombieType == zombie.id && value.theZombieRow == zombie.row),
            "E27 the next lawn touch shatters a zombie pot and reveals that zombie in its row", 3f);
        capture("r24-scary-pot-two-reveals");

        // Resolve the released combatants through their ordinary death path so
        // the test can play all 25 pots without fixed-duration wave waits.
        ResolveReleasedZombies(board);
        Require(board.GetComponentInChildren<PrizeMgr>() == null,
            "E27 clearing the first released zombie does not settle with unopened pots.");
        var lastPlantPot = FindPot(board, camera, pot => pot.thePlantType >= 0).Pot;
        for (int remaining = initialCount - 2; remaining > 1; remaining--)
        {
            var next = FindPot(board, camera, pot => pot != lastPlantPot);
            yield return Touch(input, next.Point, next.Point);
            int expectedRemaining = remaining - 1;
            yield return WaitFor(() => Lawnf.GetScaryPotNum(board) == expectedRemaining,
                "E27 every remaining pot opens through the lawn touch route", 3f);
            ResolveReleasedZombies(board);
        }
        Require(board.GetComponentInChildren<PrizeMgr>() == null,
            "E27 the last sealed plant pot still prevents premature victory.");

        var last = FindPot(board, camera, pot => pot == lastPlantPot);
        yield return Touch(input, last.Point, last.Point);
        yield return WaitFor(() => Lawnf.GetScaryPotNum(board) == 0,
            $"E27 the final plant pot opens through a lawn touch. {ScaryPotState(board)}", 3f);

        // Headless and exploding zombies can already be untargetable but still
        // completing their death sequence before the board may award victory.
        var trophy = board.GetComponentInChildren<PrizeMgr>();
        if (trophy == null)
        {
            Debug.Log($"[E27 SCARY POT] Waiting for enemy retirement. {ScaryPotState(board)}");
            float deadline = Time.realtimeSinceStartup + 12f;
            while (trophy == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                trophy = board.GetComponentInChildren<PrizeMgr>();
            }
        }
        Require(Lawnf.GetScaryPotNum(board) == 0 && trophy != null,
            $"E27 breaking the final plant pot with no enemies awards the real trophy. {ScaryPotState(board)}");
        capture("r24-scary-pot-cleared");
        yield return Touch(input, camera.WorldToScreenPoint(trophy.transform.position), camera.WorldToScreenPoint(trophy.transform.position));
        Require(GameAPP.clgLevelCompleted[(int)ChallengeLevel.ScaryPot],
            "E27 touching the trophy commits this challenge to the isolated profile.");
        yield return ReturnToTitle();
    }

    private static void ResolveReleasedZombies(Board board)
    {
        foreach (var zombie in Lawnf.GetAllZombies(board))
        {
            if (zombie == null || zombie.theStatus == 1 || zombie.isMindControlled) continue;
            bool dropsBigSun = zombie is GoldBungiZombie;
            int before = dropsBigSun ? CountBigSun(board) : 0;
            zombie.Die(1);
            if (dropsBigSun)
                Require(CountBigSun(board) >= before + 4,
                    "E27 the revealed Gold Bungi Zombie drops its four collectible Big Suns on death.");
        }
    }

    private static string ScaryPotState(Board board)
    {
        var pots = board.griditemArray.Where(entry => entry != null).Select(entry => entry.GetComponent<ScaryPot>())
            .Where(pot => pot != null)
            .Select(pot => $"{pot.theItemType}@{pot.theItemColumn},{pot.theItemRow}:plant={pot.thePlantType}:zombie={pot.theZombieType}");
        var zombies = Lawnf.GetAllZombies(board)
            .Select(zombie => $"{zombie.theZombieType}:{zombie.theStatus}:{zombie.theHealth:0.##}:{zombie.isMindControlled}");
        return $"potCount={Lawnf.GetScaryPotNum(board)} status={GameAPP.theGameStatus} awarded={board.droppedAwardOrOver} "
            + $"trackedPots=[{string.Join(", ", pots)}] cachedHostiles={board.theCurrentNumOfZombieUncontroled} "
            + $"trackedZombies(id:status:hp:controlled)=[{string.Join(", ", zombies)}]";
    }

    private static int CountBigSun(Board board)
    {
        return board.coinArray.Count(drop => drop != null && drop.TryGetComponent<Coin>(out var coin)
            && coin.theCoinType == (int)ItemType.BigSun);
    }

    private static (ScaryPot Pot, Vector2 Point) FindPot(Board board, Camera camera, Predicate<ScaryPot> accepts)
    {
        Physics2D.SyncTransforms();
        foreach (var pot in board.GetComponentsInChildren<ScaryPot>())
        {
            if (!accepts(pot)) continue;
            var collider = pot.GetComponentInChildren<Collider2D>();
            if (collider == null || !collider.isActiveAndEnabled) continue;
            var point = (Vector2)camera.WorldToScreenPoint(collider.bounds.center);
            if (!camera.pixelRect.Contains(point) || TouchSkillRouter.IsPointerOverUI(22, point, out _)) continue;
            var firstPot = Physics2D.OverlapPointAll(collider.bounds.center)
                .Select(hit => hit.GetComponentInParent<ScaryPot>()).FirstOrDefault(hit => hit != null);
            if (firstPot == pot) return (pot, point);
        }
        throw new InvalidOperationException("E27 needs a reachable authored Scary Pot with the requested contents.");
    }

    private static IEnumerator VerifyConveyor(Camera camera, Port41Round20TouchInput input, Action<string> capture)
    {
        yield return ReturnToTitle();
        const AdvantureLevel level = AdvantureLevel.Night_sub3;
        yield return EnterBattle(LevelType.StarAdvanture, (int)level, camera, input);
        var board = Board.Instance;
        var belt = board.theInGameUI.GetComponentInChildren<ConveyManager>();
        Require(board.boardTag.isConvey && belt != null && belt.isActiveAndEnabled,
            "E27 the Star Adventure Night conveyor activates its authored HUD.");
        yield return WaitFor(() => belt.cardsOnBelt.Any(card => card != null && card.isAvailable),
            "the running conveyor delivers an available packet");
        var packet = belt.cardsOnBelt.First(card => card != null && card.isAvailable);
        var graphic = packet.GetComponent<Graphic>();
        Require(packet.theSeedCost == 0 && AdvantureConfig.GetConveyPlants(level).Contains(packet.thePlantType)
            && graphic != null && graphic.isActiveAndEnabled, "E27 the real packet is free and belongs to the Night strategy pool.");

        Canvas.ForceUpdateCanvases();
        Vector2 start = RectTransformUtility.WorldToScreenPoint(camera,
            graphic.rectTransform.TransformPoint(graphic.rectTransform.rect.center));
        Require(TouchSkillRouter.IsPointerOverUI(22, start, out var hit)
            && hit != null && hit.GetComponentInParent<CardUI>() == packet,
            "E27 the moving conveyor packet receives the touch at its own slot.");
        var viewport = camera.GetComponent<BoardViewportController>();
        Vector2 destination = default;
        const int column = 2, row = 2;
        Require(viewport != null && viewport.TryCellToScreen(column, row, out destination),
            "E27 the conveyor drop point resolves through the production lawn layout.");
        int seed = packet.theSeedType;
        int sun = board.theSun;
        yield return Touch(input, start, destination);
        Require(!belt.cardsOnBelt.Contains(packet) && Mouse.Instance.theCardOnMouse == null
            && board.theSun == sun && Lawnf.GetAllPlants(board).Any(plant =>
                plant.thePlantType == seed && plant.thePlantColumn == column && plant.thePlantRow == row),
            "E27 dragging a Night packet onto the lawn plants the selected unit and consumes it without spending sun.");
        capture("r24-night-conveyor-planted");
        yield return ReturnToTitle();
    }

    private static IEnumerator Touch(Port41Round20TouchInput input, Vector2 start, Vector2 end)
    {
        try
        {
            input.Begin(start);
            yield return null;
            if (end != start)
            {
                input.Move(end);
                yield return null;
            }
            input.End(end);
            yield return null;
        }
        finally
        {
            input.Release();
        }
        yield return null;
    }
}
