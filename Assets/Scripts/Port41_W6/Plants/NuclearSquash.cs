using UnityEngine;

public class NuclearSquash : Squash
{
    public GameObject radiationPrefab;

    private float timeOnBoard;
    private bool hasLanded;

    protected override void Update()
    {
        base.Update();
        if (board != null && GameAPP.theGameStatus == 0)
            timeOnBoard += Time.deltaTime;
    }

    protected override void AttackZombie()
    {
        Board owner = board;
        if (owner == null || shadow == null || hasLanded) return;
        hasLanded = true;

        Vector3 impact = shadow.transform.position;
        Vector3 origin = transform.position;
        int column = owner.SceneLayout?.NearestColumn(impact.x) ?? Lawnf.GetColumnFromX(impact.x);
        int row = thePlantRow;
        int damage = attackDamage;
        var source = (MixData.PlantType)thePlantType;
        base.AttackZombie();

        owner.boardAction.SetDoom(column, row, true, damage: damage,
            existParticle: false, fromType: (int)source);
        if (GameAPP.config?.distablexplodeFlash != true)
            Doom.ShowProjectileParticle(215, impact + Vector3.down * 0.5f, row);
        SpawnRadiation(owner, origin, damage);

        Vector3 launch = impact + Vector3.up * 0.5f;
        for (int angle = 0; angle < 360; angle += 10)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
            GameObject shot = Port41BulletHelper.SpawnDirectionalBullet(launch.x, launch.y, row,
                direction, Bullet_nuclear.TypeId, damage, speed: 10f, rotateRoot: true);
            if (shot != null && shot.TryGetComponent<Bullet_nuclear>(out var bullet))
            {
                bullet.fromType = source;
                bullet.requireSameLane = false;
            }
        }
    }

    private void SpawnRadiation(Board owner, Vector3 position, int damage)
    {
        owner.boardAction.CreateRadiation(radiationPrefab, position, damage,
            (MixData.PlantType)thePlantType, -0.25f * timeOnBoard);
    }
}
