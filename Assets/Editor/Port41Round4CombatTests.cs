using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

internal static class Port41Round4CombatTests
{
    private sealed class Fixture : IDisposable
    {
        private readonly GameObject root = new GameObject("E8 combat");
        private readonly Board oldBoard = Board.Instance;
        private readonly GameObject oldBoardObject = GameAPP.board;
        private readonly Mouse oldMouse = Mouse.Instance;
        private readonly CreateBullet oldFactory = CreateBullet.Instance;
        private readonly int oldDifficulty = GameAPP.difficulty;
        private readonly int oldStatus = GameAPP.theGameStatus;
        private readonly List<SoundCtrl> oldSounds = GameAPP.sound;
        private readonly UnityEngine.Random.State oldRandom = UnityEngine.Random.state;
        public readonly Board board;
        public readonly Transform dormant;

        public Fixture(bool live)
        {
            dormant = Child(root.transform, "Dormant fixtures");
            dormant.gameObject.SetActive(false);
            board = dormant.gameObject.AddComponent<Board>();
            Board.Instance = board;
            GameAPP.board = board.gameObject;
            Mouse.Instance = dormant.gameObject.AddComponent<Mouse>();
            var launchers = Child(root.transform, "Projectiles");
            launchers.gameObject.SetActive(live);
            CreateBullet.Instance = launchers.gameObject.AddComponent<CreateBullet>();
            GameAPP.difficulty = 2;
            GameAPP.theGameStatus = 0;
            GameAPP.sound = new List<SoundCtrl>();
            // Combat smoke does not need audio output. Use the normal sound cooldown.
            foreach (int id in new[] { 0, 1, 2, 3, 4, 7, 14, 15 })
            {
                var sound = Child(dormant, "Sound cooldown").gameObject.AddComponent<SoundCtrl>();
                sound.theSoundID = id;
                GameAPP.sound.Add(sound);
            }
        }

        public T Plant<T>(int id, int row = 0) where T : Plant
        {
            GameObject prefab = GameAPP.plantPrefab[id];
            Require(prefab != null, $"Missing real plant prefab {id}.");
            var unit = Object.Instantiate(prefab, dormant).GetComponent<T>();
            Require(unit != null && unit.transform.Find("Shadow") != null, $"Wrong component or shadow on real prefab {id}.");
            unit.shadow = unit.transform.Find("Shadow").gameObject;
            unit.board = board;
            unit.thePlantType = id;
            unit.thePlantRow = row;
            unit.transform.position = Vector3.zero;
            return unit;
        }

        public Zombie Zombie(int row, float x, bool live = false)
        {
            Transform actor = Child(live ? root.transform : dormant, "Target");
            actor.gameObject.tag = "Zombie";
            var shadow = Child(actor, "Shadow");
            shadow.gameObject.AddComponent<SpriteRenderer>();
            var col = actor.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            Zombie z = actor.gameObject.AddComponent<Zombie>();
            z.shadow = shadow.gameObject;
            z.board = board;
            z.theZombieRow = row;
            actor.position = new Vector3(x, Mouse.Instance.GetBoxYFromRow(row) + 0.1f);
            board.zombieArray.Add(actor.gameObject);
            return z;
        }

        public DoorZombie Door(bool live = false)
        {
            var prefab = GameAPP.zombiePrefab[8];
            var door = Object.Instantiate(prefab, live ? root.transform : dormant).GetComponent<DoorZombie>();
            Require(door != null && door.theSecondArmor != null && door.theSecondArmorHealth > 0,
                "Use the authored door zombie and its second armour.");
            if (live) door.enabled = false;
            door.board = board;
            door.theZombieRow = 0;
            door.shadow = door.transform.Find("Shadow").gameObject;
            door.transform.position += new Vector3(5f, Mouse.Instance.GetBoxYFromRow(0) + 0.1f) - door.shadow.transform.position;
            board.zombieArray.Add(door.gameObject);
            return door;
        }

        public void Dispose()
        {
            Object.DestroyImmediate(root);
            GameAPP.board = oldBoardObject;
            Board.Instance = oldBoard;
            Mouse.Instance = oldMouse;
            CreateBullet.Instance = oldFactory;
            GameAPP.difficulty = oldDifficulty;
            GameAPP.theGameStatus = oldStatus;
            GameAPP.sound = oldSounds;
            UnityEngine.Random.state = oldRandom;
        }
    }

