using System.Collections;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Port41EngineeringTests;

internal static class Port41Round10GridTests
{
    public static void Run()
    {
        var gridPrefabs = new System.Collections.Generic.HashSet<GameObject>();
        for (int id = 0; id <= 26; id++)
        {
            var prefab = GameAPP.gridItemPrefab[id];
            Require(prefab != null, $"E13 grid item {id} is unregistered.");
            gridPrefabs.Add(prefab);
        }
        Require(gridPrefabs.Count == 26, "E13 grid catalog should resolve 26 unique prefabs.");
        foreach (var prefab in gridPrefabs)
            AssertScripts(prefab);

        var mowers = Resources.LoadAll<GameObject>("Mower");
        Require(mowers.Length == 9, "E13 all 9 mower prefabs should load.");
        foreach (var mower in mowers)
            AssertScripts(mower);
        Debug.Log("[E13 GRID EDIT PASS] 26 registered grid assets and 9 mower prefabs without missing scripts.");
    }

    private static void AssertScripts(GameObject prefab)
    {
        foreach (var node in prefab.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
                $"E13 {prefab.name}/{node.name} contains a missing script.");
    }

    public static IEnumerator RunLive()
    {
        using (var fixture = new Port41Round8BattleFixture())
        {
            var lawn = fixture.Board;
            var crater = GridItem.Spawn(3, 0, (int)GridItemType.CraterDay) as Crater;
            Require(crater != null && !lawn.createPlant.CheckBox(3, 0, 0)
                && lawn.createPlant.SetPlant(3, 0, 0) == null, "E13 crater must block the real plant factory.");
            yield return null;

            crater.RecoverFromAsh(92f);
            Require(crater.Embered && crater.GetComponent<SpriteRenderer>().sprite == crater.crater_fading,
                "E13 ash recovery must advance the crater and use the fading sprite.");
            // Set the elapsed time close to the authored endpoint, then let real frames retire it.
            crater.existTime = 179.98f;
            float deadline = Time.realtimeSinceStartup + 3f;
            while (crater != null && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(crater == null && lawn.createPlant.CheckBox(3, 0, 0), "E13 expired crater must release planting.");

            var grave = GridItem.Spawn(4, 0, (int)GridItemType.Grave) as Grave;
            Require(grave != null && !lawn.createPlant.CheckBox(4, 0, 0), "E13 grave must block planting.");
            Require(!lawn.IsPlantingBlocked(4, 0, 239) && !lawn.IsPlantingBlocked(4, 0, 361),
                "E13 grave must allow Gravebuster (239/361) placement checks.");
            float health = grave.health;
            grave.TakeDamage(20);
            Require(Mathf.Approximately(grave.health, health - 20f), "E13 grave damage must reduce health.");
            grave.TakeDamage(int.MaxValue);
            yield return null;
            Require(grave == null && lawn.createPlant.CheckBox(4, 0, 0), "E13 destroyed grave must release the cell.");

            // Direct prefab instantiation regression: ScaryPot in isIZ mode must not trigger base crater self-destruct!
            bool prevIz = lawn.isIZ;
            lawn.isIZ = true;
            var directPotGo = Object.Instantiate(GameAPP.gridItemPrefab[(int)GridItemType.ScaryPot], lawn.transform);
            var directPot = directPotGo.GetComponent<ScaryPot>();
            Require(directPot != null, "E13 direct ScaryPot prefab requires ScaryPot component.");
            yield return null;
            yield return null;
            Require(directPot != null && directPot.itemType == (int)GridItemType.ScaryPot,
                "E13 directly instantiated ScaryPot must survive in isIZ mode and normalize itemType.");
            Object.Destroy(directPotGo);
            lawn.isIZ = prevIz;

            // Staged TMP Dynamic font regression on RhyhmManager and Good/Great/Perfect
            var dynFont = Resources.Load<TMP_FontAsset>("fonts/Dynamic");
            Require(dynFont != null && dynFont.atlasTexture != null, "E13 Resources/fonts/Dynamic must load as a valid TMP_FontAsset.");
            foreach (string tmpResPath in new[] { "board/game/rhyhm/RhyhmManager", "particle/prefabs/Good", "particle/prefabs/Great", "particle/prefabs/Perfect" })
            {
                var go = Resources.Load<GameObject>(tmpResPath);
                Require(go != null, $"E13 failed to load TMP prefab {tmpResPath}.");
                foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
                    Require(tmp.font != null, $"E13 {tmpResPath}/{tmp.name} has null TMP_FontAsset.");
            }

            var wrapped = fixture.Place(0, 5, 0);
            var ice = GridItem.Spawn(5, 0, (int)GridItemType.IceBlock) as FreezedPlant;
            Require(ice != null && ice.Wrap(wrapped) && !wrapped.enabled && lawn.IsPlantingBlocked(5, 0),
                "E13 ice shell must suspend the plant and block the cell.");
            lawn.iceRoadX[0] = -2f;
            lawn.ApplyGridHeat(0, int.MaxValue);
            Require(!ice.fired && ice.fireCount == 0 && wrapped.enabled && !lawn.IsPlantingBlocked(5, 0)
                && lawn.iceRoadX[0] == 15f, "E13 row heat must thaw ordinary ice and restore the same captured plant.");
            yield return null;
            Require(ice == null, "E13 thawed shell must be destroyed.");

            var pot = GridItem.Spawn(6, 0, (int)GridItemType.ScaryPot_plant) as ScaryPot;
            Require(pot != null && lawn.IsPlantingBlocked(6, 0), "E13 unopened pot must reserve the cell.");
            pot.thePlantType = 0;
            int openings = 0;
            pot.Opened += _ => openings++;
            pot.Hitted();
            float potDeadline = Time.realtimeSinceStartup + 2f;
            while (openings == 0 && Time.realtimeSinceStartup < potDeadline) yield return null;
            Require(openings == 1 && !lawn.IsPlantingBlocked(6, 0), "E13 touch path must open the pot and release it once.");
            DroppedCard dropped = null;
            foreach (var card in Object.FindObjectsOfType<DroppedCard>())
                if (card != null && card.gameObject.activeInHierarchy && card.theSeedType == 0) { dropped = card; break; }
            Require(dropped != null, "E13 pot reveal must spawn the authored zero-cost DroppedCard.");
            Object.Destroy(dropped.gameObject);
            yield return null;
            Require(pot == null, "E13 opened pot must retire its body.");

            var wall = fixture.Place(3, 5, 2);
            var ladder = GridItem.Spawn(5, 2, (int)GridItemType.Ladder);
            Require(ladder is GridLadder && lawn.HasClimbingLadder(wall) && !ladder.BlocksPlanting,
                "E13 ladder must mark the defensive cell without blocking other planting layers.");
            var climber = fixture.Spawn(0, 2, wall.shadow.transform.position.x);
            var wallCollider = wall.GetComponent<Collider2D>();
            Require(wallCollider != null, "E13 ladder target collider is required.");
            climber.SendMessage("OnTriggerStay2D", wallCollider, SendMessageOptions.RequireReceiver);
            Require(climber.theAttackTarget != wall.gameObject, "E13 grounded zombie must pass the ladder's wall.");

            var lava = GridItem.Spawn(7, 1, 25);
            Require(lava is Lava && !lava.BlocksPlanting, "E13 lava hazard must be bound to its grid cell.");
            var burning = fixture.Spawn(0, 1, Mouse.Instance.GetBoxXFromColumn(7));
            float beforeHeat = burning.theHealth;
            yield return null;
            yield return null;
            Require(burning != null && burning.theHealth < beforeHeat, "E13 lava must damage a real zombie in its tile.");
        }

        using (var fixture = new Port41Round8BattleFixture())
        {
            var board = fixture.Board;
            var sunTarget = new GameObject("SunPosition");
            sunTarget.transform.SetParent(board.transform, false);
            sunTarget.transform.position = new Vector3(-5f, 4.5f, 0f);
            var factory = board.GetComponent<CreateMower>();
            factory.SetMower(new[] { 4, 5, -1, 2, 1, 0 });
            var solar = factory.SpawnMower(MowerType.SolarMower, 0) as SolarMower;
            var lunar = factory.SpawnMower(MowerType.LunarMower, 1) as LunarMower;
            Require(solar != null && lunar != null, "E13 the real mower factory must spawn distinct solar and lunar types.");
            Require(factory.SpawnMower(MowerType.PoolMower, 4).theMowerType == 1
                && factory.SpawnMower(MowerType.Cleaner, 3).theMowerType == 2,
                "E13 roof and water lanes must have their compatible authored mowers.");
            solar.transform.position = new Vector3(-4f, solar.transform.position.y, 0f);
            lunar.transform.position = new Vector3(-4f, lunar.transform.position.y, 0f);
            var first = fixture.Spawn(0, 0, 4f);
            var second = fixture.Spawn(0, 1, 4f);

            bool solarFired = false, lunarFired = false;
            float deadline = Time.realtimeSinceStartup + 6f;
            while ((!solarFired || !lunarFired) && Time.realtimeSinceStartup < deadline)
            {
                foreach (var bullet in board.bulletArray)
                {
                    if (bullet == null || bullet.isZombieBullet)
                        continue;
                    solarFired |= bullet.theBulletType == 8 && bullet.theBulletRow == 0;
                    lunarFired |= bullet.theBulletType == 15 && bullet.theBulletRow == 1;
                }
                yield return null;
            }
            Require(solarFired && lunarFired, "E13 both mowers must launch their periodic, lane-bound projectiles.");

            TouchMower(solar, first);
            TouchMower(lunar, second);
            deadline = Time.realtimeSinceStartup + 3f;
            while ((!solar.IsMoving || !lunar.IsMoving) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Require(solar.IsMoving && lunar.IsMoving && (first == null || first.theStatus == 1)
                && (second == null || second.theStatus == 1),
                "E13 physical contacts must activate both lane sweepers and clear hostile zombies.");
        }
        Debug.Log("[E13 GRID LIVE PASS] Crater, grave, ladder, hot-shell thaw, pot reveal, lava and both authored mower loops passed.");
    }

    private static void TouchMower(Mower mower, Zombie zombie)
    {
        Require(zombie != null, "E13 mower sweep target must be live before contact.");
        var mowerHit = mower.GetComponent<Collider2D>();
        var zombieHit = zombie.GetComponent<Collider2D>();
        Require(mowerHit != null && zombieHit != null, "E13 mower and zombie require real 2D colliders.");
        zombie.transform.position += mowerHit.bounds.center - zombieHit.bounds.center;
        Physics2D.SyncTransforms();
    }
}
