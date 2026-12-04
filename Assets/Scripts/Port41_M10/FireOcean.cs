using UnityEngine;

public class FireOcean : MonoBehaviour
{
    public int theRow;
    public int theDamage;
    public int fromType;
    public float timer = 3f;
    private float soundTimer = 0.5f;
    private ParticleSystem particle;
    private bool stoppedEmitting;

    private void Awake()
    {
        if (transform.childCount > 0)
            transform.GetChild(0).TryGetComponent(out particle);
        if (Lawnf.TravelUltimate(27)) timer = 6f;
    }

    public void SetRow(int row)
    {
        theRow = row;
    }

    private void Update()
    {
        if (GameAPP.theGameStatus != 0) return;

        timer -= Time.deltaTime;
        if (timer < 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (timer < 1f)
        {
            if (!stoppedEmitting)
            {
                stoppedEmitting = true;
                if (particle != null) particle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            return;
        }

        soundTimer -= Time.deltaTime;
        if (soundTimer >= 0f) return;
        GameAPP.PlaySound(Random.Range(59, 61), 0.5f, 1f);
        soundTimer = 0.5f;
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (GameAPP.theGameStatus != 0 || timer < 1f || collision == null) return;
        if (!collision.TryGetComponent<Zombie>(out var zombie) || zombie.theStatus == 1 ||
            zombie.isMindControlled || zombie.theZombieRow != theRow || (zombie.theStatus == TypeMgr.AirborneZombieStatus && TypeMgr.IsAirborneZombie(zombie)))
            return;

        switch (zombie.theStatus)
        {
            case 3:  // Pole vault
            case 9:  // Dolphin jump
            case 10: // Flying
            case 12: // Digging
            case 16: // Airborne imp
            case 20: // High pole vault
            case 21: // Boss
            case 23: // Bungee descent
            case 24: // Bungee ascent
            case 44: // Bungee entry
                return;
        }

        if (theDamage > 0)
            zombie.TakeSourcedDamage(DamageType.MaxDamage, theDamage, (MixData.PlantType)fromType);
        if (Lawnf.TravelAdvanced(3009)) zombie.SetJalaed();
        else zombie.Warm();
    }
}
