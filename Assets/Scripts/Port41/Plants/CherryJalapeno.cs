using UnityEngine;

public class CherryJalapeno : Plant
{
    private bool launched;

    protected override void Awake()
    {
        base.Awake();
        attributeCountdown = 1f;
    }

    protected override void Start()
    {
        base.Start();
        GameAPP.PlaySound(39, .5f);
    }

    public override void AttributeEvent()
    {
        launched = true;
        this.SetPlantStatus(PlantStatus.CherryJalapeno_fly);
        RemoveFromList();
    }

    protected override void Update()
    {
        base.Update();
        if (!launched || board == null || GameAPP.theGameStatus != 0) return;
        transform.Translate(10f * Time.deltaTime * Vector3.right);
        var foot = shadow == null ? transform : shadow.transform;
        if (board.SceneLayout != null)
            transform.position += Vector3.up * (board.SceneLayout.HeightAtX(thePlantRow, foot.position.x) - foot.position.y);
        if (foot.position.x > CreateZombie.GetDefaultEntranceX(board) + 1f) Die();
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (board == null || !collision.TryGetComponent<Zombie>(out var zombie) || zombie.theZombieRow != thePlantRow
            || !SearchUniqueZombie(zombie) || zombie.theZombieType is 44 or 46 or 231 or 260 or 261 or 339) return;
        board.boardAction.CreateCherryExplode(zombie.Position, thePlantRow, CherryBombType.Bullet,
            attackDamage, thePlantType);
        zombie.KnockBack(.8f, 2);
        if (zombie.theZombieType == 48)
            zombie.TakeSourcedDamage(DamageType.MaxDamage, attackDamage * 15, (MixData.PlantType)thePlantType);
    }

    public override void TakeDamage(int damage) { }
    public override void Crashed() => TravelRoguePlant.HasCrushProtection(this);
}
