using System.Collections.Generic;
using UnityEngine;
using PlantType = MixData.PlantType;

public class JackboxZombie : Zombie
{
    public AudioSource audioSource;
    public bool audioSourcePlaying;
    public float popCountDown = 6f;
    protected float originalCountDown = 6f;

    private bool exploded;

    protected override void Awake()
    {
        base.Awake();
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            AudioClip clip = GameAPP.audioPrefab[89];
            if (clip != null)
                audioSource.clip = clip;
        }
        originalCountDown = Random.Range(0, 100) < 5 ? Random.Range(4.4f, 7.54f) : Random.Range(13.22f, 22.68f);
        popCountDown = originalCountDown;
    }

    protected override void Start()
    {
        base.Start();
        if (board != null && board.boardTag.isScaryPot)
            popCountDown = 0.01f;
    }

    public override void Tick(float dt)
    {
        base.Tick(dt);
        if (GameAPP.theGameStatus == 0)
            PopUpdate(dt);

        if (audioSource == null)
            return;
        audioSource.volume = GameAPP.gameSoundVolume;
        bool shouldPlay = GameAPP.theGameStatus == 0 && AvaliableToPlay();
        if (shouldPlay && !audioSourcePlaying)
        {
            audioSource.Play();
            audioSourcePlaying = true;
        }
        else if (!shouldPlay && audioSourcePlaying)
        {
            PauseFuseSound();
        }
    }

    public void AnimExplode()
    {
        if (exploded || theStatus == (int)ZombieStatus.Dying)
            return;
        exploded = true;
        Die(2);
        Explode();
    }

    public virtual bool AvaliableToPlay()
    {
        if (board == null || audioSource == null || popCountDown <= 0f || beforeDying
            || theStatus == (int)ZombieStatus.Dying || theStatus == (int)ZombieStatus.Jackbox_surprise
            || isFrozen || theButterCountDown > 0f)
            return false;
        foreach (GameObject unit in board.zombieArray)
            if (unit != null && unit.TryGetComponent<JackboxZombie>(out var jackbox) && jackbox != this && jackbox.audioSourcePlaying)
                return false;
        return true;
    }

    public virtual void PopUpdate() => PopUpdate(Time.deltaTime);

    public virtual void PopUpdate(float dt)
    {
        if (shadow == null || popCountDown <= 0f || beforeDying || theStatus == (int)ZombieStatus.Dying || theSpeed == 0f)
            return;
        popCountDown -= dt;
        if (popCountDown <= 0f)
            Pop();
    }

    public virtual void Pop()
    {
        if (theStatus == (int)ZombieStatus.Dying || theStatus == (int)ZombieStatus.Jackbox_surprise)
            return;
        popCountDown = 0f;
        theStatus = (int)ZombieStatus.Jackbox_surprise;
        GameAPP.PlaySound(Random.Range(90, 92), 0.5f, 1f);
        PauseFuseSound();
        if (anim != null)
            anim.SetTrigger("pop");
        else
            AnimExplode();
    }

    public virtual void Explode()
    {
        if (board == null || shadow == null)
            return;
        Vector2 position = (Vector2)shadow.transform.position + Vector2.up * 0.7f;
        GameAPP.PlaySound(43, 0.5f, 1f);
        ScreenShake.TriggerShake();
        ParticleManager.Instance?.SetParticle(ParticleType.BombJackbox, position);

        bool protectCoveredPlants = AdvantureData.GetResult((int)AdvantureLevel.NightPool6, (int)MissionResult.First);
        int plantDamage = protectCoveredPlants ? 5000 : 1000000;
        if (Lawnf.TravelAdvanced(AdvBuff.Shooting_爆炸保护))
            plantDamage = Mathf.Min(plantDamage, 1000);

        var hit = new HashSet<Component>();
        int mask = LayerMask.GetMask("Plant", "TorchWood", "Zombie", "MindControlledZombie");
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(position, 2f, mask))
        {
            if (!isMindControlled && collider.TryGetComponent<Plant>(out var plant)
                && Mathf.Abs(plant.thePlantRow - theZombieRow) <= 1 && !TypeMgr.IsCaltrop(plant.thePlantType)
                && (!protectCoveredPlants || plant.isPumpkin || !PlantHasPumpkin(plant)) && hit.Add(plant))
            {
                plant.TakeDamage(plantDamage);
                plant.FlashOnce();
            }
            if (!collider.TryGetComponent<Zombie>(out var zombie) || zombie == this
                || Mathf.Abs(zombie.theZombieRow - theZombieRow) > 1 || zombie.theStatus == (int)ZombieStatus.Dying
                || !hit.Add(zombie))
                continue;
            if (zombie.isMindControlled != isMindControlled)
            {
                zombie.TakeDamage((int)DamageType.Carred, 1800);
            }
            else if (!zombie.isMindControlled && zombie.theZombieType is 24 or 30 && Lawnf.TravelDebuff(TravelDebuff.变身成丑跳)
                && CreateZombie.Instance != null && zombie.shadow != null)
            {
                float x = zombie.shadow.transform.position.x;
                zombie.Die(2);
                GameObject replacement = CreateZombie.Instance.SpawnCombatZombie(zombie.theZombieRow, 209, x, false);
                if (replacement != null && replacement.TryGetComponent<Zombie>(out var spawned))
                    spawned.isSplited = true;
            }
        }
    }

    private bool PlantHasPumpkin(Plant plant)
    {
        foreach (GameObject unit in board.plantArray)
            if (unit != null && unit.TryGetComponent<Plant>(out var wrapper) && wrapper.isPumpkin
                && wrapper.thePlantRow == plant.thePlantRow && wrapper.thePlantColumn == plant.thePlantColumn)
                return true;
        return false;
    }

    protected override int AdjustIncomingDamage(DamageType type, int damage)
    {
        return theStatus == (int)ZombieStatus.Jackbox_surprise ? 0 : base.AdjustIncomingDamage(type, damage);
    }

    public override long GetDamage(long theDamage, DamageType theDamageType, bool fix = false, PlantType fromType = (PlantType)(-1))
    {
        if (theStatus == (int)ZombieStatus.Jackbox_surprise)
            theDamage = 0;
        return base.GetDamage(theDamage, theDamageType, fix, fromType);
    }

    public override void SetFreeze(float time)
    {
        base.SetFreeze(time);
        if (isFrozen)
            PauseFuseSound();
    }

    public override void Buttered(float time = 4f, bool sprite = true)
    {
        base.Buttered(time, true);
        if (theButterCountDown > 0f)
            PauseFuseSound();
    }

    public virtual void Unfreezing() { theFreezeCountDown = 0f; }

    public virtual void UnButtered() { theButterCountDown = 0f; }

    private void PauseFuseSound()
    {
        audioSource?.Pause();
        audioSourcePlaying = false;
    }

    protected override void ChangeArmSpirte(GameObject arm)
    {
        if (arm != null && arm.TryGetComponent<SpriteRenderer>(out var renderer) && GameAPP.spritePrefab[58] != null)
            renderer.sprite = GameAPP.spritePrefab[58];
    }
}
