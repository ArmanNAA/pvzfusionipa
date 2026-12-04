using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class FlagGameManager : MonoBehaviour
{
    private sealed class FlagState
    {
        public ContestedFlag Flag;
        public BoxCollider2D CaptureTrigger;
        public SpriteRenderer FallbackMarker;
        public float SummonTimer = 60f;
        public float LevelUpTimer;
        public int Level;
    }

    private static readonly int[] ReinforcementTypes = { 0, 2, 4, 9, 109, 15, 35 };
    private static readonly Vector2 CaptureSize = new Vector2(0.83585f, 1.89285f);
    private static readonly Vector2 CaptureOffset = new Vector2(0.41702f, 0.929f);
    private static readonly ContactFilter2D CaptureFilter = new ContactFilter2D { useTriggers = true };
    private readonly List<FlagState> flags = new List<FlagState>();
    private readonly List<Collider2D> contacts = new List<Collider2D>();
    private readonly HashSet<Zombie> occupants = new HashSet<Zombie>();
    private float timer = 1f;

    public Board board;

    private bool IsPlaying => board != null && board == Board.Instance && !board.over
        && GameAPP.theGameStatus == 0;

    internal void Bind(Board owner)
    {
        if (board != owner && flags.Count > 0) End();
        board = owner;
        enabled = true;
        SetFlags();
    }

    private void Start()
    {
        if (board == null) board = GetComponent<Board>();
        SetFlags();
    }

    private void SetFlags()
    {
        if (board == null || flags.Count != 0) return;
        var asset = Resources.Load<GameObject>("items/ContestedFlag");
        var prefab = asset != null ? asset.GetComponent<ContestedFlag>() : null;
        var fallbackSprite = prefab == null
            ? Resources.Load<Sprite>("zombies/zombie_football/flagfootball/Zombie_flag1")
            : null;
        int column = board.columnNum / 2;
        for (int row = 0; row < board.rowNum; row++)
        {
            ContestedFlag flag = prefab == null ? ContestedFlag.SetFlag(board, column, row)
                : CreateAuthoredFlag(prefab, column, row);

            // This board owns capture and spawning for both the authored and fallback objects.
            flag.enabled = false;
            var state = new FlagState { Flag = flag, CaptureTrigger = flag.GetComponent<BoxCollider2D>() };
            if (flag.TryGetComponent<SortingGroup>(out var sorting))
                sorting.sortingLayerName = $"plant{row}";
            if (fallbackSprite != null)
            {
                state.FallbackMarker = flag.gameObject.AddComponent<SpriteRenderer>();
                state.FallbackMarker.sprite = fallbackSprite;
                state.FallbackMarker.sortingOrder = 9999;
            }

            SetTeam(state, Team.AI);
            flags.Add(state);
        }
    }

    private ContestedFlag CreateAuthoredFlag(ContestedFlag prefab, int column, int row)
    {
        float x = Mouse.Instance != null ? Mouse.Instance.GetBoxXFromColumn(column) : Lawnf.GetBoxXFromColumn(column);
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, row) : Lawnf.GetBoxYFromRow(row);
        var flag = Instantiate(prefab, new Vector3(x, y, 0f), Quaternion.identity, board.transform);
        flag.board = board;
        flag.theColumn = column;
        flag.theRow = row;
        return flag;
    }

    private void FixedUpdate()
    {
        if (!IsPlaying) return;
        foreach (var state in flags)
        {
            ContestedFlag flag = state.Flag;
            if (flag == null) continue;
            contacts.Clear();
            occupants.Clear();
            flag.zombies.Clear();
            flag.hypnoZombies.Clear();
            if (state.CaptureTrigger != null)
                state.CaptureTrigger.OverlapCollider(CaptureFilter, contacts);
            else
                Physics2D.OverlapBox((Vector2)flag.transform.position + CaptureOffset, CaptureSize, 0f,
                    CaptureFilter, contacts);

            foreach (var contact in contacts)
            {
                if (!contact.TryGetComponent<Zombie>(out var zombie) || zombie.board != board
                    || zombie.theStatus == 1 || zombie.theZombieRow != flag.theRow || !occupants.Add(zombie))
                    continue;
                if (zombie.isMindControlled) flag.hypnoZombies.Add(zombie);
                else flag.zombies.Add(zombie);
            }

            int advantage = flag.hypnoZombies.Count - flag.zombies.Count;
            if (advantage == 0) continue;
            Team team = advantage > 0 ? Team.Player : Team.AI;
            if (flag.team != (int)team) SetTeam(state, team);
        }
    }

    private static void SetTeam(FlagState state, Team team)
    {
        state.Level = 0;
        state.LevelUpTimer = 0f;
        ContestedFlag flag = state.Flag;
        flag.team = (int)team;
        bool player = team == Team.Player;
        if (flag.plantFlag != null) flag.plantFlag.SetActive(player);
        if (flag.zombieFlag != null) flag.zombieFlag.SetActive(!player);
        if (state.FallbackMarker != null)
            state.FallbackMarker.color = player ? new Color32(115, 255, 145, 255) : Color.white;
    }

    private void Update()
    {
        if (!IsPlaying) return;
        float elapsed = Time.deltaTime;
        float score = 0f;
        var creator = board.createZombie;
        AdjustLaneSpeeds();
        foreach (var state in flags)
        {
            ContestedFlag flag = state.Flag;
            if (flag == null) continue;
            bool player = flag.team == (int)Team.Player;
            score += player ? 1f : -1f;

            state.SummonTimer -= elapsed;
            if (state.SummonTimer < 0f && creator != null)
            {
                state.SummonTimer = 30f;
                int type = ReinforcementTypes[state.Level];
                var position = flag.transform.position;
                if (player)
                    creator.SetZombieWithMindControl(flag.theColumn, flag.theRow, type, position.x);
                else
                    creator.SetZombie(flag.theColumn, flag.theRow, type, position.x);
                CreateParticle.SetParticle(ParticleType.RandomCloud, position + Vector3.up * 0.5f, flag.theRow);
            }

            state.LevelUpTimer += elapsed;
            while (state.LevelUpTimer >= 60f && state.Level < ReinforcementTypes.Length - 1)
            {
                state.LevelUpTimer -= 60f;
                state.Level++;
            }
        }

        timer -= elapsed;
        if (timer >= 0f) return;
        timer = 1f;
        if (score != 0f) board.GetPoint(score);
        if (board.thePoints < 1000f || board.droppedAwardOrOver) return;
        if (Lawnf.SetAward(board, Vector2.zero, true) == null) return;
        board.boardTag.disableSummonZombie = true;
        board.droppedAwardOrOver = true;
        board.over = true;
    }

    private void AdjustLaneSpeeds()
    {
        foreach (var instance in board.zombieArray)
        {
            if (instance == null || !instance.TryGetComponent<Zombie>(out var zombie)
                || zombie.theStatus == 1 || (uint)zombie.theZombieRow >= (uint)flags.Count)
                continue;
            var flag = flags[zombie.theZombieRow].Flag;
            if (flag == null || zombie.isMindControlled != (flag.team == (int)Team.Player)) continue;
            bool player = zombie.isMindControlled;
            if (player && zombie.theOriginSpeed < 2f) zombie.theOriginSpeed *= 2f;
            if (!player && zombie.theOriginSpeed > 2f) zombie.theOriginSpeed *= 0.5f;
        }
    }

    internal void End()
    {
        enabled = false;
        foreach (var state in flags)
        {
            var flag = state.Flag;
            if (flag == null) continue;
            flag.gameObject.SetActive(false);
            Destroy(flag.gameObject);
        }
        flags.Clear();
        contacts.Clear();
        occupants.Clear();
        timer = 1f;
        board = null;
    }

    private void OnDestroy() => End();
}
