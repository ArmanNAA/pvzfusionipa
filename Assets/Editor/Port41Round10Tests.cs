using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static Port41EngineeringTests;

public static class Port41Round10Tests
{
    public static void TestE13()
    {
        Port41Round10ShaderTests.Run();
        CheckRuntimeCatalog();
        Port41Round10GridTests.Run();
        Debug.Log("[E13 PASS] M10 shader, material, audio, runtime asset and grid checks passed.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(10,
        ("Audio and effects", AudioAndEffects()),
        ("Grid and mowers", Port41Round10GridTests.RunLive()));

    private static HashSet<string> FindAssets(string type, string folder) =>
        AssetDatabase.FindAssets("t:" + type, new[] { folder })
            .Select(AssetDatabase.GUIDToAssetPath).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static void CheckRuntimeCatalog()
    {
        var stagedAudio = FindAssets("AudioClip", "Assets/Resources/audio");
        var runtimeAudio = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (SoundType sound in Enum.GetValues(typeof(SoundType)))
        {
            var clip = GameAPP.GetSoundClip(sound);
            if (clip != null) runtimeAudio.Add(AssetDatabase.GetAssetPath(clip));
        }
        foreach (global::MusicType music in Enum.GetValues(typeof(global::MusicType)))
        {
            var clip = GameAPP.GetMusicClip(music);
            if (clip != null) runtimeAudio.Add(AssetDatabase.GetAssetPath(clip));
        }
        foreach (var sound in Resources.LoadAll<NewPVZ.SoundDataAsset>("second/data/sounddata"))
            foreach (var clip in sound.clips)
                if (clip != null) runtimeAudio.Add(AssetDatabase.GetAssetPath(clip));
        foreach (var music in Resources.LoadAll<NewPVZ.MusicDataAsset>("second/data/musicdata"))
            foreach (var clip in new[] { music.preMusic, music.musicClip, music.musicClip_drum })
                if (clip != null) runtimeAudio.Add(AssetDatabase.GetAssetPath(clip));
        var comboClips = Resources.LoadAll<AudioClip>("audio/godfruitninja");
        Require(comboClips.Length == 8, "E13 Fruit Ninja imports all eight combo clips.");
        runtimeAudio.UnionWith(comboClips.Select(AssetDatabase.GetAssetPath));
        Require(stagedAudio.Count == 131 && stagedAudio.IsSubsetOf(runtimeAudio),
            "E13 staged audio must resolve through the legacy catalog, NewPVZ data or Fruit Ninja bank. Missing: "
            + string.Join(", ", stagedAudio.Except(runtimeAudio)));
        Require(GameAPP.audioPrefab[71] == Resources.Load<AudioClip>("Sound/PlacePlant/plant_water")
            && GameAPP.musicPrefab[12] == Resources.Load<AudioClip>("Music/loon")
            && GameAPP.musicPrefab[13] == Resources.Load<AudioClip>("Music/battle")
            && GameAPP.musicPrefab[15] == Resources.Load<AudioClip>("Music/IZE")
            && GameAPP.particlePrefab[8] == Resources.Load<GameObject>("Particle/Prefabs/PotaoParticle"),
            "E13 original integer audio and particle paths must remain compatible.");
        Require(GameAPP.GetMusicClip(global::MusicType.Roof_pre) == Resources.Load<AudioClip>("audio/music/Roof_pre")
            && GameAPP.GetMusicClip(global::MusicType.Loon) == GameAPP.musicPrefab[12],
            "E13 legacy selections and typed music selections must both resolve.");

        VerifyPrefabRegistry(GameAPP.particlePrefab, "Assets/Resources/particle", 201);
        VerifyPrefabRegistry(GameAPP.gridItemPrefab, "Assets/Resources/griditem", 26);
        ValidatePrefabPaths(FindAssets("Prefab", "Assets/Resources/mower"), 9, "mower");
        ValidatePrefabPaths(FindAssets("Prefab", "Assets/Resources/board"), 33, "board");
        Debug.Log("[E13 CATALOG PASS] 131 audio clips and 201/26/9/33 particle/grid/mower/board prefabs loaded.");
    }

    private static void VerifyPrefabRegistry(SparseAssetMap<GameObject> registry, string folder, int total)
    {
        var assets = FindAssets("Prefab", folder);
        var registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (int id in registry.GetRegisteredIds())
        {
            var prefab = registry[id];
            Require(prefab != null, $"E13 {folder} registry ID {id} failed to load.");
            registered.Add(AssetDatabase.GetAssetPath(prefab));
        }
        var missing = assets.Except(registered, StringComparer.OrdinalIgnoreCase).ToArray();
        Require(missing.Length == 0, $"E13 unregistered prefabs: {string.Join(", ", missing)}");
        ValidatePrefabPaths(assets, total, folder);
    }

    private static void ValidatePrefabPaths(HashSet<string> paths, int count, string label)
    {
        Require(paths.Count == count, $"E13 {label} expected {count} prefabs, found {paths.Count}.");
        foreach (string path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Require(prefab != null, $"E13 failed to load {path}.");
            foreach (var node in prefab.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
                    $"E13 {path} contains a missing script.");
        }
    }

    private static IEnumerator AudioAndEffects()
    {
        using var lawn = new Port41Round8BattleFixture();
        var audio = new GameObject("E13 audio channels");
        var driver = new GameObject("Dormant GameAPP");
        driver.SetActive(false);
        var component = driver.AddComponent<GameAPP>();
        var update = typeof(GameAPP).GetMethod("MusicUpdate", BindingFlags.NonPublic | BindingFlags.Instance);
        var previousTrack = GameAPP.music;
        var previousDrum = GameAPP.musicDrum;
        try
        {
            GameAPP.music = audio.AddComponent<AudioSource>();
            GameAPP.musicDrum = audio.AddComponent<AudioSource>();
            foreach (var id in new[] { global::MusicType.Fog, global::MusicType.Snow, global::MusicType.Roof,
                global::MusicType.RoofPool, global::MusicType.NightSnow })
            {
                GameAPP.ChangeMusic(id);
                Require(GameAPP.music.clip == GameAPP.GetMusicClip(id) && GameAPP.music.clip != null
                    && GameAPP.musicDrum.clip == GameAPP.GetMusicClip((global::MusicType)((int)id + 1))
                    && GameAPP.musicDrum.clip != null && GameAPP.musicDrum.volume == 0f,
                    $"E13 {id} paired music selection.");
            }
            lawn.Board.theCurrentNumOfZombieUncontroled = 10;
            yield return null;
            update.Invoke(component, null);
            Require(GameAPP.musicDrum.volume > 0f && GameAPP.music.volume < GameAPP.gameMusicVolume,
                "E13 modern paired tracks must crossfade at the crowded-lawn threshold.");
            lawn.Board.theCurrentNumOfZombieUncontroled = 0;
            GameAPP.ChangeMusic(global::MusicType.Boss);
            Require(GameAPP.music.clip == GameAPP.GetMusicClip(global::MusicType.Boss) && GameAPP.musicDrum.clip == null,
                "E13 boss track must replace the drum pair.");
            GameAPP.PlaySound(SoundType.DragonFlameShoot);
            Require(GameAPP.sound.Any(s => s != null && s.theSoundID == (int)SoundType.DragonFlameShoot
                && s.GetComponent<AudioSource>().clip == GameAPP.GetSoundClip(SoundType.DragonFlameShoot)),
                "E13 new SFX reaches a real AudioSource.");

            Zombie target = lawn.Spawn(0, 0, 4f);
            Zombie otherLane = lawn.Spawn(0, 1, 4f);
            float hp = target.theHealth;
            float otherHp = otherLane.theHealth;
            target.AddfreezeLevel(5);
            var fire = GameAPP.SpawnFieldEffect(ParticleType.FireOcean, target.shadow.transform.position, 0);
            FireOcean fireOcean = null;
            Require(fire != null && fire.TryGetComponent(out fireOcean), "E13 FireOcean must use its real prefab.");
            if (fireOcean != null) fireOcean.theDamage = 10;
            float fireDeadline = Time.realtimeSinceStartup + 1f;
            while (target.theHealth == hp && Time.realtimeSinceStartup < fireDeadline) yield return null;
            Require(target.theHealth < hp && target.freezeLevel == 0 && otherLane.theHealth == otherHp,
                $"E13 fire must thaw and damage only its own row (target {hp}->{target.theHealth}, ice {target.freezeLevel}, adjacent {otherHp}->{otherLane.theHealth}).");
            Object.Destroy(fire);

            var cloud = GameAPP.SpawnFieldEffect(ParticleType.Miasma, target.shadow.transform.position, 0);
            Require(cloud != null && cloud.TryGetComponent<Miasma>(out _), "E13 Miasma real prefab.");
            var aura = cloud.GetComponent<Miasma>();
            aura.maxTimer = 0.02f;
            aura.timer = 0.02f;
            var poisonProp = typeof(Zombie).GetProperty("PoisonLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Require(poisonProp != null, "E13 Zombie exposes PoisonLevel.");
            int ReadPoison(Zombie z) => (int)poisonProp.GetValue(z);
            int prevPoison = ReadPoison(target);
            int otherPoison = ReadPoison(otherLane);
            float auraDeadline = Time.realtimeSinceStartup + 1f;
            while (ReadPoison(target) == prevPoison && Time.realtimeSinceStartup < auraDeadline) yield return null;
            Require(Miasma.miasmas.Contains(aura) && ReadPoison(target) > prevPoison
                && ReadPoison(otherLane) == otherPoison,
                "E13 Miasma affects its own range and row.");
            cloud.SetActive(false);
            Require(!Miasma.miasmas.Contains(aura),
                "E13 disabled aura unregisters.");

            var textObject = GameAPP.SpawnFieldEffect(ParticleType.Perfect, new Vector3(0, 1, 0), 0);
            Require(textObject != null && textObject.TryGetComponent<TextParticle>(out _), "E13 real text effect.");
            var text = textObject.GetComponent<TextParticle>();
            text.SetText("E13");
            var label = textObject.GetComponentInChildren<TMP_Text>(true);
            var legacyLabel = textObject.GetComponentInChildren<TextMesh>(true);
            Require((label != null ? label.text : legacyLabel?.text) == "E13", "E13 text interface populates the effect.");
            text.maxTimer = 0.02f;
            float deadline = Time.realtimeSinceStartup + 2f;
            while (textObject != null && Time.realtimeSinceStartup < deadline) yield return null;
            Require(textObject == null, "E13 text effect releases its instance.");
        }
        finally
        {
            GameAPP.ChangeMusic(-1);
            GameAPP.music = previousTrack;
            GameAPP.musicDrum = previousDrum;
            Object.DestroyImmediate(audio);
            Object.DestroyImmediate(driver);
        }
        Debug.Log("[E13 FX LIVE PASS] Runtime BGM crossfade, boss track, sound, row fire, Miasma and text FX verified.");
    }
}