    internal static void Run()
    {
        using (var f = new Fixture(false))
        {
            var cactus = f.Plant<Cactus>(21);
            var star = f.Plant<CactusStar>(1085);
            f.Plant<Blover>(22);
            f.Plant<Umbrellaleaf>(30);
            Zombie ground = f.Zombie(0, 2), airborne = f.Zombie(0, 3), balloon = f.Zombie(1, 3);
            Zombie friendly = f.Zombie(0, 1);
            airborne.theStatus = 7;
            balloon.theZombieType = friendly.theZombieType = 25;
            friendly.isMindControlled = true;
            Require((GameObject)Call(cactus, "SearchZombie") == airborne.gameObject, "Cactus must prefer an airborne target in its row.");
            Require((GameObject)Call(star, "SearchZombie") == airborne.gameObject, "Cactus Star must find an air target.");
            airborne.theStatus = 0;
            Require((GameObject)Call(cactus, "SearchZombie") == ground.gameObject, "Cactus falls back to a same-row ground unit.");
            Require((GameObject)Call(star, "SearchZombie") == balloon.gameObject, "Cactus Star detects balloon type on another row.");
            airborne.theStatus = 7;
            float groundHealth = ground.theHealth, friendlyHealth = friendly.theHealth;
            Blover.BlowAllAirborne();
            Require(airborne.theHealth <= 0 && balloon.theHealth <= 0 && ground.theHealth == groundHealth && friendly.theHealth == friendlyHealth,
                "Blover must clear both hostile airborne categories and preserve ground/friendly targets.");

            f.board.zombieArray.Clear();
            var door = f.Door();
            var melon = f.Plant<WinterMelon>(1116);
            var lob = ShootMelon(melon, door);
            Require(lob != null, "Winter Melon must create the registered projectile, bound to its target.");
            // Demonstrate that the authored shield actually intercepts an ordinary hit.
            int shield = door.theSecondArmorHealth;
            float body = door.theHealth;
            door.TakeDamage(0, 20);
            Require(door.theSecondArmorHealth == shield - 20 && door.theHealth == body, "Shield control hit.");
            var garlic = f.Plant<Garlic>(29);
            TestGarlicDamage(garlic);
            var biter = f.Zombie(0, 1);
            BiteGarlic(garlic, biter);
            float oldY = biter.shadow.transform.position.y;
            biter.freezeSpeed = 0f;
            Call(biter, "AdvanceRowChange", 10f);
            Require(biter.isChangingRow && biter.shadow.transform.position.y == oldY, "Frozen diversions pause.");
            biter.freezeSpeed = 1f;
            Call(biter, "AdvanceRowChange", 8f);
            Require(!biter.isChangingRow && Mathf.Approximately(biter.shadow.transform.position.y,Mouse.Instance.GetBoxYFromRow(1) + 0.1f),
                "Garlic must finish moving the zombie's world position on a non-tower board.");
        }
        Debug.Log("[E8 COMBAT EDIT PASS] Six real Batch-3 prefabs, air targeting, Blover categories, garlic damage and lane movement, door control and real lob setup.");
    }

