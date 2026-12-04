using UnityEngine;

// Typed audio preserves the IDs of the original integer callers when the imported bank overlaps.
internal static class Port41M10Resources
{
    private static readonly SparseAssetMap<AudioClip> SoundClips = new SparseAssetMap<AudioClip>(Resources.Load<AudioClip>);
    private static readonly SparseAssetMap<AudioClip> MusicClips = new SparseAssetMap<AudioClip>(Resources.Load<AudioClip>);
    private static readonly SparseAssetMap<AudioClip> LegacyMusicAliases = new SparseAssetMap<AudioClip>(Resources.Load<AudioClip>);

    internal static AudioClip GetSound(SoundType id) => SoundClips[(int)id] ?? GameAPP.audioPrefab[(int)id];

    internal static AudioClip GetMusic(MusicType id) =>
        MusicClips[(int)id] ?? LegacyMusicAliases[(int)id] ?? GameAPP.musicPrefab[(int)id];

    internal static bool Evict() => SoundClips.EvictModeAssets() | MusicClips.EvictModeAssets() | LegacyMusicAliases.EvictModeAssets();

    internal static void Register()
    {
        RegisterAudio();
        RegisterEffects();
    }

    private static void AddSound(SoundType id, string path)
    {
        SoundClips.RegisterPath((int)id, path);
        if ((int)id > 84)
            GameAPP.audioPrefab.RegisterPath((int)id, path);
    }

    private static void AddMusic(MusicType id, string path)
    {
        MusicClips.RegisterPath((int)id, path);
        if ((int)id >= 8 && id != MusicType.Roof_pre && id != MusicType.IZ)
            GameAPP.musicPrefab.RegisterPath((int)id, path);
    }

