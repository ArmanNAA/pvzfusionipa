using Cysharp.Threading.Tasks;
using UnityEngine;

public partial class CreateZombie : MonoBehaviour
{
    public GameObject SetZombie(int row, int zombieType, float fX, bool withEffect)
        => SetZombie(0, row, zombieType, fX, false);

    public GameObject SetZombie(int row, ZombieType zombieType, float fX, bool withEffect)
        => SetZombie(0, row, (int)zombieType, fX, false);
}

public partial class InitBoard : MonoBehaviour
{
    private bool _preSelectApplied;
    private bool _battleCardsAdded;

    internal void CompleteDedicatedHudIntro()
    {
        if (_readySetPlantStarted || board == null || board != Board.Instance || !board.isIZ
            || theInGameUI == null || theInGameUI != board.theInGameUI || GameAPP.canvas == null
            || !theInGameUI.TryGetComponent<InGameUI_IZ>(out _))
            return;

        // The shared camera intro assumes that the mounted HUD has a plant bank.
        CancelInvoke(nameof(StartMoveRight));
        CancelInvoke(nameof(StartMoveLeft));
        CancelInvoke(nameof(ReadySetPlant));
        _readySetPlantStarted = true;
        theInGameUI.transform.SetParent(GameAPP.canvas.transform, false);
        InGameHudControls.Stretch((RectTransform)theInGameUI.transform);
        var camera = Camera.main;
        if (camera != null)
        {
            camera.transform.position = BoardViewportController.TryGetBattleCameraPosition(camera, out var frame)
                ? frame : new Vector3(0f, 0f, -200f);
        }
        StartCoroutine(DecreaseVolume());
        AddCard();
        AnimUIOver.CompleteIntro(board);
    }

