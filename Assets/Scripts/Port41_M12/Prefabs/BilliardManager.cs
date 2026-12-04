using System.Collections.Generic;
using UnityEngine;

public class BilliardManager : MonoBehaviour
{
    public static BilliardManager Instance;
    public List<GameObject> prefabs = new List<GameObject>();
    public BilliardBall whiteBall;
    public BilliardRod billiardRod;
    public List<BilliardBall> billiardBalls = new List<BilliardBall>();

    private Board board;

    private void Awake()
    {
        board = GetComponentInParent<Board>();
        if (billiardRod != null) billiardRod.Bind(this);
    }

    private void OnEnable() => Instance = this;

    private void Start()
    {
        if (billiardRod != null) billiardRod.gameObject.SetActive(false);
        if (billiardBalls.Exists(ball => ball != null && ball != whiteBall)) return;

        switch ((ChallengeLevel)GameAPP.theBoardLevel)
        {
            case ChallengeLevel.BilliardBall2:
                SetBall(6, 0, 4);
                SetBall(6, 1, 1);
                SetBall(6, 2, 3);
                SetBall(6, 3, 2);
                SetBall(6, 4, 5);
                break;
            case ChallengeLevel.BilliardBall3:
                SetBall(9, 2, 4);
                SetBall(10, 1, 5);
                SetBall(10, 2, 1);
                SetBall(10, 3, 2);
                SetBall(11, 0, 3);
                SetBall(11, 1, 4);
                SetBall(11, 2, 5);
                SetBall(11, 3, 1);
                SetBall(11, 4, 2);
                break;
            default:
                SetBall(6, 1, 1);
                SetBall(6, 2, 3);
                SetBall(6, 3, 2);
                break;
        }
    }

    public BilliardBall SetBall(int theColumn, int theRow, int theBallType)
    {
        float x = Lawnf.GetBoxXFromColumn(theColumn);
        float y = Mouse.Instance != null ? Mouse.Instance.GetLandY(x, theRow) : Lawnf.GetBoxYFromRow(theRow);
        Vector3 pos = new Vector3(x, y, 0f);
        GameObject go;
        if (prefabs != null && theBallType >= 0 && theBallType < prefabs.Count && prefabs[theBallType] != null)
            go = Instantiate(prefabs[theBallType], pos, Quaternion.identity, transform);
        else
        {
            go = new GameObject($"BilliardBall_{theBallType}", typeof(CircleCollider2D), typeof(Rigidbody2D));
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
        }
        if (!go.TryGetComponent<BilliardBall>(out var ball))
            ball = go.AddComponent<BilliardBall>();
        ball.theBallType = theBallType;
        if (!billiardBalls.Contains(ball)) billiardBalls.Add(ball);
        return ball;
    }

    private void Update()
    {
        if (billiardRod == null) return;
        RodUpdate();
        if (billiardRod.isActiveAndEnabled) billiardRod.OnUpdate();
    }

    private void RodUpdate()
    {
        if (billiardRod == null) return;
        bool ready = M16WorldPointer.CanPlay && !TouchSkillRouter.ModalOpen && CanAim;
        if (billiardRod.gameObject.activeSelf != ready)
            billiardRod.gameObject.SetActive(ready);
    }

    internal bool CanAim
    {
        get
        {
            if (!isActiveAndEnabled || board == null || board != Board.Instance || board.over
                || whiteBall == null || whiteBall.rb == null || IsMoving(whiteBall)) return false;
            foreach (var ball in billiardBalls)
                if (IsMoving(ball)) return false;
            return true;
        }
    }

    private static bool IsMoving(BilliardBall ball) =>
        ball != null && ball.rb != null && ball.rb.velocity.sqrMagnitude > 0.04f;

    private void OnDisable()
    {
        if (billiardRod != null) billiardRod.CancelAim();
        if (Instance == this) Instance = null;
    }
}
