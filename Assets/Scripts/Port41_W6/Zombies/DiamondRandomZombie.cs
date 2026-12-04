using UnityEngine;

public class DiamondRandomZombie : RandomZombie
{
    public bool leader;

    protected override int RollReplacementType()
    {
        var candidates = GameAPP.zombiePrefab.GetRegisteredIds();
        candidates.RemoveAll(id => !CanRoll(id));
        return PickReadyType(candidates, matchTerrain: true);
    }

    private bool CanRoll(int id)
    {
        var type = (ZombieType)id;
        if (!TypeMgr.UltimateZombie(type)) return false;
        var config = GameAPP.config;
        // Leaders are normally in the banned boss category. Their dedicated roll
        // precedes the ordinary category filters in the PC implementation.
        if (TypeMgr.IsLeaderZombie(type))
            return !isMindControlled && (leader || (config.leaderInRandom && Random.Range(0, 3) == 0));
        if (TypeMgr.BannedInRandomZombies(type) || (isMindControlled && TypeMgr.UselessHypnoZombie(type)))
            return false;
        if (!config.levelZombieInRandom && TypeMgr.UltiZombie_level(type))
            return false;
        return config.strongUltiZombieInRandom || id is not (241 or 242 or 245 or 246 or 252 or 254 or 257);
    }

    protected override void RandomEvent(Zombie zombie)
    {
        Lawnf.SetZombieHealth(zombie, Random.Range(4, 7) / 5f);
    }

    protected override void FirstArmorBroken()
    {
        if (theFirstArmor == null || theFirstArmor.transform.childCount < 2 ||
            !theFirstArmor.TryGetComponent<SpriteRenderer>(out var intact)) return;
        var stage = Lawnf.GetCrackStatus(theFirstArmorHealth, theFirstArmorMaxHealth);
        intact.enabled = stage == CrackStatus.Good;
        theFirstArmor.transform.GetChild(0).gameObject.SetActive(stage == CrackStatus.Normal);
        theFirstArmor.transform.GetChild(1).gameObject.SetActive(stage == CrackStatus.Bad);
    }
}
