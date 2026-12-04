using UnityEngine;

public class UltimateHypnoDoom : Plant
{
    private static readonly int[] Leaders = { 212, 223, 220 };
    private Zombie follower;

    protected override void Awake()
    {
        base.Awake();
        this.SetAttributeCountdown(1.5f);
    }

    public override void AttributeEvent()
    {
        if (board == null) return;
        Vector3 origin = shadow.transform.position;
        if (board.boardTag.rogueShooting)
        {
            ParticleManager.Instance?.SetParticle(11, origin + Vector3.up * 1.5f, thePlantRow);
            follower = board.createZombie.SetZombieWithMindControl(0, thePlantRow, 212, origin.x)?.GetComponent<Zombie>();
            if (follower != null) follower.onDeath += FollowerDied;
            return;
        }

        Die();
        ScreenShake.TriggerShake(0.15f);
        GameAPP.PlaySound(41);
        CreateParticle.SetParticle(115, origin, thePlantRow);
        int id = Leaders[Random.Range(0, Leaders.Length)];
        var spawn = board.createZombie.SetZombieWithMindControl(0, thePlantRow, id, origin.x);
        if (id == 223 && spawn != null && spawn.TryGetComponent(out UltimatePaperZombie professor))
            professor.SecondArmorFall();
    }

    private void FollowerDied(Zombie target)
    {
        follower = null;
        if (this != null) Die();
    }

    protected override void OnUpdate()
    {
        if (follower == null || board == null) return;
        follower.theOriginSpeed = this.GetAttributeSpeed() * 1.3f;
        if (Mouse.Instance != null && Mouse.Instance.thePlantOnGlove == gameObject)
        {
            follower.AdjustPosition(follower.gameObject, Mouse.Instance.WorldPointerPosition);
            follower.ChangeRow(Mouse.Instance.theMouseRow);
        }
        follower.attributeCount = this.GetShootingLevel();
        if (thePlantColumn != 0)
            board.createPlant.SetPlant(0, thePlantRow, thePlantType, gameObject);
    }

    public override void DieEventMustExecute(DieReason reason = DieReason.Default)
    {
        if (follower == null) return;
        follower.onDeath -= FollowerDied;
        follower.Die(2);
        follower = null;
    }
}
