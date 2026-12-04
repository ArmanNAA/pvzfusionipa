using UnityEngine;

public class Weapon_sword_item : MonoBehaviour
{
    public Weapon_sword owner;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (owner != null && collision != null && collision.TryGetComponent<Zombie>(out var z) && z.theStatus != 1 && !z.isMindControlled)
            owner.AttackZombie(z);
    }
}