    private static void RegisterAudio()
    {
        AddSound(SoundType.BalloonPop, "audio/sound/BalloonPop");
        AddSound(SoundType.BigSniper, "audio/sound/BigSniper");
        AddSound(SoundType.Bubble, "audio/sound/Bubble");
        AddSound(SoundType.CannonShoot, "audio/sound/CannonShoot");
        AddSound(SoundType.CattailHit, "audio/sound/CattailHit");
        AddSound(SoundType.CattailPlant1, "audio/sound/CattailPlant1");
        AddSound(SoundType.CattailPlant2, "audio/sound/CattailPlant2");
        AddSound(SoundType.Diamond, "audio/sound/Diamond");
        AddSound(SoundType.Digger, "audio/sound/Digger");
        AddSound(SoundType.DirtRise, "audio/sound/DirtRise");
        AddSound(SoundType.DolphinAppears, "audio/sound/DolphinAppears");
        AddSound(SoundType.DolphinBeforeJumping, "audio/sound/DolphinBeforeJumping");
        AddSound(SoundType.DoomSniperShoot, "audio/sound/DoomSniperShoot");
        AddSound(SoundType.DragonFlameShoot, "audio/sound/DragonFlameShoot");
        AddSound(SoundType.ExplodeSword, "audio/sound/ExplodeSword");
        AddSound(SoundType.GargantuarDeath, "audio/sound/GargantuarDeath");
        AddSound(SoundType.GargantuarThump, "audio/sound/GargantuarThump");
        AddSound(SoundType.HorseDie, "audio/sound/HorseDie");
        AddSound(SoundType.HorseHit, "audio/sound/HorseHit");
        AddSound(SoundType.HypnoCattail1, "audio/sound/HypnoCattail1");
        AddSound(SoundType.HypnoCattail2, "audio/sound/HypnoCattail2");
        AddSound(SoundType.HypnoCattail3, "audio/sound/HypnoCattail3");
        AddSound(SoundType.JackSurprise, "audio/sound/JackSurprise");
        AddSound(SoundType.JackSurprise2, "audio/sound/JackSurprise2");
        AddSound(SoundType.KirovReproting, "audio/sound/KirovReproting");
        AddSound(SoundType.Knife, "audio/sound/Knife");
        AddSound(SoundType.Laser, "audio/sound/Laser");
        AddSound(SoundType.LaserCharge, "audio/sound/LaserCharge");
        AddSound(SoundType.LaserLong, "audio/sound/LaserLong");
        AddSound(SoundType.Lighting, "audio/sound/Lighting");
        AddSound(SoundType.LimbsPop, "audio/sound/LimbsPop");
        AddSound(SoundType.NewspaperRargh, "audio/sound/NewspaperRargh");
        AddSound(SoundType.NewspaperRargh2, "audio/sound/NewspaperRargh2");
        AddSound(SoundType.NewspaperRip, "audio/sound/NewspaperRip");
        AddSound(SoundType.Pattern, "audio/sound/Pattern");
        AddSound(SoundType.PlantWater, "audio/sound/PlantWater");
        AddSound(SoundType.PogoZombie, "audio/sound/PogoZombie");
        AddSound(SoundType.PoolCleaner, "audio/sound/PoolCleaner");
        AddSound(SoundType.PotatoMine, "audio/sound/PotatoMine");
        AddSound(SoundType.ReverseExplosion, "audio/sound/ReverseExplosion");
        AddSound(SoundType.RollIn, "audio/sound/RollIn");
        AddSound(SoundType.SnowPeaSparkles, "audio/sound/SnowPeaSparkles");
        AddSound(SoundType.SnowShield, "audio/sound/SnowShield");
        AddSound(SoundType.SnowShield2, "audio/sound/SnowShield2");
        AddSound(SoundType.SnowShield3, "audio/sound/SnowShield3");
        AddSound(SoundType.SquashHmm, "audio/sound/SquashHmm");
        AddSound(SoundType.SquashHmm2, "audio/sound/SquashHmm2");
        AddSound(SoundType.Sword, "audio/sound/Sword");
        AddSound(SoundType.ThunderLightning, "audio/sound/ThunderLightning");
        AddSound(SoundType.VaseBreaking, "audio/sound/VaseBreaking");
        AddSound(SoundType.WaterBomb, "audio/sound/WaterBomb");
        AddSound(SoundType.ZombieFalling1, "audio/sound/ZombieFalling1");
        AddSound(SoundType.ZombieFalling2, "audio/sound/ZombieFalling2");
        AddSound(SoundType.bungee_scream1, "audio/sound/bungee_scream1");

        AddSound(SoundType.BalloonInflate, "sound/ballooninflate");
        AddSound(SoundType.Blover, "sound/blover");
        AddSound(SoundType.JackintheBox, "sound/jackinthebox");
        AddSound(SoundType.Swing, "sound/swing");
        AddSound(SoundType.WakeUp, "sound/wakeup");
        AddSound(SoundType.Portal, "sound/portal");
        AddSound(SoundType.MoneyFalls, "sound/moneyfalls");
        AddSound(SoundType.KernelPult, "sound/kernelpult");
        AddSound(SoundType.KernelPult2, "sound/kernelpult2");
        AddSound(SoundType.Butter, "sound/butter");
        AddSound(SoundType.Yuck, "sound/yuck");
        AddSound(SoundType.MelonImpact, "sound/melonimpact");
        AddSound(SoundType.MelonImpact2, "sound/melonimpact2");
        AddSound(SoundType.Boing, "sound/boing");
        AddSound(SoundType.Imp, "sound/imp");
        AddSound(SoundType.Imp2, "sound/imp2");
        AddSound(SoundType.Chime, "sound/chime");
        AddSound(SoundType.RVthrow, "sound/RVthrow");
        AddSound(SoundType.GraveBusterChomp, "sound/gravebusterchomp");
        AddSound(SoundType.hydraulic, "sound/hydraulic");
        AddSound(SoundType.hydraulic_short, "sound/hydraulic_short");
        AddSound(SoundType.bossboulderattack, "sound/bossboulderattack");

        AddMusic(MusicType.Boss, "audio/music/Boss");
        AddMusic(MusicType.Boss2, "audio/music/Boss2");
        AddMusic(MusicType.Day_drum, "audio/music/Day_drum");
        AddMusic(MusicType.Fog, "audio/music/Fog");
        AddMusic(MusicType.Fog_drum, "audio/music/Fog_drum");
        AddMusic(MusicType.Garden, "audio/music/Garden");
        AddMusic(MusicType.HorseBoss, "audio/music/HorseBoss");
        AddMusic(MusicType.IZ, "audio/music/IZ");
        AddMusic(MusicType.NightSnow, "audio/music/NightSnow");
        AddMusic(MusicType.NightSnow_drum, "audio/music/NightSnow_drum");
        AddMusic(MusicType.Night_drum, "audio/music/Night_drum");
        AddMusic(MusicType.Pool_drum, "audio/music/Pool_drum");
        AddMusic(MusicType.Roof, "audio/music/Roof");
        AddMusic(MusicType.RoofPool, "audio/music/RoofPool");
        AddMusic(MusicType.RoofPool_drum, "audio/music/RoofPool_drum");
        AddMusic(MusicType.Roof_drum, "audio/music/Roof_drum");
        AddMusic(MusicType.Roof_pre, "audio/music/Roof_pre");
        AddMusic(MusicType.SeaBoss, "audio/music/Seaboss");
        AddMusic(MusicType.BossJacksonDriver, "audio/music/BossJacksonDriver");
        AddMusic(MusicType.Snow, "audio/music/Snow");
        AddMusic(MusicType.Snow_boss, "audio/music/Snow_boss");
        AddMusic(MusicType.Snow_drum, "audio/music/Snow_drum");
        AddMusic(MusicType.UltimateBattle, "audio/music/UltimateBattle");
        LegacyMusicAliases.RegisterPath((int)MusicType.Loon, "music/loon");
    }

