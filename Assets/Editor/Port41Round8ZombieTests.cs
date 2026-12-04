using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Port41EngineeringTests;

public static class Port41Round8ZombieTests
{
    public static IEnumerator RunLive()
    {
        foreach (var scenario in new[] { ElephantEncounter(254), ElephantEncounter(336), BossEncounter() })
        {
            try
            {
                while (scenario.MoveNext())
                    yield return scenario.Current;
            }
            finally
            {
                (scenario as IDisposable)?.Dispose();
            }
        }
        Debug.Log("[E12 ZOMBIE LIVE PASS] Actual Wave 7 elephant attack, high-ID pool boss attack, health, Animator and sprite lifecycles.");
    }

    private static IEnumerator ElephantEncounter(int id)
    {
        using var lawn = new Port41Round8BattleFixture();
        const int row = 1;
        Require(lawn.Board.createZombie.SetZombie(0, 4, id) == null,
            $"E12 elephant {id} cannot enter a pool lane.");
        var target = PlaceSturdyTarget(lawn, row);
        int initialHealth = target.thePlantHealth;
        var zombie = lawn.Spawn(id, row, target.shadow.transform.position.x + 0.4f);
        AssertLiveVisuals(zombie, id);
        Require(zombie is ElephantZombie && zombie.GetComponent<ElephantAttackAnimationRelay>() != null,
            $"E12 elephant {id} must have its authored attack event binding.");

        // Establish a real collider contact and leave damage to the existing animation event.
        Physics2D.SyncTransforms();
        var targetCollider = target.GetComponent<Collider2D>();
        var zombieCollider = zombie.GetComponent<Collider2D>();
        Require(targetCollider != null && zombieCollider != null, $"E12 elephant {id} collision pair.");
        var alignment = targetCollider.bounds.center.x - zombieCollider.bounds.center.x;
        zombie.transform.position += alignment * Vector3.right;
        Physics2D.SyncTransforms();
        float deadline = Time.realtimeSinceStartup + 2f;
        while (zombie.theAttackTarget != target.gameObject && Time.realtimeSinceStartup < deadline)
            yield return null;
        Require(zombie.theAttackTarget == target.gameObject && zombie.isAttacking,
            $"E12 elephant {id} did not acquire the plant through real physics.");

        // Advance the installed controller through its clip without calling the damage receiver from the test.
        int attack = Animator.StringToHash("attack");
        Require(zombie.anim.HasState(0, attack), $"E12 elephant {id} missing attack state.");
        zombie.anim.Play(attack, 0, 0f);
        zombie.anim.Update(0f);
        for (int step = 0; step < 80 && target.thePlantHealth == initialHealth; step++)
        {
            zombie.anim.Update(0.05f);
            yield return null;
        }
        Require(target.thePlantHealth == initialHealth - zombie.theAttackDamage,
            $"E12 elephant {id} authored bite did not reduce plant health by {zombie.theAttackDamage}.");
        AssertDamage(zombie, id);

        yield return null;
        AssertLiveVisuals(zombie, id);
        using var death = Retire(zombie);
        while (death.MoveNext())
            yield return death.Current;
    }