    internal static IEnumerator RunLive()
    {
        using (var f = new Fixture(true))
        {
            var door = f.Door(live: true);
            float hp = door.theHealth;
            int shield = door.theSecondArmorHealth;
            var melon = f.Plant<WinterMelon>(1116);
            var lob = ShootMelon(melon, door);
            int damage = lob.theBulletDamage;
            Vector3 start = lob.transform.position;
            bool advanced = false;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (lob != null && Time.realtimeSinceStartup < deadline)
            {
                if (lob.transform.position.y > Mathf.Max(start.y, door.shadow.transform.position.y + .35f) &&
                    lob.transform.position.x > start.x) advanced = true;
                yield return null;
            }
            Require(lob == null && advanced && Mathf.Approximately(door.theHealth, hp - damage) && door.theSecondArmorHealth == shield - damage
                && door.theSlowCountDown > 0 && door.coldSpeed < 1f && door.freezeLevel == 50,
                $"Real lob must arc, retire, hit both body and door via IceAll and chill it: active={lob != null} arc={advanced} body={hp}->{door.theHealth}/{damage} door={shield}->{door.theSecondArmorHealth} cold={door.theSlowCountDown} freeze={door.freezeLevel}.");

            var garlic = f.Plant<Garlic>(29);
            var biter = f.Zombie(0, 1, live: true);
            biter.theOriginSpeed = biter.theSpeed = 8f;
            float oldY = biter.shadow.transform.position.y;
            BiteGarlic(garlic, biter);
            deadline = Time.realtimeSinceStartup + 8f;
            bool moved = false;
            while (biter.isChangingRow && Time.realtimeSinceStartup < deadline)
            {
                moved |= !Mathf.Approximately(biter.shadow.transform.position.y, oldY);
                yield return null;
            }
            Require(moved && !biter.isChangingRow && Mathf.Approximately(biter.shadow.transform.position.y, Mouse.Instance.GetBoxYFromRow(1) + 0.1f),
                "Garlic diversion must advance across real player frames and arrive on the neighboring row.");

            var cactus = f.Plant<Cactus>(21);
            var enemy = f.Zombie(0, 4f, live: true);
            enemy.enabled = false;
            enemy.theStatus = 7;
            var shot = cactus.Shoot2().GetComponent<Bullet_cactus>();
            float airHp = enemy.theHealth;
            Call(shot, "OnTriggerEnter2D", enemy.GetComponent<Collider2D>());
            Require(shot.hasHitTarget && Mathf.Approximately(enemy.theHealth, airHp - shot.theBulletDamage),
                "A real cactus projectile must damage the hostile airborne target on collision.");
            yield return null;
            Require(shot == null, "Cactus projectile retires after hit.");

            var umbrella = f.Plant<Umbrellaleaf>(30);
            var hostile = SpawnForUmbrella(f, true, 1);
            var friendly = SpawnForUmbrella(f, false, 0);
            var otherLane = SpawnForUmbrella(f, true, 2);
            Call(umbrella, "Update");
            Require(umbrella.blocking && umbrella.bullet == hostile, "Umbrella selects the nearby hostile projectile.");
            yield return null;
            Require(hostile == null && friendly != null && otherLane != null, "Umbrella removes only the nearby hostile projectile.");
            Debug.Log("[E8 COMBAT LIVE PASS] Full WinterMelon timed arc and impact, IceAll body + door hit, cold +50, real row movement, cactus collision, umbrella interception and destruction controls.");
        }
    }

    private static Bullet SpawnForUmbrella(Fixture f, bool enemy, int row)
    {
        var entity = Object.Instantiate(GameAPP.bulletPrefab[60],f.dormant);
        var bullet = entity.GetComponent<Bullet_winterMelon>();
        entity.transform.position = Vector3.zero;
        bullet.isZombieBullet = enemy;
        bullet.theBulletRow = row;
        f.board.bulletArray.Add(bullet);
        f.board.currentBulletNum++;
        return bullet;
    }

    private static Bullet_winterMelon ShootMelon(WinterMelon melon, Zombie target)
    {
        var shot = melon.AnimShoot();
        Require(shot != null, "Winter Melon must launch a projectile.");
        var lob = shot.GetComponent<Bullet_winterMelon>();
        Require(lob != null && lob.theBulletType == 60 && lob.theMovingWay == -1 && lob.zombie == target.gameObject
            && lob.parentPlant == melon.gameObject && lob.theBulletDamage > 0
            && shot.GetComponent<Port41LobbedBulletMover>() != null && !shot.GetComponent<Collider2D>().enabled,
            "Real WinterMelon shot must start a targeted arc with its collision temporarily disabled.");
        return lob;
    }

    private static void TestGarlicDamage(Garlic garlic)
    {
        int before = garlic.thePlantHealth;
        garlic.TakeDamage(200);
        Require(garlic.thePlantHealth == before - 15, "Garlic caps a large hit.");
        garlic.TakeDamage(4);
        Require(garlic.thePlantHealth == before - 19, "Garlic preserves smaller damage.");
    }

    private static void BiteGarlic(Garlic garlic, Zombie biter)
    {
        biter.theAttackTarget = garlic.gameObject;
        biter.isAttacking = true;
        Call(garlic, "OnTriggerStay2D", biter.GetComponent<Collider2D>());
        Require(biter.theAttackTarget == null && !biter.isAttacking && biter.theZombieRow == 1 && biter.isChangingRow,
            "Biting garlic in the first row must start a diversion to row 1.");
    }

    private static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent,false);
        return go.transform;
    }

    private static object Call(MonoBehaviour component, string methodName, params object[] arguments)
    {
        var method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException(component.GetType().Name, methodName);
        return method.Invoke(component,arguments);
    }
}
