using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41Round24RogueTreasureTests;

public static class Port41Round25EveTests
{
    public static void Run()
    {
        var hud = Resources.Load<GameObject>("ui/prefabs/IZBottomMenu");
        Require(hud != null && hud.TryGetComponent<IZBottomMenu>(out var bottom)
            && bottom.eveModeButton != null && bottom.newEveModeButton != null
            && hud.TryGetComponent<EveManager>(out _), "the packaged IZ panel binds both Eve entrances to the authored controller");
    }

    public static IEnumerator RunLive(Camera camera, Port41Round20TouchInput input, Action<string> capture,
        bool exerciseTeamPicker = false)
    {
        string directory = Port41VerificationPaths.Scratch("port41-r25-eve-" + Guid.NewGuid().ToString("N"));
        using var profile = EvolutionSaveProfiles.UseTestDirectory(directory);
        float previousScale = Time.timeScale;
        try
        {
            yield return Port41Round23FullParityTests.ReturnToTitle();
            UIMgr.EnterIZEMenu();
            yield return Wait(() => GameObject.Find("IZ 1") != null, "the authored IZ level list");
            yield return Tap(camera, input, GameObject.Find("IZ 1").GetComponent<TheButton>().HitGraphic);
            yield return Wait(() => Board.Instance?.isIZ == true && IZBottomMenu.Instance != null
                && GameAPP.theGameStatus == 0, "a playing IZ board with the authored bottom panel");
            var board = Board.Instance;
            var panel = IZBottomMenu.Instance;
            yield return null;
            yield return Tap(camera, input, MethodAction(panel, "EveMode"));
            var eve = EveManager.Instance;
            Require(eve != null && eve.gameUpdate != null && board.isEveStarted
                && Lawnf.GetAllPlants(board).Count > 0, "the Eve touch initializes a live defense and active round manager");

            // Watch the normal countdown/update paths with an accelerated clock.
            Time.timeScale = 8f;
            yield return Wait(() => Lawnf.GetAllZombies(board).Any(zombie => zombie != null && !zombie.isMindControlled
                && camera.WorldToViewportPoint(zombie.transform.position).x < .99f), "a real Eve combat spawn inside the viewport");
            Time.timeScale = previousScale;
            capture?.Invoke("r25-eve-wave");

            yield return Tap(camera, input, MethodAction(panel, "AutoGame"));
            Require(board.isAutoEve, "the real AutoEve button enables autoplay");
            var layout = EvolutionSaveProfiles.Current.LegacySaves().Load<IZData>("CustomIZ_EVE.json", out var source);
            Require(source == JsonSaveSource.Primary && layout.plants.Count > 0,
                "AutoEve saves the real active formation into the isolated profile");
            int round = eve.newEveData.round;
            float gameScale = Time.timeScale;
            Time.timeScale = 14f;
            try
            {
                yield return Wait(() => eve.newEveData.round > round, "natural Eve round settlement");
            }
            finally
            {
                Time.timeScale = gameScale;
            }
            Require(Board.Instance == board && eve.gameUpdate != null && eve.newEveData.points.Sum() > 0
                && Object.FindObjectOfType<EveBuffMenu>() == null,
                "AutoEve awards row scores and restarts on the same board without stale legacy restart");
            capture?.Invoke("r25-eve-auto-settlement");
            yield return Tap(camera, input, MethodAction(panel, "AutoGame"));
            Require(!board.isAutoEve, "the authored AutoEve button turns autoplay back off");

            yield return Tap(camera, input, MethodAction(panel, "NewEveMode"));
            var teamControls = panel.transform.Find("NewEveOptions");
            Require(eve.newEve && teamControls != null && teamControls.gameObject.activeInHierarchy
                && Object.FindObjectOfType<EveBuffMenu>() == null,
                "New Eve waits at the authored team controls before opening the buff picker");
            int selectedRow = exerciseTeamPicker ? 2 : 0;
            var team = teamControls.Find($"Team{selectedRow + 1}")?.GetComponent<UIButton>();
            Require(team != null, "the authored New Eve team control is bound");
            yield return Tap(camera, input, team.HitGraphic);
            Require(eve.newEveData.selectedRow == selectedRow && Object.FindObjectOfType<EveBuffMenu>() == null,
                "touch selects the intended team and leaves buff selection awaiting confirmation");
            if (exerciseTeamPicker) capture?.Invoke("r25-eve-team-picker");
            yield return Tap(camera, input, MethodAction(panel, "SelectConfirm"));
            yield return Wait(() => Object.FindObjectOfType<EveBuffMenu>() != null, "New Eve's authored buff selection");
            yield return null;
            var menu = Object.FindObjectOfType<EveBuffMenu>();
            var option = menu.windows.First(window => window != null && window.isActiveAndEnabled && window.Interactable);
            var buff = option.buffType;
            Require(eve.gameUpdate == null && Time.timeScale == 0f && menu.quitButton != null
                && !menu.quitButton.activeInHierarchy,
                "New Eve's choice pauses combat while the player selects");
            capture?.Invoke("r25-eve-buff-selection");
            yield return Tap(camera, input, option.HitGraphic);
            yield return Wait(() => Object.FindObjectOfType<EveBuffMenu>() == null && eve.gameUpdate != null, "buff pick resumes real combat");
            Require(eve.newEveData.CheckBuff(buff, selectedRow) && Time.timeScale > 0f,
                "the committed buff persists in row state and combat resumes");
            Debug.Log("[E28 EVE] Authored entry, real wave, AutoEve on/off, round scoring, formation save and New Eve choice verified.");
        }
        finally
        {
            input.Release();
            Time.timeScale = previousScale;
            UIMgr.EnterMainMenu();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
        yield return null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[E28 EVE] " + message);
    }
}