    private static IEnumerator BossEncounter()
    {
        using var lawn = new Port41Round8BattleFixture();
        const int ownerRow = 4;
        var targets = Enumerable.Range(0, lawn.Board.roadNum).Select(row => PlaceSturdyTarget(lawn, row)).ToArray();
        var boss = lawn.Spawn(339, ownerRow, 8f) as UltimateFootballDrownBoss;
        Require(boss != null && lawn.Board.roadType[ownerRow] == 1, "E12 real 339 registered in the water lane.");
        AssertLiveVisuals(boss, 339);
        Require(boss.theMaxHealth == 90000 && boss.anim.HasState(0, Animator.StringToHash("summon")),
            "E12 boss life and authored summon state.");
        boss.anim.Play("summon", 0, 0f);
        boss.anim.Update(0f);
        yield return null;
        boss.anim.Update(0.1f);
        yield return null;
        Require(boss.anim.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash("summon"),
            "E12 boss Animator must advance its existing summon clip.");
        AssertDamage(boss, 339);

        // Exercise the existing ranged and vehicle-crush gameplay callbacks and the real factories.
        int previousHealth = targets.Sum(target => target.thePlantHealth);
        boss.AnimRv();
        Require(targets.Sum(target => target.thePlantHealth) == previousHealth - 500,
            "E12 boss crush must damage a real plant in one registered lane.");
        boss.AnimShoot();
        Bullet shot = lawn.Board.bulletArray.Single(projectile => projectile != null);
        Require(shot.isZombieBullet && shot.theBulletRow == ownerRow && shot.theBulletDamage == boss.theAttackDamage,
            "E12 boss attack must register a hostile projectile in its row.");
        float startX = shot.transform.position.x;
        yield return null;
        yield return null;
        Require(shot == null || shot.transform.position.x < startX,
            "E12 boss projectile must advance left through real player frames.");

        using var death = Retire(boss);
        while (death.MoveNext())
            yield return death.Current;
    }

    private static Plant PlaceSturdyTarget(Port41Round8BattleFixture lawn, int row)
    {
        const int column = 7;
        if (lawn.Board.roadType[row] == 1)
        {
            var lily = lawn.Place(12, column, row);
            lily.thePlantHealth = lily.thePlantMaxHealth = 12000;
        }
        var target = lawn.Place(3, column, row);
        target.thePlantHealth = target.thePlantMaxHealth = 12000;
        return target;
    }

    private static void AssertDamage(Zombie zombie, int id)
    {
        float initial = zombie.theHealth;
        zombie.TakeDamage(4, 137);
        Require(Mathf.Approximately(zombie.theHealth, initial - 137) && zombie.theStatus != 1,
            $"E12 zombie {id} must register nonlethal incoming damage.");
    }

    private static void AssertLiveVisuals(Zombie zombie, int id)
    {
        Require(zombie != null && zombie.theZombieType == id && zombie.shadow != null && zombie.anim != null
            && zombie.anim.isActiveAndEnabled && zombie.anim.runtimeAnimatorController != null,
            $"E12 zombie {id} must retain active rig and lane anchor.");
        var renderers = zombie.GetComponentsInChildren<SpriteRenderer>();
        Require(renderers.Any(renderer => renderer.sprite != null && renderer.enabled),
            $"E12 zombie {id} must expose visible, imported SpriteRenderers.");
        foreach (var renderer in renderers)
        {
            if (renderer.sprite == null || !renderer.enabled) continue;
            var size = renderer.bounds.size;
            Require(IsFinite(size.x) && IsFinite(size.y) && IsFinite(size.z),
                $"E12 zombie {id} has invalid live bounds on {renderer.name}.");
        }
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static IEnumerator<object> Retire(Zombie zombie)
    {
        int id = zombie.theZombieType;
        int aliveBefore = Board.Instance.theCurrentNumOfZombieUncontroled;
        zombie.Die();
        Require(Board.Instance.theCurrentNumOfZombieUncontroled == aliveBefore - 1,
            $"E12 zombie {id} defeat must update the real wave count.");
        int death = Animator.StringToHash("die");
        Require(zombie.anim.HasState(0, death), $"E12 zombie {id} missing authored death clip.");
        zombie.anim.Play(death, 0, 0f);
        zombie.anim.Update(0f);
        for (int step = 0; step < 240 && zombie != null; step++)
        {
            zombie.anim.Update(0.05f);
            yield return null;
        }
        // DestoryZombie schedules a short fade via Unity's scaled clock. Manual Animator samples
        // advance the clip faster than the simulation clock in an uncapped headless player.
        float cleanupDeadline = Time.realtimeSinceStartup + 0.75f;
        while (zombie != null && Time.realtimeSinceStartup < cleanupDeadline)
            yield return null;
        if (zombie != null)
        {
            var state = zombie.anim.GetCurrentAnimatorStateInfo(0);
            throw new InvalidOperationException($"E12 zombie {id} persisted after death state {state.shortNameHash}, time {state.normalizedTime:F2}.");
        }
    }
}