    public void AddCard()
    {
        if (_battleCardsAdded || board == null) return;
        _battleCardsAdded = true;

        int type = GameAPP.theBoardType;
        int level = GameAPP.theBoardLevel;

        if (IsEndlessShootingLevel)
        {
            if (!board.TryGetComponent<EndlessShooting>(out var es))
                es = board.gameObject.AddComponent<EndlessShooting>();
            if (es.cardOnBank == null || es.cardOnBank.Count == 0) es.GetCards();
            foreach (var pt in es.cardOnBank)
                CreateCard((int)pt, shadow: true, quick: true, reuseExisting: false);
            return;
        }

        if (type == (int)LevelType.StarAdvanture && level == 10)
        {
            for (int i = 0; i < 14; i++)
            {
                var c = CreateCard(256, shadow: true, quick: true, reuseExisting: false);
                if (c != null) c.theSeedCost = 50;
            }
            return;
        }

        if (type == (int)LevelType.SkinLevel && level == 2)
        {
            int[] skin2 = { 1033, 13, 1053, 1122, 1168, 1179, 255, 4, 16, 5, 1185, 901, 14, 17 };
            foreach (int id in skin2) CreateCard(id, shadow: true, quick: true, reuseExisting: false);
            return;
        }

        if (type != (int)LevelType.Challenge) return;

        switch (level)
        {
            case (int)ChallengeLevel.DrawCards:
                CreateCard(FunctionCardType.Extract_single);
                CreateCard(FunctionCardType.Extract_ten);
                break;
            case (int)ChallengeLevel.Chess:
            {
                int[] chessCards = { 0, 23, 14, 5, 26, 3 };
                foreach (int id in chessCards)
                {
                    var c = CreateCard(id, shadow: true, quick: true, reuseExisting: false);
                    if (c != null) c.theSeedCost = 200;
                }
                var f = CreateCard((FunctionCardType)3, quick: true);
                if (f != null) f.theSeedCost = 100;
                break;
            }
            case (int)ChallengeLevel.ZombieBattle:
            {
                int[] zbZombies = { 100, 108, 118, 104, 105, 110 };
                foreach (int z in zbZombies) CreateCard((ZombieType)z, shadow: true);
                CreateCard(1229, shadow: true, quick: true, reuseExisting: false);
                CreateCard(1231, shadow: true, quick: true, reuseExisting: false);
                CreateCard(1230, shadow: true, quick: true, reuseExisting: false);
                break;
            }
            case (int)ChallengeLevel.ZombieBattle2:
            {
                int[] zb2Zombies = { 100, 108, 118, 104, 225, 203, 105, 110, 215 };
                foreach (int z in zb2Zombies) CreateCard((ZombieType)z, shadow: true);
                int[] zb2Plants = { 1229, 1231, 1230, 1205, 1176 };
                foreach (int id in zb2Plants) CreateCard(id, shadow: true, quick: true, reuseExisting: false);
                break;
            }
            case (int)ChallengeLevel.PlayerShooting:
            {
                if (CreateCard(FunctionCardType.PlayerExtractBuff) is SpecialCard draw)
                {
                    draw.theSeedCost = 100;
                    draw.d = 1f;
                    draw.onClickedThis = card =>
                    {
                        var manager = PlayerShootingManager.Instance;
                        if (manager == null || manager.board != board || manager.player == null ||
                            manager.ShowBuff() == null) return;
                        board.UseSun(card.theSeedCost);
                        card.theSeedCost += (int)(200f * card.d);
                        GameAPP.PlaySound(125, 0.5f, 1f);
                    };
                }
                if (CreateCard(FunctionCardType.PlayerUpgrade) is SpecialCard upgrade)
                {
                    upgrade.theSeedCost = 500;
                    upgrade.onClickedThis = card =>
                    {
                        var manager = PlayerShootingManager.Instance;
                        if (manager == null || manager.board != board || manager.player == null) return;
                        board.UseSun(card.theSeedCost);
                        manager.player.Upgrade();
                        card.theSeedCost += 1000;
                        if (card.theSeedCost > 30000) card.theSeedCost = 9999999;
                        GameAPP.PlaySound(125, 0.5f, 1f);
                    };
                }
                break;
            }
            case (int)ChallengeLevel.TreasureMiner:
            {
                for (int i = 0; i < 13; i++)
                {
                    var c = CreateCard(1296, shadow: true, quick: true, reuseExisting: false);
                    if (c != null) c.theSeedCost = 200;
                }
                break;
            }
            case (int)ChallengeLevel.DiamondRandom:
            {
                var present = CreateCard(256, shadow: true, quick: true, reuseExisting: false);
                if (present != null) present.fullCD = 7.5f;
                for (int i = 0; i < 13; i++)
                    CreateCard(227, shadow: true, quick: true, reuseExisting: false);
                break;
            }
            case (int)ChallengeLevel.PetBattleRandom:
            {
                CreateCard(245, shadow: true, quick: true, reuseExisting: false);
                CreateCard(227, shadow: true, quick: true, reuseExisting: false);
                CreateCard(229, shadow: true, quick: true, reuseExisting: false);
                CreateCard(240, shadow: true, quick: true, reuseExisting: false);
                for (int i = 0; i < 6; i++)
                {
                    var p = CreateCard(256, shadow: true, quick: true, reuseExisting: false);
                    if (p != null) p.theSeedCost = 200;
                }
                for (int i = 0; i < 5; i++)
                    CreateCard(250, shadow: true, quick: true, reuseExisting: false);
                break;
            }
        }
    }

