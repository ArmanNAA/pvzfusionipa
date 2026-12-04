using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class BallLauncher : MonoBehaviour
{
    public GameObject ballPrefab;
    public Transform topPoint;
    public Transform bottomPoint;
    public readonly List<BrickBall> balls = new List<BrickBall>();
    public float launchSpeed = 10f;

    private bool waiting;

    private void Start()
    {
        if (launchSpeed <= 0f) launchSpeed = 10f;
        if (Board.Instance?.SceneLayout?.Type == SceneType.MidMap)
            launchSpeed *= 1.5f;
        if (balls.Count == 0) CreateNewBall();
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != (int)GameAPP.GameStatus.InGame) return;

        balls.RemoveAll(ball => ball == null);
        if (balls.Count == 0 && !waiting)
        {
            waiting = true;
            Invoke(nameof(Supply), 3f);
        }

        foreach (var ball in balls)
        {
            if (!ball.isLaunched) LaunchBall(ball);
        }
    }

    private void Supply()
    {
        waiting = false;
        if (balls.Count == 0) CreateNewBall();
    }

    public void CreateNewBall(PlantType plantType = PlantType.WallNut)
    {
        TryCreateNewBall(plantType);
    }

    internal bool TryCreateNewBall(PlantType plantType)
    {
        Vector3 position = transform.position + Vector3.right * 0.5f;
        Transform parent = Board.Instance != null ? Board.Instance.transform : transform.parent;
        GameObject instance;
        if (ballPrefab != null && plantType == PlantType.WallNut)
        {
            instance = Instantiate(ballPrefab, position, Quaternion.identity, parent);
        }
        else
        {
            var portrait = ZombiePreview.FindPortrait(GameAPP.prePlantPrefab[(int)plantType])
                ?? ZombiePreview.FindPortrait(GameAPP.plantPrefab[(int)plantType]);
            if (portrait == null && plantType != PlantType.WallNut) return false;

            instance = new GameObject($"BrickBall_{(int)plantType}");
            instance.transform.SetParent(parent);
            instance.transform.position = position;
            if (portrait != null)
            {
                var renderer = instance.AddComponent<SpriteRenderer>();
                renderer.sprite = portrait.sprite;
                renderer.sortingOrder = 30;
            }
        }

        // The authored Paddle can reference a preview with no physics components.
        if (!instance.TryGetComponent<Collider2D>(out _))
        {
            var hitbox = instance.AddComponent<CircleCollider2D>();
            hitbox.sharedMaterial = Resources.Load<PhysicsMaterial2D>("board/game/brickgame/paddle");
        }
        if (!instance.TryGetComponent<Rigidbody2D>(out var body))
            body = instance.AddComponent<Rigidbody2D>();
        if (!instance.TryGetComponent<BrickBall>(out var ball))
            ball = instance.AddComponent<BrickBall>();

        if (ball.rb == null)
        {
            body.gravityScale = 0f;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            ball.rb = body;
        }
        ball.thePlantType = (int)plantType;
        ball.paddle = transform;
        instance.transform.localScale *= 0.7f;
        balls.Add(ball);
        waiting = false;
        CancelInvoke(nameof(Supply));
        return true;
    }

    private void LaunchBall(BrickBall ball)
    {
        if (ball.rb == null) return;
        ball.rb.isKinematic = false;
        ball.rb.velocity = Vector2.right * launchSpeed;
        ball.speed = launchSpeed;
        ball.isLaunched = true;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.contactCount == 0 || !collision.gameObject.TryGetComponent<BrickBall>(out var ball)
            || ball.rb == null || topPoint == null || bottomPoint == null) return;

        float fraction = Mathf.InverseLerp(bottomPoint.position.y, topPoint.position.y, collision.GetContact(0).point.y);
        ball.rb.velocity = new Vector2(1f, 2f * fraction - 1f).normalized * launchSpeed;
    }
}
