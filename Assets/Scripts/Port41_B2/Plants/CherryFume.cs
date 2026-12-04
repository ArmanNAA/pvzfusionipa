using UnityEngine;

public class CherryFume : FumeShroom
{

    protected override Bullet Shoot1()
    {
        if (board == null) return null;
        Vector3 origin = Port41BulletHelper.GetShootOrigin(transform, shoot, new Vector3(0.4f, 0.4f, 0f));
        CreateParticle.SetParticle(ParticleType.Fume_cherry, origin, board.VisualRow(thePlantRow));
        GameAPP.PlaySound(58);
        AttackZombie();
        TurnBullet();
        return null;
    }

    protected override bool Shootable()
    {
        if (board == null) return false;
        if (base.Shootable()) return true;
        if (board.bulletArray == null) return false;
        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        foreach (Bullet candidate in board.bulletArray)
            if (CanConvert(candidate, origin)) return true;
        return false;
    }

    protected virtual void TurnBullet()
    {
        if (board == null || board.bulletArray == null || CreateBullet.Instance == null) return;
        float origin = shadow != null ? shadow.transform.position.x : transform.position.x;
        int converted = 0;
        for (int i = board.bulletArray.Count - 1; i >= 0 && converted < 4; i--)
        {
            Bullet candidate = board.bulletArray[i];
            if (!CanConvert(candidate, origin)) continue;
            Vector3 position = candidate.transform.position;
            GameObject shot = CreateBullet.Instance.SetBullet(position.x, position.y, candidate.theBulletRow, 3, candidate.theMovingWay);
            if (shot == null || !shot.TryGetComponent<Bullet>(out var replacement)) continue;
            replacement.transform.SetPositionAndRotation(position, candidate.transform.rotation);
            replacement.Damage = candidate.Damage * (candidate.theBulletType == 1 ? 2 : 1);
            replacement.fromType = candidate.fromType;
            replacement.parentPlant = candidate.parentPlant;
            replacement.StraightSpeed = candidate.StraightSpeed;
            replacement.torchWood = gameObject;
            if (candidate.TryGetComponent<Rigidbody2D>(out var body) && replacement.TryGetComponent<Rigidbody2D>(out var newBody))
                newBody.velocity = body.velocity;
            candidate.Die();
            GameAPP.PlaySound(61);
            converted++;
        }
    }

    private bool CanConvert(Bullet candidate, float origin)
    {
        if (candidate == null || candidate.hasHitTarget || candidate.isZombieBullet || candidate.theBulletRow != thePlantRow
            || candidate.theMovingWay != 0 || (candidate.theBulletType != 1 && candidate.theBulletType != 105))
            return false;
        float distance = candidate.transform.position.x - origin;
        return distance >= 0f && distance <= 7.5f;
    }
}
