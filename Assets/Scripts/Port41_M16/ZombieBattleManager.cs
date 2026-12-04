using UnityEngine;

public class ZombieBattleManager : MonoBehaviour
{
    public static ZombieBattleManager Instance;
    public Zombie controlledZombie;
    public int maxHealth = 1000;
    private Vector2Int zombieBox;
    private Board board;
    private bool lose;
    private float timer;
    private int? selectingPointer;
    private Vector2 pressPosition;

    private void Awake()
    {
        board = GetComponent<Board>();
        Instance = this;
        if (board == null) return;
        board.boardTag.zombieBattle = true;
        board.boardTag.disableSelectCard = true;
        board.boardTag.disableInInterlude = true;
        board.theSun = 0;
        board.timeUntilNextWave = 3f;
        maxHealth = GameAPP.theBoardLevel == (int)ChallengeLevel.ZombieBattle2 ? 5000 : 1000;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static void BindCard(IZECard card)
    {
        if (card == null) return;
        switch (card.theZombieType)
        {
            case 100: card.theZombieCost = 50; break;
            case 108:
            case 105: card.theZombieCost = 150; break;
            case 118: card.theZombieCost = 250; break;
            case 104:
            case 110: card.theZombieCost = 300; break;
            case 225:
            case 215: card.theZombieCost = 500; break;
            case 203: card.theZombieCost = 750; break;
        }
        card.onSetZombie -= JoinPlayer;
        card.onSetZombie += JoinPlayer;
    }

    private static void JoinPlayer(Zombie zombie)
    {
        if (zombie == null || zombie.isMindControlled || Instance == null || zombie.board != Instance.board) return;
        zombie.SetMindControl(true);
        var mouse = Mouse.Instance;
        if (mouse != null)
            mouse.MoveZombie(zombie, mouse.GetBoxXFromColumn(mouse.theMouseColumn), mouse.theMouseRow, force: true);
    }

    private Vector2 GetZombiePosition()
    {
        float x = Lawnf.GetBoxXFromColumn(zombieBox.x);
        return new Vector2(x, Mouse.Instance.GetLandY(x, zombieBox.y));
    }

    public void InitZombie()
    {
        if (CreateZombie.Instance == null || Mouse.Instance == null) return;
        zombieBox = Vector2Int.zero;
        var go = CreateZombie.Instance.SetZombieWithMindControl(0, 0, 100, GetZombiePosition().x);
        if (go != null && go.TryGetComponent<Zombie>(out controlledZombie))
        {
            controlledZombie.theHealth = controlledZombie.theMaxHealth = maxHealth;
            controlledZombie.theOriginSpeed = 1.3f;
            controlledZombie.AdjustPosition(go, GetZombiePosition());
        }
    }

    private void MoveBox(int column, int row)
    {
        if (column < 0 || column >= board.columnNum || row < 0 || row >= board.roadNum) return;
        zombieBox = new Vector2Int(column, row);
        controlledZombie.theZombieRow = row;
        UnitVisualEffectBridge.GetOrAdd(controlledZombie.gameObject).SetSortingLayerAndOrder($"zombie{board.VisualRow(row)}", 0);
    }

    public void SelectZombie(Zombie zombie)
    {
        if (controlledZombie == null || controlledZombie.theStatus == 1 || zombie == null
            || zombie.board != board || zombie.theStatus == 1 || !zombie.isMindControlled
            || zombie.theZombieType == controlledZombie.theZombieType || CreateZombie.Instance == null) return;
        var previous = controlledZombie;
        var go = CreateZombie.Instance.SetZombieWithMindControl(zombieBox.x, zombieBox.y, zombie.theZombieType,
            GetZombiePosition().x);
        if (go == null || !go.TryGetComponent<Zombie>(out var replacement)) return;
        replacement.theHealth = previous.theHealth;
        replacement.theMaxHealth = maxHealth;
        replacement.theFirstArmorHealth = replacement.theSecondArmorHealth = 0;
        replacement.theOriginSpeed = 1.3f;
        controlledZombie = replacement;
        ParticleManager.Instance?.SetParticle(11, previous.Position + Vector2.up * 0.5f, zombieBox.y);
        previous.Die(2);
    }

    private void ReadSelection()
    {
        if (!M16WorldPointer.CanPlay || Mouse.Instance == null || Mouse.Instance.theItemOnMouse != null
            || M16WorldPointer.TouchCount > 1)
        {
            selectingPointer = null;
            return;
        }
        if (!selectingPointer.HasValue)
        {
            if (M16WorldPointer.TryGetPressedLawnPointer(out int id, out pressPosition)) selectingPointer = id;
            return;
        }
        int pointer = selectingPointer.Value;
        if (!M16WorldPointer.TryRead(pointer, out var screen, out var phase) || phase == TouchPhase.Canceled
            || (screen - pressPosition).sqrMagnitude > RetinaPointerInput.TapRadius * RetinaPointerInput.TapRadius)
        {
            selectingPointer = null;
            return;
        }
        if (phase != TouchPhase.Ended) return;
        selectingPointer = null;
        if (!M16WorldPointer.CanBeginOnLawn(pointer, screen)
            || !M16WorldPointer.TryToWorld(Camera.main, screen, 0f, out var world)) return;
        foreach (var collider in Physics2D.OverlapPointAll(world))
        {
            var zombie = collider.GetComponentInParent<Zombie>();
            if (zombie == null || !zombie.isMindControlled || zombie.theStatus == 1 || zombie == controlledZombie) continue;
            SelectZombie(zombie);
            break;
        }
    }

    private void Start() => InitZombie();

    private void Update()
    {
        if (board == null || board.droppedAwardOrOver || GameAPP.theGameStatus != 0)
        {
            selectingPointer = null;
            return;
        }
        if (controlledZombie == null || controlledZombie.theStatus == 1)
        {
            selectingPointer = null;
            if (!lose)
            {
                lose = true;
                timer = 10f;
                InGameText.Instance?.ShowText("你失去了你的僵尸，将在10秒后复活", 3f);
            }
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                InitZombie();
                if (controlledZombie == null || controlledZombie.theStatus == 1) return;
                lose = false;
                InGameText.Instance?.ShowText("你的僵尸复活了！", 3f);
            }
            return;
        }

        ReadSelection();
        if (GameAPP.GetKeyDown(KeyCode.W)) MoveBox(zombieBox.x, zombieBox.y - 1);
        else if (GameAPP.GetKeyDown(KeyCode.S)) MoveBox(zombieBox.x, zombieBox.y + 1);
        else if (GameAPP.GetKeyDown(KeyCode.A)) MoveBox(zombieBox.x - 1, zombieBox.y);
        else if (GameAPP.GetKeyDown(KeyCode.D)) MoveBox(zombieBox.x + 1, zombieBox.y);
        controlledZombie.AdjustPosition(controlledZombie.gameObject, GetZombiePosition());
    }
}