    private void InitCamPos()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            if (IOSDisplayAdapter.UsesLetterbox && cam.orthographic && BoardViewportController.UsesStandardBattleFrame(board))
                cam.orthographicSize = IOSDisplayAdapter.BattleOrthoSize;
            cam.transform.position = BoardViewportController.TryGetBattleCameraPosition(cam, out var frame)
                ? new Vector3(frame.x - 1.25f, frame.y, -200f)
                : new Vector3(0f, 0f, -200f);
        }
        if (InGameUI.Instance?.Bottom != null && InGameUI.Instance.Bottom.TryGetComponent<RectTransform>(out var rt))
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, 0f);
    }

    public void InitMower()
    {
        var cm = board != null ? board.GetComponent<CreateMower>() : null;
        if (board != null && !board.boardTag.disableMower && cm != null)
        {
            cm.SetMowers(board.roadType);
            foreach (var m in board.mowerArray)
                if (m != null) m.SetActive(true);
        }
    }

    public void PreSelectCard()
    {
        if (_preSelectApplied || board == null) return;
        _preSelectApplied = true;

        if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null)
        {
            if (!board.boardTag.isConvey && !IsMaLiangLevel)
            {
                // A deck containing its target is already a fully authored trial bank.
                if (ld.LevelType == LevelType.Explore &&
                    (ld.PreselectCards == null || !ld.PreselectCards.Contains((MixData.PlantType)ld.LevelNumber)))
                {
                    if (MixData.TryGetParents(ld.LevelNumber, out int first, out int second))
                    {
                        PreSelectCardInternal(first, allowDuplicates: false);
                        PreSelectCardInternal(second, allowDuplicates: false);
                    }
                    PreSelectCardInternal(ld.LevelNumber, allowDuplicates: false);
                }
                if (ld.PreselectCards != null)
                {
                    foreach (var pt in ld.PreselectCards)
                    {
                        int? cost = ld.PlantCostOverrides != null && ld.PlantCostOverrides.TryGetValue((int)pt, out int c)
                            ? c : (int?)null;
                        PreSelectCardInternal((int)pt, allowDuplicates: true, overrideCost: cost);
                    }
                }
                if (ld.PreselectCards_zombie != null)
                {
                    // Super IZ's dedicated HUD already fills its authored bank during BindBoard.
                    var mountedCards = ld is GameLevel.SuperIZLevelData && theInGameUI != null
                        ? theInGameUI.GetComponentsInChildren<IZECard>(true) : null;
                    foreach (var zt in ld.PreselectCards_zombie)
                    {
                        if (mountedCards != null && System.Array.Exists(mountedCards, card => card.theZombieType == (int)zt))
                            continue;
                        var card = CreateCard(zt, shadow: false);
                        var stats = (ld as GameLevel.CustomLevelData)?.SerializedLevelData?.zombieStatOverrides?
                            .Find(entry => entry != null && entry.theZombieType == zt);
                        if (card != null && stats != null)
                        {
                            card.theZombieCost = stats.cost;
                            GameLevel.EventNodes.EventCardOperations.SetZombieCardCooldown(card, stats.cd, 0f);
                        }
                    }
                }
            }
            return;
        }

        int type = GameAPP.theBoardType;
        int level = GameAPP.theBoardLevel;

        if (type == (int)LevelType.Explore)
        {
            if (MixData.TryGetParents(level, out int pA, out int pB))
            {
                PreSelectCardInternal(pA, allowDuplicates: false);
                PreSelectCardInternal(pB, allowDuplicates: false);
            }
            PreSelectCardInternal(level, allowDuplicates: false);
            var exploreData = ExploreDataManager.GetLevelData((MixData.PlantType)level);
            if (exploreData?.usePlant != null)
            {
                foreach (var p in exploreData.usePlant)
                    PreSelectCardInternal((int)p, allowDuplicates: false);
            }
            return;
        }

        if (type == (int)LevelType.StarAdvanture)
        {
            if (InGameUIMgr.Instance == null || System.Array.TrueForAll(InGameUIMgr.Instance.cardOnBank, go => go == null))
                AdvantureConfig.PreSelectCard(this);
            return;
        }

        if (type == (int)LevelType.Advanture)
        {
            // Normal Adventure 1 and free-select rounds keep zero pre-selected cards.
            return;
        }

        if (type == (int)LevelType.Challenge)
        {
            switch (level)
            {
                case (int)ChallengeLevel.SuperCherryShooter:
                case (int)ChallengeLevel.SuperCherryShooter2:
                case (int)ChallengeLevel.SuperCherryShooter3:
                    PreSelect((MixData.PlantType)0);
                    PreSelect((MixData.PlantType)2);
                    break;
                case (int)ChallengeLevel.SuperChomper:
                case (int)ChallengeLevel.SuperChomper2:
                case (int)ChallengeLevel.SuperChomper3:
                    PreSelect((MixData.PlantType)0);
                    PreSelect((MixData.PlantType)3);
                    PreSelect((MixData.PlantType)5);
                    break;
                case (int)ChallengeLevel.SuperHypno:
                case (int)ChallengeLevel.SuperHypno2:
                case (int)ChallengeLevel.SuperHypno3:
                    PreSelect((MixData.PlantType)7);
                    PreSelect((MixData.PlantType)8);
                    PreSelect((MixData.PlantType)9);
                    break;
                case (int)ChallengeLevel.SuperFume:
                case (int)ChallengeLevel.SuperFume2:
                case (int)ChallengeLevel.SuperFume3:
                    PreSelect((MixData.PlantType)7);
                    PreSelect((MixData.PlantType)10);
                    PreSelect((MixData.PlantType)11);
                    break;
                case (int)ChallengeLevel.PuffTime:
                case (int)ChallengeLevel.PuffTime2:
                    PreSelect((MixData.PlantType)6);
                    break;
                case (int)ChallengeLevel.SuperTorch:
                    PreSelect((MixData.PlantType)18);
                    PreSelect((MixData.PlantType)16);
                    break;
                case (int)ChallengeLevel.SuperKelp:
                    PreSelect((MixData.PlantType)12);
                    PreSelect((MixData.PlantType)13);
                    PreSelect((MixData.PlantType)14);
                    PreSelect((MixData.PlantType)15);
                    break;
                case (int)ChallengeLevel.Column:
                    PreSelect((MixData.PlantType)0);
                    PreSelect((MixData.PlantType)1);
                    PreSelect((MixData.PlantType)3);
                    break;
                case (int)ChallengeLevel.SuperStar:
                    PreSelect((MixData.PlantType)20);
                    PreSelect((MixData.PlantType)23);
                    PreSelect((MixData.PlantType)25);
                    break;
                case (int)ChallengeLevel.SuperPumpkin:
                    PreSelect((MixData.PlantType)21);
                    PreSelect((MixData.PlantType)22);
                    PreSelect((MixData.PlantType)24);
                    PreSelect((MixData.PlantType)25);
                    break;
                case (int)ChallengeLevel.SuperMelon:
                    PreSelect((MixData.PlantType)26);
                    PreSelect((MixData.PlantType)28);
                    PreSelect((MixData.PlantType)32);
                    break;
                case (int)ChallengeLevel.SuperUmbrella:
                    PreSelect((MixData.PlantType)29);
                    PreSelect((MixData.PlantType)30);
                    break;
                case (int)ChallengeLevel.GoldMagnet:
                    PreSelect((MixData.PlantType)25);
                    PreSelect((MixData.PlantType)31);
                    break;
                case (int)ChallengeLevel.LookStar:
                    PreSelect((MixData.PlantType)23);
                    break;
                case (int)ChallengeLevel.Travel16:
                    PreSelect((MixData.PlantType)244);
                    PreSelect((MixData.PlantType)0);
                    PreSelect((MixData.PlantType)14);
                    PreSelect((MixData.PlantType)10);
                    PreSelect((MixData.PlantType)16);
                    break;
                case (int)ChallengeLevel.UltimateRandom2:
                    for (int i = 0; i < 5; i++) PreSelectCardInternal(256, allowDuplicates: true);
                    for (int i = 0; i < 5; i++) PreSelectCardInternal(250, allowDuplicates: true);
                    break;
                case (int)ChallengeLevel.HammerZombie:
                    PreSelectCardInternal(1173, allowDuplicates: false);
                    PreSelectCardInternal(1179, allowDuplicates: false, overrideCost: 100);
                    PreSelectCardInternal(239, allowDuplicates: false);
                    break;
                case (int)ChallengeLevel.HammerZombie2:
                    for (int i = 0; i < 3; i++) PreSelectCardInternal(1173, allowDuplicates: true);
                    for (int i = 0; i < 3; i++) PreSelectCardInternal(1179, allowDuplicates: true, overrideCost: 100);
                    for (int i = 0; i < 3; i++) PreSelectCardInternal(239, allowDuplicates: true);
                    PreSelectCardInternal(2, allowDuplicates: false, overrideCost: 0);
                    PreSelectCardInternal(10, allowDuplicates: false, overrideCost: 0);
                    PreSelectCardInternal(16, allowDuplicates: false, overrideCost: 0);
                    break;
                case (int)ChallengeLevel.SuperSpruce:
                    PreSelect((MixData.PlantType)36);
                    PreSelect((MixData.PlantType)38);
                    break;
                case (int)ChallengeLevel.BilliardBall2:
                case (int)ChallengeLevel.BilliardBall3:
                    PreSelect(MixData.PlantType.StarFruit);
                    PreSelect(MixData.PlantType.SuperStar);
                    PreSelect(MixData.PlantType.UltimateStar);
                    PreSelect(MixData.PlantType.ObsidianWallNut);
                    break;
                case (int)ChallengeLevel.BrickBall:
                case (int)ChallengeLevel.BrickEndless:
                case (int)ChallengeLevel.BrickBall2:
                    PreSelectCardInternal(1173, allowDuplicates: false);
                    PreSelectCardInternal(1179, allowDuplicates: false);
                    PreSelectCardInternal(1040, allowDuplicates: false);
                    PreSelectCardInternal(1147, allowDuplicates: false, overrideCost: 300);
                    PreSelectCardInternal(1006, allowDuplicates: false, overrideCost: 100);
                    PreSelectCardInternal(1003, allowDuplicates: false, overrideCost: 400);
                    PreSelectCardInternal(1189, allowDuplicates: false, overrideCost: 200);
                    break;
                case (int)ChallengeLevel.LookNut:
                    PreSelect((MixData.PlantType)3);
                    PreSelect((MixData.PlantType)18);
                    break;
                case (int)ChallengeLevel.MixBomb:
                    PreSelect((MixData.PlantType)244);
                    PreSelect((MixData.PlantType)0);
                    PreSelect((MixData.PlantType)14);
                    break;
            }
        }

        if (InGameUI.Instance != null)
        {
            foreach (var card in InGameUI.Instance.cards ?? new System.Collections.Generic.HashSet<CardUI>())
            {
                if (card == null) continue;
                if (TypeMgr.IsWaterPlant(card.theSeedType) && !board.IsPool) continue;
                if (card.preSelected && !card.isSelected)
                {
                    card.isSelected = true;
                    InGameUI.Instance.AddCardToBank(card);
                }
            }
        }
    }

    private void QuickInGame()
    {
        if (InGameText.Instance != null) InGameText.Instance.EnableText("准备就绪!", 1.5f);
        InitCamPos();
        ReadySetPlant();
    }

    public async UniTask HideBottom(bool quick = false)
    {
        if (InGameUI.Instance?.Bottom != null && InGameUI.Instance.Bottom.TryGetComponent<RectTransform>(out var rt))
        {
            float elapsed = 0f;
            Vector2 start = rt.anchoredPosition;
            Vector2 target = new Vector2(start.x, -300f);
            float dur = quick ? 0.01f : 0.25f;
            while (elapsed < dur && this != null)
            {
                elapsed += Time.deltaTime;
                rt.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / dur));
                await UniTask.Yield();
            }
            InGameUI.Instance.Bottom.SetActive(false);
        }
        else if (!quick) await UniTask.Delay(150);
    }

    private async UniTask HideSeedBank()
    {
        if (InGameUI.Instance?.SeedBank != null && InGameUI.Instance.SeedBank.TryGetComponent<RectTransform>(out var rt))
        {
            float elapsed = 0f;
            Vector2 start = rt.anchoredPosition;
            Vector2 target = new Vector2(start.x, 300f);
            while (elapsed < 0.2f && this != null)
            {
                elapsed += Time.deltaTime;
                rt.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / 0.2f));
                await UniTask.Yield();
            }
        }
        else await UniTask.Yield();
    }

    private async UniTask LeftMoveCamera(float during, bool volume)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 start = cam.transform.position;
            Vector3 target = new Vector3(0f, start.y, start.z);
            float dur = Mathf.Max(0.05f, during);
            float elapsed = 0f;
            while (elapsed < dur && this != null)
            {
                elapsed += Time.deltaTime;
                cam.transform.position = Vector3.Lerp(start, target, Mathf.Clamp01(elapsed / dur));
                await UniTask.Yield();
            }
        }
        InitCamPos();
    }

    public async void LookLawn()
    {
        try
        {
            await RightMoveCamera(0.25f);
            await WaitPlayerClick();
            await LeftMoveCamera(0.25f, false);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[InitBoard] LookLawn failed: {ex.Message}");
        }
    }

    private async UniTask RightMoveCamera(float during)
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 start = cam.transform.position;
            Vector3 target = new Vector3(start.x + 2.5f, start.y, start.z);
            float dur = Mathf.Max(0.05f, during);
            float elapsed = 0f;
            while (elapsed < dur && this != null)
            {
                elapsed += Time.deltaTime;
                cam.transform.position = Vector3.Lerp(start, target, Mathf.Clamp01(elapsed / dur));
                await UniTask.Yield();
            }
        }
        else await UniTask.Delay(Mathf.RoundToInt(Mathf.Max(0f, during) * 1000f));
    }

    public async UniTask ShowBottom(bool quick = false)
    {
        if (InGameUI.Instance?.Bottom != null)
        {
            InGameUI.Instance.Bottom.SetActive(true);
            if (InGameUI.Instance.Bottom.TryGetComponent<RectTransform>(out var rt))
            {
                float elapsed = 0f;
                Vector2 start = rt.anchoredPosition;
                Vector2 target = new Vector2(start.x, 0f);
                float dur = quick ? 0.01f : 0.25f;
                while (elapsed < dur && this != null)
                {
                    elapsed += Time.deltaTime;
                    rt.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / dur));
                    await UniTask.Yield();
                }
            }
        }
        else if (!quick) await UniTask.Delay(150);
    }

    public async UniTask ShowSeedBank()
    {
        if (InGameUI.Instance?.SeedBank != null)
        {
            InGameUI.Instance.SeedBank.SetActive(true);
            if (InGameUI.Instance.SeedBank.TryGetComponent<RectTransform>(out var rt))
            {
                float elapsed = 0f;
                Vector2 start = rt.anchoredPosition;
                Vector2 target = new Vector2(start.x, 0f);
                while (elapsed < 0.2f && this != null)
                {
                    elapsed += Time.deltaTime;
                    rt.anchoredPosition = Vector2.Lerp(start, target, Mathf.Clamp01(elapsed / 0.2f));
                    await UniTask.Yield();
                }
            }
        }
        else await UniTask.Yield();
    }

    private async UniTask WaitPlayerClick()
    {
        float t = 0f;
        while (t < 0.2f && !Input.GetMouseButtonDown(0))
        {
            t += Time.deltaTime;
            await UniTask.Yield();
        }
    }

    private async UniTask WaitPlayerSelect()
    {
        await UniTask.Yield();
    }
}
