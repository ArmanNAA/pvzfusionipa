using UnityEngine;
using PlantType = MixData.PlantType;

public class MinerZombie : Zombie
{
    public AudioSource audioSource;
    public bool audioSourcePlaying;

    private Transform pickaxe;

    protected override void Awake()
    {
        base.Awake();
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        pickaxe = transform.Find("Zombie_digger_pickaxe");
    }

    protected override void Start()
    {
        base.Start();
        if (GameAPP.theGameStatus == 0)
        {
            theStatus = (int)ZombieStatus.Miner_digging;
            anim?.Play("mine");
        }
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        bool digging = GameAPP.theGameStatus == 0 && theStatus == (int)ZombieStatus.Miner_digging;
        if (digging)
            MinerUpdate();

        if (audioSource == null)
            return;
        audioSource.volume = GameAPP.gameSoundVolume;
        bool shouldPlay = digging && theStatus == (int)ZombieStatus.Miner_digging && !isMindControlled && AvaliableToPlay();
        if (shouldPlay && !audioSourcePlaying)
        {
            audioSource.Play();
            audioSourcePlaying = true;
        }
        else if (!shouldPlay && audioSourcePlaying)
        {
            audioSource.Pause();
            audioSourcePlaying = false;
        }
    }

    public void ChangeStatus()
    {
        if (theStatus == (int)ZombieStatus.Miner_rising)
            theStatus = (int)ZombieStatus.Default;
    }

    public override void SetFreeze(float time)
    {
        if (theStatus != (int)ZombieStatus.Miner_digging)
            base.SetFreeze(time);
    }

    public override void SetCold(float time)
    {
        if (theStatus != (int)ZombieStatus.Miner_digging)
            base.SetCold(time);
    }

    protected override void OnTriggerStay2D(Collider2D collision)
    {
        if (theStatus == (int)ZombieStatus.Default)
        {
            base.OnTriggerStay2D(collision);
            return;
        }
        if (theStatus != (int)ZombieStatus.Miner_digging || collision == null
            || !collision.TryGetComponent<Plant>(out var plant) || plant.thePlantRow != theZombieRow)
            return;

        PlantType type = (PlantType)plant.thePlantType;
        if (type is PlantType.UltimatePotatoNut or PlantType.IFVPumpkin or PlantType.PickaxePumpkin)
        {
            Surprised();
        }
        else if (type is PlantType.UltimatePumpkin or PlantType.CherryUltimatePumpkin)
        {
            foreach (Plant linked in MagnetSystem.GetPlants(plant))
            {
                if (linked != null && (PlantType)linked.thePlantType is PlantType.IFVPumpkin or PlantType.PickaxePumpkin)
                {
                    Surprised();
                    break;
                }
            }
        }
    }

    public virtual bool AvaliableToPlay()
    {
        if (pickaxe == null || board == null)
            return false;
        foreach (GameObject unit in board.zombieArray)
            if (unit != null && unit.TryGetComponent<MinerZombie>(out var miner) && miner != this && miner.audioSourcePlaying)
                return false;
        return true;
    }

    public virtual void MinerUpdate()
    {
        float riseX = Lawnf.EveBalaced() ? 0.5f : -5f;
        if (shadow != null && shadow.transform.position.x < riseX)
            Rise();
        else if (pickaxe == null)
            Surprised();
    }

    public virtual void Surprised()
    {
        if (theStatus != (int)ZombieStatus.Miner_digging)
            return;
        theStatus = (int)ZombieStatus.Miner_rising;
        pickaxe = null;
        if (anim != null)
            anim.SetTrigger("surprise");
        else
            ChangeStatus();
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm != null && arm.TryGetComponent<Renderer>(out var renderer))
            renderer.enabled = false;
    }

    public virtual void Rise()
    {
        if (theStatus == (int)ZombieStatus.Dying || theStatus == (int)ZombieStatus.Miner_rising)
            return;
        theStatus = (int)ZombieStatus.Miner_rising;
        anim?.SetTrigger("rise");
        GameAPP.PlaySound(94, 0.5f, 1f);
        pickaxe = null;
        if (shadow != null)
        {
            Vector3 position = shadow.transform.position;
            transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            AdjustPosition(position);
        }
        if (anim == null)
            ChangeStatus();
    }
}