    internal static GameObject GetParticle(ParticleType id) =>
        GameAPP.particlePrefab[id == ParticleType.PotaoExplode ? 226 : (int)id];

    private static void RegisterEffects()
    {
        GameAPP.particlePrefab.RegisterPath(40, "particle/prefabs/LanternShine");
        GameAPP.particlePrefab.RegisterPath(41, "particle/prefabs/BombKirov");
        GameAPP.particlePrefab.RegisterPath(42, "particle/prefabs/BombJackbox");
        GameAPP.particlePrefab.RegisterPath(43, "particle/prefabs/LanternLaser");
        GameAPP.particlePrefab.RegisterPath(44, "particle/prefabs/StarSplat");
        GameAPP.particlePrefab.RegisterPath(45, "particle/prefabs/PickaxeStarSplat");
        GameAPP.particlePrefab.RegisterPath(46, "particle/prefabs/MagnetStarSplat");
        GameAPP.particlePrefab.RegisterPath(47, "particle/prefabs/JackboxStarSplat");
        GameAPP.particlePrefab.RegisterPath(48, "particle/prefabs/MagnetLight");
        GameAPP.particlePrefab.RegisterPath(49, "particle/prefabs/BombStarCloud");
        GameAPP.particlePrefab.RegisterPath(50, "particle/prefabs/UltimateStarSplat");
        GameAPP.particlePrefab.RegisterPath(51, "particle/prefabs/UltimateStarCloud");
        GameAPP.particlePrefab.RegisterPath(52, "particle/prefabs/SuperGloom");
        GameAPP.particlePrefab.RegisterPath(53, "particle/prefabs/LightningArcExplosion");
        GameAPP.particlePrefab.RegisterPath(54, "particle/prefabs/MachineExplodeBrown");
        GameAPP.particlePrefab.RegisterPath(55, "particle/prefabs/MelonSplat");
        GameAPP.particlePrefab.RegisterPath(56, "particle/prefabs/WinterMelonSplat");
        GameAPP.particlePrefab.RegisterPath(57, "particle/prefabs/Splat_white");
        GameAPP.particlePrefab.RegisterPath(58, "particle/prefabs/Splat_white_big");
        GameAPP.particlePrefab.RegisterPath(59, "particle/prefabs/CannonSplat");
        GameAPP.particlePrefab.RegisterPath(60, "particle/prefabs/MelonSplat_kernal");
        GameAPP.particlePrefab.RegisterPath(61, "particle/prefabs/MelonSplat_butter");
        GameAPP.particlePrefab.RegisterPath(62, "particle/prefabs/PrizeSplat");
        GameAPP.particlePrefab.RegisterPath(63, "particle/prefabs/BallFire");
        GameAPP.particlePrefab.RegisterPath(64, "particle/prefabs/BallIce");
        GameAPP.particlePrefab.RegisterPath(65, "particle/prefabs/ZumaSplat");
        GameAPP.particlePrefab.RegisterPath(66, "particle/prefabs/CannonMelonSplat");
        GameAPP.particlePrefab.RegisterPath(67, "particle/prefabs/SilverCoinSplat");
        GameAPP.particlePrefab.RegisterPath(68, "particle/prefabs/SmallCannonSplat");
        GameAPP.particlePrefab.RegisterPath(69, "particle/prefabs/SuperKillEffect");
        GameAPP.particlePrefab.RegisterPath(70, "particle/prefabs/MelonSplat_silver");
        GameAPP.particlePrefab.RegisterPath(71, "particle/prefabs/MelonSplat_gold");
        GameAPP.particlePrefab.RegisterPath(72, "particle/prefabs/Flame");
        GameAPP.particlePrefab.RegisterPath(73, "particle/prefabs/JalaedCloudSmall");
        GameAPP.particlePrefab.RegisterPath(74, "particle/prefabs/MelonSplat_fire");
        GameAPP.particlePrefab.RegisterPath(75, "particle/prefabs/BossExplosion");
        GameAPP.particlePrefab.RegisterPath(76, "particle/prefabs/SummonFireBall");
        GameAPP.particlePrefab.RegisterPath(77, "particle/prefabs/SummonIceBall");
        GameAPP.particlePrefab.RegisterPath(78, "particle/prefabs/GarlicCloud");
        GameAPP.particlePrefab.RegisterPath(79, "particle/prefabs/Fume_magnet");
        GameAPP.particlePrefab.RegisterPath(80, "particle/prefabs/Fume_iron");
        GameAPP.particlePrefab.RegisterPath(81, "particle/prefabs/Fume_helmet");
        GameAPP.particlePrefab.RegisterPath(82, "particle/prefabs/Fume_garlic");
        GameAPP.particlePrefab.RegisterPath(83, "particle/prefabs/SteelPeaSplat");
        GameAPP.particlePrefab.RegisterPath(84, "particle/prefabs/Splat_sun");
        GameAPP.particlePrefab.RegisterPath(85, "particle/prefabs/IceBallExplode");
        GameAPP.particlePrefab.RegisterPath(86, "particle/prefabs/Doom_solar");
        GameAPP.particlePrefab.RegisterPath(87, "particle/prefabs/ElectricSplat");
        GameAPP.particlePrefab.RegisterPath(88, "particle/prefabs/LanternCloud");
        GameAPP.particlePrefab.RegisterPath(89, "particle/prefabs/Fume_fire");
        GameAPP.particlePrefab.RegisterPath(90, "particle/prefabs/EmberedCloudSmall");
        GameAPP.particlePrefab.RegisterPath(91, "particle/prefabs/AttackEnergy");
        GameAPP.particlePrefab.RegisterPath(92, "particle/prefabs/DirtSplat");
        GameAPP.particlePrefab.RegisterPath(93, "particle/prefabs/BombCloud_vision");
        GameAPP.particlePrefab.RegisterPath(94, "particle/prefabs/FireOcean");
        GameAPP.particlePrefab.RegisterPath(95, "particle/prefabs/Pow");
        GameAPP.particlePrefab.RegisterPath(96, "particle/prefabs/ShootCloud");
        GameAPP.particlePrefab.RegisterPath(97, "particle/prefabs/ProtalPeaSplat");
        GameAPP.particlePrefab.RegisterPath(98, "particle/prefabs/ProtalGlow");
        GameAPP.particlePrefab.RegisterPath(99, "particle/prefabs/HypnoEmperorSkinCloud");
        GameAPP.particlePrefab.RegisterPath(100, "particle/prefabs/BombCloud_blue");
        GameAPP.particlePrefab.RegisterPath(101, "particle/prefabs/DirtSplat2");
        GameAPP.particlePrefab.RegisterPath(102, "particle/prefabs/BrownCloud_small");
        GameAPP.particlePrefab.RegisterPath(103, "particle/prefabs/FastShoot");
        GameAPP.particlePrefab.RegisterPath(104, "particle/prefabs/DirtSplat3");
        GameAPP.particlePrefab.RegisterPath(105, "particle/prefabs/BombCloud_vision_doom");
        GameAPP.particlePrefab.RegisterPath(106, "particle/prefabs/PointsSplat");
        GameAPP.particlePrefab.RegisterPath(107, "particle/prefabs/BombCloud_Darkgreen");
        GameAPP.particlePrefab.RegisterPath(108, "particle/prefabs/BombCloud_vision_water");
        GameAPP.particlePrefab.RegisterPath(109, "particle/prefabs/BambooDeath");
        GameAPP.particlePrefab.RegisterPath(110, "particle/prefabs/ShootFire");
        GameAPP.particlePrefab.RegisterPath(111, "particle/prefabs/SmallMelonSplat");
        GameAPP.particlePrefab.RegisterPath(112, "particle/prefabs/MelonSplat_hypno");
        GameAPP.particlePrefab.RegisterPath(113, "particle/prefabs/BombCloud_vision_pea");
        GameAPP.particlePrefab.RegisterPath(114, "particle/prefabs/HypnoPeaSplat");
        GameAPP.particlePrefab.RegisterPath(115, "particle/prefabs/Fume_long");
        GameAPP.particlePrefab.RegisterPath(116, "particle/prefabs/LightRedSplat");
        GameAPP.particlePrefab.RegisterPath(117, "particle/prefabs/BombCloud_sun");
        GameAPP.particlePrefab.RegisterPath(118, "particle/prefabs/BombCloud_vision_glow");
        GameAPP.particlePrefab.RegisterPath(119, "particle/prefabs/GraveSplat");
        GameAPP.particlePrefab.RegisterPath(120, "particle/prefabs/Fade");
        GameAPP.particlePrefab.RegisterPath(121, "particle/prefabs/BombCloud_black");
        GameAPP.particlePrefab.RegisterPath(122, "particle/prefabs/BigWaterSplats");
        GameAPP.particlePrefab.RegisterPath(123, "particle/prefabs/MelonSplat_magnet");
        GameAPP.particlePrefab.RegisterPath(124, "particle/prefabs/MelonSplat_iron");
        GameAPP.particlePrefab.RegisterPath(125, "particle/prefabs/MelonSplat_portal");
        GameAPP.particlePrefab.RegisterPath(126, "particle/prefabs/RandomCloud_small");
        GameAPP.particlePrefab.RegisterPath(127, "particle/prefabs/BombCloudSmall_vision");
        GameAPP.particlePrefab.RegisterPath(128, "particle/prefabs/FireCloud");
        GameAPP.particlePrefab.RegisterPath(129, "particle/prefabs/BombCloud_vison_blue");
        GameAPP.particlePrefab.RegisterPath(130, "particle/prefabs/FreeFume");
        GameAPP.particlePrefab.RegisterPath(131, "particle/prefabs/BombCloud_vision_light");
        GameAPP.particlePrefab.RegisterPath(132, "particle/prefabs/Shield");
        GameAPP.particlePrefab.RegisterPath(133, "particle/prefabs/Fume_potato");
        GameAPP.particlePrefab.RegisterPath(134, "particle/prefabs/LavaSplats");
        GameAPP.particlePrefab.RegisterPath(135, "particle/prefabs/LavaBigExplosion");
        GameAPP.particlePrefab.RegisterPath(136, "particle/prefabs/LavaPreExplode");
        GameAPP.particlePrefab.RegisterPath(137, "particle/prefabs/ShockWave");
        GameAPP.particlePrefab.RegisterPath(138, "particle/prefabs/Shield_obsidian");
        GameAPP.particlePrefab.RegisterPath(139, "particle/prefabs/Shield_machineNut");
        GameAPP.particlePrefab.RegisterPath(140, "particle/prefabs/Shield_dark");
        GameAPP.particlePrefab.RegisterPath(141, "particle/prefabs/DeathMineExplode");
        GameAPP.particlePrefab.RegisterPath(142, "particle/prefabs/Fume_torch");
        GameAPP.particlePrefab.RegisterPath(143, "particle/prefabs/IceDoomSplat_poison");
        GameAPP.particlePrefab.RegisterPath(144, "particle/prefabs/Fume_cactus");
        GameAPP.particlePrefab.RegisterPath(145, "particle/prefabs/IceTrap");
        GameAPP.particlePrefab.RegisterPath(146, "particle/prefabs/Perfect");
        GameAPP.particlePrefab.RegisterPath(147, "particle/prefabs/Great");
        GameAPP.particlePrefab.RegisterPath(148, "particle/prefabs/Good");
        GameAPP.particlePrefab.RegisterPath(149, "particle/prefabs/PotaoExplode_ice");
        GameAPP.particlePrefab.RegisterPath(150, "particle/prefabs/BombCloud_purple");
        GameAPP.particlePrefab.RegisterPath(151, "particle/prefabs/BombCloud_purple_small");
        GameAPP.particlePrefab.RegisterPath(152, "particle/prefabs/IronPeaSplat_curse");
        GameAPP.particlePrefab.RegisterPath(153, "particle/prefabs/Fume_cherry");
        GameAPP.particlePrefab.RegisterPath(154, "particle/prefabs/SteelPeaSplat_fire");
        GameAPP.particlePrefab.RegisterPath(155, "particle/prefabs/TemperExplode");
        GameAPP.particlePrefab.RegisterPath(156, "particle/prefabs/BigChomp");
        GameAPP.particlePrefab.RegisterPath(157, "particle/prefabs/ZombieNutSplat");
        GameAPP.particlePrefab.RegisterPath(158, "particle/prefabs/Fume_caltrop");
        GameAPP.particlePrefab.RegisterPath(159, "particle/prefabs/Fume_fire_zombie");
        GameAPP.particlePrefab.RegisterPath(160, "particle/prefabs/ShockWave_Small");
        GameAPP.particlePrefab.RegisterPath(161, "particle/prefabs/Fume_green");
        GameAPP.particlePrefab.RegisterPath(162, "particle/prefabs/Fume_zombie");
        GameAPP.particlePrefab.RegisterPath(163, "particle/prefabs/LostSplat");
        GameAPP.particlePrefab.RegisterPath(164, "particle/prefabs/LostSplat_big");
        GameAPP.particlePrefab.RegisterPath(165, "particle/prefabs/Dizziness");
        GameAPP.particlePrefab.RegisterPath(166, "particle/prefabs/LichenAttack");
        GameAPP.particlePrefab.RegisterPath(167, "particle/prefabs/BombCloud_white");
        GameAPP.particlePrefab.RegisterPath(168, "particle/prefabs/PuffSplat_green");
        GameAPP.particlePrefab.RegisterPath(169, "particle/prefabs/Fume_squash");
        GameAPP.particlePrefab.RegisterPath(170, "particle/prefabs/IceImpact");
        GameAPP.particlePrefab.RegisterPath(171, "particle/prefabs/BombCloud_white_poison");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.WhiteBombCloud, "particle/prefabs/WhiteBombCloud");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.BombCloud_vision_hole, "particle/prefabs/BombCloud_vision_hole");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_yellow, "particle/prefabs/Doom_yellow");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_ultiHypno, "particle/prefabs/Doom_ultiHypno");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_portal, "particle/prefabs/Doom_portal");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_fire, "particle/prefabs/Doom_fire");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_nuclear, "particle/prefabs/Doom_nuclear");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_nuclear2, "particle/prefabs/Doom_nuclear2");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_fire_big, "particle/prefabs/Doom_fire_big");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_portal_big, "particle/prefabs/Doom_portal_big");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.IceDoom_big, "particle/prefabs/IceDoom_big");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Miasma, "particle/prefabs/Miasma");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Miasma2, "particle/prefabs/Miasma2");
        GameAPP.particlePrefab.RegisterPath((int)ParticleType.Doom_shader, "particle/prefabs/Doom_shader");
        GameAPP.particlePrefab.RegisterPath(200, "particle/anim/blackhole/BlackHole");
        GameAPP.particlePrefab.RegisterPath(201, "particle/anim/blackhole/BlackHole_gold");
        GameAPP.particlePrefab.RegisterPath(202, "particle/anim/blackhole/BlackHole_gold2");
        GameAPP.particlePrefab.RegisterPath(203, "particle/anim/blackhole/时空玉米新特效\u00B7黑洞");
        GameAPP.particlePrefab.RegisterPath(204, "particle/anim/fineline/FireLine");
        GameAPP.particlePrefab.RegisterPath(205, "particle/anim/water/WaterSplash");
        GameAPP.particlePrefab.RegisterPath(206, "particle/anim/water/WaterSplashPrefab");
        GameAPP.particlePrefab.RegisterPath(207, "particle/BambooDeath");
        GameAPP.particlePrefab.RegisterPath(208, "particle/ColorfulFume");
        GameAPP.particlePrefab.RegisterPath(209, "particle/fenhelan");
        GameAPP.particlePrefab.RegisterPath(210, "particle/fire");
        GameAPP.particlePrefab.RegisterPath(211, "particle/prefabs/BombCloud_vision_hole");
        GameAPP.particlePrefab.RegisterPath(212, "particle/prefabs/Doom blackhole");
        GameAPP.particlePrefab.RegisterPath(213, "particle/prefabs/Doom_fire");
        GameAPP.particlePrefab.RegisterPath(214, "particle/prefabs/Doom_fire_big");
        GameAPP.particlePrefab.RegisterPath(215, "particle/prefabs/Doom_nuclear");
        GameAPP.particlePrefab.RegisterPath(216, "particle/prefabs/Doom_nuclear2");
        GameAPP.particlePrefab.RegisterPath(217, "particle/prefabs/Doom_portal");
        GameAPP.particlePrefab.RegisterPath(218, "particle/prefabs/Doom_portal_big");
        GameAPP.particlePrefab.RegisterPath(219, "particle/prefabs/Doom_ultiHypno");
        GameAPP.particlePrefab.RegisterPath(220, "particle/prefabs/Doom_yellow");
        GameAPP.particlePrefab.RegisterPath(221, "particle/prefabs/FumeIceDoom");
        GameAPP.particlePrefab.RegisterPath(222, "particle/prefabs/IceDoom_big");
        GameAPP.particlePrefab.RegisterPath(223, "particle/prefabs/IceShroomExplode");
        GameAPP.particlePrefab.RegisterPath(224, "particle/prefabs/Miasma");
        GameAPP.particlePrefab.RegisterPath(225, "particle/prefabs/Miasma2");
        GameAPP.particlePrefab.RegisterPath(226, "particle/prefabs/PotaoExplode");
        GameAPP.particlePrefab.RegisterPath(227, "particle/prefabs/WhiteBombCloud");

        GameAPP.gridItemPrefab.RegisterPath(0, "griditem/crater/CraterDay");
        GameAPP.gridItemPrefab.RegisterPath(1, "griditem/crater/CraterNight");
        GameAPP.gridItemPrefab.RegisterPath(2, "griditem/crater/CraterNight");
        GameAPP.gridItemPrefab.RegisterPath(3, "griditem/Ladder");
        GameAPP.gridItemPrefab.RegisterPath(4, "griditem/scarypot/ScaryPot");
        GameAPP.gridItemPrefab.RegisterPath(5, "griditem/scarypot/ScaryPot_plant");
        GameAPP.gridItemPrefab.RegisterPath(6, "griditem/scarypot/ScaryPot_zombie");
        GameAPP.gridItemPrefab.RegisterPath(7, "griditem/grave/Graves_0");
        GameAPP.gridItemPrefab.RegisterPath(8, "griditem/freezedplant/IceBlock");
        GameAPP.gridItemPrefab.RegisterPath(9, "griditem/scarypot/ScaryPot_hypnoZombie");
        GameAPP.gridItemPrefab.RegisterPath(10, "griditem/scarypot/ScaryPot_obsidian");
        GameAPP.gridItemPrefab.RegisterPath(11, "griditem/scarypot/ScaryPot_gold");
        GameAPP.gridItemPrefab.RegisterPath(12, "griditem/scarypot/ScaryPot_red");
        GameAPP.gridItemPrefab.RegisterPath(13, "griditem/grave/Graves_1");
        GameAPP.gridItemPrefab.RegisterPath(14, "griditem/grave/Graves_2");
        GameAPP.gridItemPrefab.RegisterPath(15, "griditem/grave/Graves_3");
        GameAPP.gridItemPrefab.RegisterPath(16, "griditem/grave/Graves_4");
        GameAPP.gridItemPrefab.RegisterPath(17, "griditem/grave/Graves_5");
        GameAPP.gridItemPrefab.RegisterPath(18, "griditem/grave/Graves_6");
        GameAPP.gridItemPrefab.RegisterPath(19, "griditem/grave/Graves_7");
        GameAPP.gridItemPrefab.RegisterPath(20, "griditem/grave/Graves_8");
        GameAPP.gridItemPrefab.RegisterPath(21, "griditem/grave/Graves_9");
        GameAPP.gridItemPrefab.RegisterPath(22, "griditem/grave/Graves_10");
        GameAPP.gridItemPrefab.RegisterPath(23, "griditem/grave/Graves_11");
        GameAPP.gridItemPrefab.RegisterPath(24, "griditem/Brain");
        GameAPP.gridItemPrefab.RegisterPath(25, "griditem/crater/Lava");
        GameAPP.gridItemPrefab.RegisterPath(26, "griditem/crater/treasure");
    }
}
