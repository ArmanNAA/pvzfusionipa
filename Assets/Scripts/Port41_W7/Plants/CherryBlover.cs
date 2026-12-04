using UnityEngine;

public class CherryBlover : Plant
{
    private Transform head;
    private Vector3 headOriginalPosition;
    private int launchColumn;
    private int launchRow;

    protected override void Awake()
    {
        base.Awake();
        isFly = true;
        head = transform.Find("Head");
        if (head != null) headOriginalPosition = head.localPosition;
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive() && targetZombie == null && attributeCountdown <= 0f)
            AttackUpdate();
    }

    protected override void Update()
    {
        base.Update();
        if (GameAPP.theGameStatus == 0 && this.IsPlantActive()) MoveUpdate();
    }

    public virtual void AttackUpdate()
    {
        if (board == null || head == null) return;

        launchColumn = thePlantColumn;
        launchRow = thePlantRow;
        Vector2 center = transform.position + Vector3.up * 0.6f;
        foreach (var hit in Physics2D.OverlapCircleAll(center, 3f, zombieLayer))
        {
            if (BulletHitFilter.TryResolveZombie(hit, out Zombie candidate) && CanTarget(candidate))
                targetZombie = candidate;
        }
    }

    public virtual void MoveUpdate()
    {
        if (head == null) return;
        float fraction = Time.deltaTime * 5f;
        if (targetZombie == null || launchColumn != thePlantColumn || launchRow != thePlantRow
            || !CanTarget(targetZombie) || !BulletHitFilter.TryGetAimPoint(targetZombie, out var aim))
        {
            targetZombie = null;
            head.localPosition += (headOriginalPosition - head.localPosition) * fraction;
            if (Vector2.Distance(head.localPosition, headOriginalPosition) < 0.5f)
                head.localPosition = headOriginalPosition;
            return;
        }

        Vector3 destination = new Vector3(aim.x, aim.y, head.position.z);
        head.position += (destination - head.position) * fraction;
        if (Vector2.Distance(head.position, aim) < 0.5f)
            Explode();
    }

    public virtual void Explode()
    {
        if (board == null || head == null || targetZombie == null) return;

        int row = targetZombie.theZombieRow;
        targetZombie = null;
        this.SetAttributeCountdown(15f);
        var blast = board.boardAction.CreateConfiguredCherryBlast(head.position, row, CherryBombType.Bullet,
            attackDamage, (MixData.PlantType)thePlantType);
        blast?.Detonate();
    }

    public override void OnMove(int originalColumn, int originalRow, int newColumn, int newRow)
    {
        targetZombie = null;
    }

    private bool CanTarget(Zombie candidate)
    {
        return candidate != null && candidate.board == board && Mathf.Abs(candidate.theZombieRow - thePlantRow) <= 1
            && BulletHitFilter.CanHitGroundZombie(candidate) && candidate.theStatus != (int)ZombieStatus.Bungi_wating;
    }
}
