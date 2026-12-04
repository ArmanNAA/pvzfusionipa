using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Squash : Plant
{
    private bool isJump;
    private BoxCollider2D[] boxCols;
    private readonly HashSet<Zombie> hitTargets = new HashSet<Zombie>();

    protected Vector2 range = new Vector2(3f, 3f);

    private float startTime;
    private Vector2 startJumpPos;

    protected override void Start()
    {
        base.Start();
        boxCols = GetComponents<BoxCollider2D>();
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (isJump || anim == null || anim.speed == 0f || board == null || shadow == null)
            return;

        if (LittleSquashSummoner.IsBound(this))
            return;
        SquashUpdate();
    }

    protected virtual void SquashUpdate()
    {
        Vector2 position = shadow.transform.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(position + Vector2.right * 0.5f, range, 0f, zombieLayer);
        float nearest = float.MaxValue;
        targetZombie = null;
        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out Zombie zombie) || !CanTarget(zombie) || !CanJumpAt(zombie) || zombie.shadow == null ||
                !IsThrowLandStatus(zombie))
                continue;
            float distance = Mathf.Abs(zombie.shadow.transform.position.x - position.x);
            if (distance >= nearest) continue;
            nearest = distance;
            targetZombie = zombie;
        }

        if (targetZombie == null) return;
        isJump = true;
        startTime = Time.time;
        startJumpPos = targetZombie.shadow.transform.position;
        anim.SetTrigger(startJumpPos.x > position.x ? "lookright" : "lookleft");
        GameAPP.PlaySound(Random.Range(72, 74), 0.5f, 1f);
        isAshy = true;
        foreach (BoxCollider2D collider in boxCols)
            collider.enabled = false;

        if (Mouse.Instance != null && Mouse.Instance.thePlantOnGlove == gameObject)
        {
            Destroy(Mouse.Instance.theItemOnMouse);
            Mouse.Instance.theItemOnMouse = null;
            Mouse.Instance.thePlantTypeOnMouse = -1;
            Mouse.Instance.thePlantOnGlove = null;
        }
    }

    internal static bool IsThrowLandStatus(Zombie zombie)
    {
        switch ((ZombieStatus)zombie.theStatus)
        {
            case ZombieStatus.Pol_jump:
            case ZombieStatus.Dolphinrider_jump:
            case ZombieStatus.Flying:
            case ZombieStatus.Miner_digging:
            case ZombieStatus.Miner_rising:
            case ZombieStatus.Imp_fly:
            case ZombieStatus.Polo_bigJump:
            case ZombieStatus.Boss:
            case ZombieStatus.Bungi_down:
            case ZombieStatus.Bungi_up:
            case ZombieStatus.Bungi_awake:
                return false;
            default:
                return true;
        }
    }

    protected virtual bool CanJumpAt(Zombie zombie) => true;
    protected virtual bool PlaysImpactSound => true;
    protected virtual float JumpOffset => 0f;

    private bool CanTarget(Zombie zombie)
    {
        return zombie.board == board && zombie.theZombieRow == thePlantRow &&
            !zombie.IsAwaitingVisibleEntrance && !zombie.isMindControlled && zombie.theStatus != (int)ZombieStatus.Dying;
    }

    protected virtual void AttackZombie()
    {
        if (shadow == null || board == null) return;
        Vector2 position = shadow.transform.position;
        Collider2D[] hits = Physics2D.OverlapBoxAll(position, new Vector2(1f, 3f), 0f, zombieLayer);
        hitTargets.Clear();
        foreach (Collider2D hit in hits)
        {
            if (!hit.TryGetComponent(out Zombie zombie) || !CanTarget(zombie)) continue;
            switch ((ZombieStatus)zombie.theStatus)
            {
                case ZombieStatus.Pol_jump:
                case ZombieStatus.Dolphinrider_jump:
                case ZombieStatus.Flying:
                case ZombieStatus.Miner_digging:
                case ZombieStatus.Imp_fly:
                case ZombieStatus.Polo_bigJump:
                case ZombieStatus.Boss:
                case ZombieStatus.Bungi_wating:
                case ZombieStatus.Bungi_down:
                case ZombieStatus.Bungi_up:
                case ZombieStatus.Bungi_awake:
                    continue;
                default:
                    hitTargets.Add(zombie);
                    break;
            }
        }

        int damage = attackDamage;
        if (AdvantureData.GetResult(26, 1))
            damage += (int)(damage * 0.1f * hitTargets.Count);
        foreach (Zombie zombie in hitTargets)
            ActionOnZombie(zombie, damage);

        if (hitTargets.Count >= 5)
            AdvantureMission.TryAddCount(AdvantureLevel.Pool2);
        else if (hitTargets.Count == 0 && board.boardTag.isSquash && thePlantType != (int)MixData.PlantType.Squalour)
        {
            InGameText.Instance?.EnableText("你成功套路了一个窝瓜！", 3f);
            Lawnf.SetDroppedCard(position, MixData.PlantType.SquashPumpkin);
        }

        int column = board.SceneLayout?.NearestColumn(position.x) ?? Lawnf.GetColumnFromX(position.x);
        if (board.GetBoxType(column, thePlantRow) == BoxType.Water)
        {
            Vector2 splash = position - Vector2.up * 1.75f;
            Lawnf.SetWaterSplat(splash, Vector2.one * 0.3f, thePlantRow);
            GameAPP.PlaySound(75, 0.5f, 1f);
            Die((int)DieReason.BySelf);
        }
        else
        {
            if (PlaysImpactSound) GameAPP.PlaySound(74, 0.5f, 1f);
            ScreenShake.TriggerShake(0.05f);
        }
    }

    protected virtual void ActionOnZombie(Zombie zombie, int damage)
    {
        zombie.TakeSourcedDamage(DamageType.Squash, damage, (MixData.PlantType)thePlantType);
    }

    private IEnumerator MoveToZombie(Vector3 destination, float speed)
    {
        Vector3 start = shadow.transform.position;
        float distance = Vector2.Distance(start, destination);
        if (distance > 2f) speed *= distance / 2f;

        float duration = Vector3.Distance(start, destination) / speed;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = elapsed / duration;
            float eased = t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
            SetTransform(Vector3.Lerp(start, destination, eased));
            yield return null;
        }
        SetTransform(destination);
    }

    private void SetTransform(Vector3 position)
    {
        transform.position += position - shadow.transform.position;
    }

    protected virtual void AnimMove()
    {
        if (shadow == null || board == null) return;
        Destroy(shadow.GetComponent<SpriteRenderer>());
        transform.SetParent(board.transform);
        TryRemoveFromList();

        Vector2 position = shadow.transform.position;
        Vector2 destination = new Vector2(startJumpPos.x, position.y + 1.75f);
        if (targetZombie != null && targetZombie.shadow != null)
        {
            thePlantRow = targetZombie.theZombieRow;
            Vector2 currentTarget = targetZombie.shadow.transform.position;
            float elapsed = Time.time - startTime;
            float velocityX = elapsed > 0f ? (currentTarget.x - startJumpPos.x) / elapsed : 0f;
            destination = new Vector2(currentTarget.x + 0.5f * velocityX, currentTarget.y + 1.75f);
        }
        string layer = $"bullet{board.VisualRow(thePlantRow)}";
        if (TryGetComponent(out SortingGroup sortingGroup))
            sortingGroup.sortingLayerName = layer;
        else
            foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>())
                sprite.sortingLayerName = layer;
        StartCoroutine(MoveToZombie(new Vector3(destination.x + JumpOffset, destination.y, shadow.transform.position.z), 8f));
    }

    private void OnDrawGizmosSelected()
    {
        if (shadow == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(shadow.transform.position + Vector3.right * 0.5f, range);
    }
}
