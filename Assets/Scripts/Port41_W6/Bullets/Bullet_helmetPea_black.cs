using UnityEngine;

public class Bullet_helmetPea_black : Bullet_ironPea
{
    protected override void HitZombie(GameObject contact)
    {
        if (contact != null && contact.TryGetComponent<Zombie>(out var target))
            Bullet_helmetPea.ScareFootballZombie(target);
        base.HitZombie(contact);
    }
}
