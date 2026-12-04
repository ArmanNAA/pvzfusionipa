using UnityEngine;

public class ChomperAttackRange : MonoBehaviour
{
    public Chomper chomper;

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (chomper != null && collision != null)
            chomper.ChomperSearchZombie(collision);
    }
}
