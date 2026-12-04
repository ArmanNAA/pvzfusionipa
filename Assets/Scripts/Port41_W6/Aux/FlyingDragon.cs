using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class FlyingDragon : MonoBehaviour
{
    private int status;
    private float speed = 10f;
    private float moreX;
    private Animator anim;
    private SortingGroup sortingGroup;

    public Plant plant;
    public Board board;

    protected virtual void Start()
    {
        if (anim != null) anim.enabled = true;
        if (board == null) return;

        // The summoner supplies a world position, while the authored effect starts outside the lawn.
        Vector3 position = transform.position;
        position.x = ColumnX(0) - 3f;
        position.y = board.transform.position.y + 6f;
        transform.position = position;
    }

    public virtual void Die()
    {
        status = 2;
        Destroy(gameObject);
    }

    public virtual void PositionUpdate()
    {
        if (GameAPP.theGameStatus != 0) return;
        if (status == 2 || board == null || plant == null || plant.board != board || plant.thePlantHealth <= 0)
        {
            Die();
            return;
        }

        int row = plant.thePlantRow;
        if (sortingGroup != null) sortingGroup.sortingLayerName = $"bullet{board.VisualRow(row)}";
        Vector3 position = transform.position;
        float deltaTime = Time.deltaTime;
        float left = ColumnX(0);
        float targetX;

        if (status == 0)
        {
            moreX += 6f * deltaTime;
            speed -= 0.5f * deltaTime;
            targetX = left - 3f + moreX;
            if (position.x > left)
            {
                status = 1;
                speed += 3f;
                anim?.SetTrigger("shoot");
            }
        }
        else
        {
            int columns = board.SceneLayout?.Columns ?? board.boxType?.GetLength(0) ?? 9;
            targetX = ColumnX(Mathf.Max(0, columns - 1)) + 3f;
            if (position.x >= targetX - 0.1f)
            {
                Die();
                return;
            }
            speed += speed * deltaTime;
        }

        float groundY = board.SceneLayout?.HeightAtX(row, targetX)
            ?? (board == Board.Instance && Mouse.Instance != null
                ? Mouse.Instance.GetLandY(targetX, row)
                : plant.transform.position.y);
        var target = new Vector3(targetX, groundY + 0.8f, position.z);
        transform.SetPositionAndRotation(
            Vector3.MoveTowards(position, target, Mathf.Max(0f, speed) * deltaTime),
            Quaternion.Slerp(transform.rotation, Quaternion.identity, speed * deltaTime));
    }

    private float ColumnX(int column) =>
        board.SceneLayout?.WorldX(column) ?? (board == Board.Instance
            ? Lawnf.GetBoxXFromColumn(column)
            : -5.5f + column * 1.35f);

    protected virtual void Awake()
    {
        anim = GetComponent<Animator>();
        sortingGroup = GetComponent<SortingGroup>();
        status = 0;
    }

    protected virtual void Update()
    {
        PositionUpdate();
    }

    protected virtual void FixedUpdate()
    {
        if (GameAPP.theGameStatus != 0 || status != 1 || board == null || plant == null
            || plant.board != board || plant.thePlantHealth <= 0)
            return;

        Vector2 origin = (Vector2)transform.position - Vector2.up * 0.5f;
        foreach (var contact in Physics2D.OverlapCircleAll(origin, 1f))
        {
            var target = contact.GetComponentInParent<Zombie>();
            if (!IsHostile(target) || target.theZombieRow != plant.thePlantRow || !Lawnf.InLandStatus(target))
                continue;

            Vector2 position = (Vector2)target.transform.position + Vector2.up * 0.5f;
            ShowBlast(position, target.theZombieRow);
            GameAPP.PlaySound(40);
            PetPaper.NotifyCherryExplosion(board, position, target.theZombieRow, 2.5f, 1);

            var seen = new HashSet<Zombie>();
            foreach (var hit in Physics2D.OverlapCircleAll(position, 2.5f))
            {
                var zombie = hit.GetComponentInParent<Zombie>();
                if (IsHostile(zombie) && seen.Add(zombie))
                    zombie.TakeDamage(10, 450);
            }
            break;
        }
    }

    private void ShowBlast(Vector2 position, int row)
    {
        var prefab = GameAPP.particlePrefab?[(int)ParticleType.BombCloud]
            ?? GameAPP.GetParticlePrefab(ParticleType.BombCloud);
        if (prefab == null) return;

        var effect = Instantiate(prefab, position, Quaternion.identity, board.transform);
        if (effect.TryGetComponent<BombCherry>(out var prefabBlast))
            prefabBlast.enabled = false;

        int layerRow = board.VisualRow(row);
        foreach (var renderer in effect.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sortingLayerName = $"particle{layerRow}";
            renderer.sortingOrder += (layerRow + 1) * 100;
        }
    }

    private bool IsHostile(Zombie zombie) =>
        zombie != null && zombie.board == board && zombie.theHealth > 0f
        && zombie.theStatus != 1 && !zombie.isMindControlled;
}
