using UnityEngine;

public class Submarine_b : Submarine_a
{
    protected const float FiringInterval = 1.5f;
    public GameObject bulletPrefab;

    protected override void Awake()
    {
        base.Awake();
        attributeCountDown = FiringInterval;
    }

    public override void AttributeEvent()
    {
        if (!isMindControlled) anim?.SetTrigger("shoot");
        attributeCountDown = FiringInterval;
    }

    public virtual void AnimShoot()
    {
        if (isMindControlled || board == null || shoot == null || bulletPrefab == null ||
            GameAPP.theGameStatus != 0 || theStatus == 1)
            return;

        var shot = Instantiate(bulletPrefab, shoot.position, Quaternion.identity, board.transform);
        if (!shot.TryGetComponent<SpiderWeapon>(out var weapon))
        {
            Destroy(shot);
            return;
        }
        Vector2 velocity = TryGetComponent<Rigidbody2D>(out var body) ? body.velocity : Vector2.zero;
        velocity.x += Random.Range(-5f, -4f);
        velocity.y = Random.Range(2f, 4f);
        weapon.LaunchFromSubmarine(board, theZombieRow, velocity);
    }
}
