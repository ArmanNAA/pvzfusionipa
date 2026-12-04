internal static class ResourceCatalog
{
	private static readonly int[] CoreSoundIds = { 19, 20, 28, 29, 30, 38 };

	internal static void RegisterPaths()
	{
		RegisterSound();
		RegisterPlant();
		RegisterPrePlant();
		RegisterZombie();
		RegisterPreZombie();
		RegisterBullet();
		RegisterParticle();
		RegisterCoin();
		RegisterSprite();
		RegisterMusic();
		Port41M10Resources.Register();
		foreach (int id in CoreSoundIds)
		{
			GameAPP.audioPrefab.TryGetValue(id, out _);
		}
	}

	private static void RegisterSound()
	{
		GameAPP.audioPrefab.RegisterPath(0, "sound/bullethit/splat");
		GameAPP.audioPrefab.RegisterPath(1, "sound/bullethit/splat2");
		GameAPP.audioPrefab.RegisterPath(2, "sound/bullethit/splat3");
		GameAPP.audioPrefab.RegisterPath(3, "sound/plantshoot/throw");
		GameAPP.audioPrefab.RegisterPath(4, "sound/plantshoot/throw2");
		GameAPP.audioPrefab.RegisterPath(5, "sound/zombiedie/zombie_falling_1");
		GameAPP.audioPrefab.RegisterPath(6, "sound/zombiedie/zombie_falling_2");
		GameAPP.audioPrefab.RegisterPath(7, "sound/zombiedie/limbs_pop");
		GameAPP.audioPrefab.RegisterPath(8, "sound/zombieeat/chomp");
		GameAPP.audioPrefab.RegisterPath(9, "sound/zombieeat/chomp2");
		GameAPP.audioPrefab.RegisterPath(10, "sound/zombieeat/chompsoft");
		GameAPP.audioPrefab.RegisterPath(11, "sound/zombieeat/gulp");
		GameAPP.audioPrefab.RegisterPath(12, "sound/bullethit/plastichit");
		GameAPP.audioPrefab.RegisterPath(13, "sound/bullethit/plastichit2");
		GameAPP.audioPrefab.RegisterPath(14, "sound/bullethit/shieldhit");
		GameAPP.audioPrefab.RegisterPath(15, "sound/bullethit/shieldhit2");
		GameAPP.audioPrefab.RegisterPath(16, "sound/collectitem/points");
		GameAPP.audioPrefab.RegisterPath(17, "sound/collectitem/coin");
		GameAPP.audioPrefab.RegisterPath(18, "sound/collectitem/coin");
		GameAPP.audioPrefab.RegisterPath(19, "sound/bottonandputdown/tap", core: true);
		GameAPP.audioPrefab.RegisterPath(20, "sound/bottonandputdown/tap2", core: true);
		GameAPP.audioPrefab.RegisterPath(21, "sound/bottonandputdown/shovel");
		GameAPP.audioPrefab.RegisterPath(22, "sound/placeplant/plant");
		GameAPP.audioPrefab.RegisterPath(23, "sound/placeplant/plant2");
		GameAPP.audioPrefab.RegisterPath(24, "sound/placeplant/plant_water");
		GameAPP.audioPrefab.RegisterPath(25, "sound/placeplant/seedlift");
		GameAPP.audioPrefab.RegisterPath(26, "sound/clickfail/buzzer");
		GameAPP.audioPrefab.RegisterPath(27, "sound/bottonandputdown/bleep");
		GameAPP.audioPrefab.RegisterPath(28, "sound/bottonandputdown/gravebutton", core: true);
		GameAPP.audioPrefab.RegisterPath(29, "sound/bottonandputdown/buttonclick", core: true);
		GameAPP.audioPrefab.RegisterPath(30, "sound/bottonandputdown/pause", core: true);
		GameAPP.audioPrefab.RegisterPath(31, "sound/textsound/readysetplant");
		GameAPP.audioPrefab.RegisterPath(32, "sound/textsound/hugewave");
		GameAPP.audioPrefab.RegisterPath(33, "sound/textsound/finalwave");
		GameAPP.audioPrefab.RegisterPath(34, "sound/textsound/awooga");
		GameAPP.audioPrefab.RegisterPath(35, "sound/textsound/siren");
		GameAPP.audioPrefab.RegisterPath(37, "sound/award/lightfill");
		GameAPP.audioPrefab.RegisterPath(38, "sound/bottonandputdown/roll_in", core: true);
		GameAPP.audioPrefab.RegisterPath(39, "sound/bomb/reverse_explosion");
		GameAPP.audioPrefab.RegisterPath(40, "sound/bomb/cherrybomb");
		GameAPP.audioPrefab.RegisterPath(41, "sound/bomb/doomshroom");
		GameAPP.audioPrefab.RegisterPath(42, "sound/bomb/jalapeno");
		GameAPP.audioPrefab.RegisterPath(43, "sound/bomb/explosion");
		GameAPP.audioPrefab.RegisterPath(44, "sound/zombie/newspaper_rip");
		GameAPP.audioPrefab.RegisterPath(45, "sound/zombie/newspaper_rarrgh");
		GameAPP.audioPrefab.RegisterPath(46, "sound/zombie/newspaper_rarrgh2");
		GameAPP.audioPrefab.RegisterPath(47, "sound/bomb/potato_mine");
		GameAPP.audioPrefab.RegisterPath(48, "sound/plant/dirt_rise");
		GameAPP.audioPrefab.RegisterPath(49, "sound/plant/bigchomp");
		GameAPP.audioPrefab.RegisterPath(50, "sound/zombie/grassstep");
		GameAPP.audioPrefab.RegisterPath(51, "sound/zombie/polevault");
		GameAPP.audioPrefab.RegisterPath(52, "sound/lose/losemusic");
		GameAPP.audioPrefab.RegisterPath(53, "sound/plant/bowling");
		GameAPP.audioPrefab.RegisterPath(54, "sound/plant/bowlingimpact");
		GameAPP.audioPrefab.RegisterPath(55, "sound/plant/bowlingimpact2");
		GameAPP.audioPrefab.RegisterPath(56, "sound/plant/plantgrow");
		GameAPP.audioPrefab.RegisterPath(57, "sound/plant/puff");
		GameAPP.audioPrefab.RegisterPath(58, "sound/plant/fume");
		GameAPP.audioPrefab.RegisterPath(59, "sound/fire/ignite");
		GameAPP.audioPrefab.RegisterPath(60, "sound/fire/ignite2");
		GameAPP.audioPrefab.RegisterPath(61, "sound/fire/firepea");
		GameAPP.audioPrefab.RegisterPath(62, "sound/plant/floop");
		GameAPP.audioPrefab.RegisterPath(63, "sound/plant/mindcontrolled");
		GameAPP.audioPrefab.RegisterPath(64, "sound/zombie/bonk");
		GameAPP.audioPrefab.RegisterPath(65, "sound/item/fertilizer");
		GameAPP.audioPrefab.RegisterPath(66, "sound/item/prize");
		GameAPP.audioPrefab.RegisterPath(67, "sound/zombie/frozen");
		GameAPP.audioPrefab.RegisterPath(68, "sound/plant/snow_pea_sparkles");
		GameAPP.audioPrefab.RegisterPath(69, "sound/zombie/dancer");
		GameAPP.audioPrefab.RegisterPath(70, "sound/bomb/SmallDoom");
		GameAPP.audioPrefab.RegisterPath(71, "sound/placeplant/plant_water");
		GameAPP.audioPrefab.RegisterPath(72, "sound/plant/squash_hmm");
		GameAPP.audioPrefab.RegisterPath(73, "sound/plant/squash_hmm2");
		GameAPP.audioPrefab.RegisterPath(74, "sound/plant/gargantuar_thump");
		GameAPP.audioPrefab.RegisterPath(75, "sound/zombie/zombiesplash");
		GameAPP.audioPrefab.RegisterPath(76, "sound/zombie/zamboni");
		GameAPP.audioPrefab.RegisterPath(77, "sound/zombie/balloon_pop");
		GameAPP.audioPrefab.RegisterPath(78, "sound/zombie/dolphin_appears");
		GameAPP.audioPrefab.RegisterPath(79, "sound/zombie/dolphin_before_jumping");
		GameAPP.audioPrefab.RegisterPath(80, "sound/girl/Cattail_hit");
		GameAPP.audioPrefab.RegisterPath(81, "sound/girl/Cattail_Plant1");
		GameAPP.audioPrefab.RegisterPath(82, "sound/girl/Cattail_Plant2");
		GameAPP.audioPrefab.RegisterPath(83, "sound/plant/magnetshroom");
		GameAPP.audioPrefab.RegisterPath(84, "music/winmusic");
	}

	private static void RegisterPlant()
	{
		GameAPP.plantPrefab.RegisterPath(0, "plants/peashooter/PeashooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1, "plants/sunflower/SunflowerPrefab");
		GameAPP.plantPrefab.RegisterPath(2, "plants/cherrybomb/CherryBombPrefab");
		GameAPP.plantPrefab.RegisterPath(3, "plants/wallnut/WallNutPrefab");
		GameAPP.plantPrefab.RegisterPath(4, "plants/potatomine/PotatoMinePrefab");
		GameAPP.plantPrefab.RegisterPath(5, "plants/chomper/ChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(6, "plants/smallpuff/SmallPuffPrefab");
		GameAPP.plantPrefab.RegisterPath(7, "plants/fumeshroom/FumeShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(8, "plants/hypnoshroom/HypnoShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(9, "plants/scaredyshroom/ScaredyShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(10, "plants/iceshroom/IceShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(11, "plants/doomshroom/DoomShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(12, "plants/lilypad/LilyPadPrefab");
		GameAPP.plantPrefab.RegisterPath(13, "plants/squash/SquashPrefab");
		GameAPP.plantPrefab.RegisterPath(14, "plants/threepeater/ThreePeaterPrefab");
		GameAPP.plantPrefab.RegisterPath(15, "plants/tanglekelp/TanglekelpPrefab");
		GameAPP.plantPrefab.RegisterPath(16, "plants/jalapeno/JalapenoPrefab");
		GameAPP.plantPrefab.RegisterPath(17, "plants/caltrop/CaltropPrefab");
		GameAPP.plantPrefab.RegisterPath(18, "plants/torchwood/TorchWoodPrefab");
		GameAPP.plantPrefab.RegisterPath(251, "plants/travel/supersunnut/BigSunNutPrefab");
		GameAPP.plantPrefab.RegisterPath(252, "plants/uniqueplants/plantgirls/cattail/CattailPrefab");
		GameAPP.plantPrefab.RegisterPath(253, "plants/uniqueplants/wheat/WheatPrefab");
		GameAPP.plantPrefab.RegisterPath(254, "plants/uniqueplants/endoflame/EndoFlamePrefab");
		GameAPP.plantPrefab.RegisterPath(255, "plants/wallnut/BigWallNutPrefab");
		GameAPP.plantPrefab.RegisterPath(256, "plants/present/PresentPrefab");
		GameAPP.plantPrefab.RegisterPath(900, "plants/travel/hyponot/HypnoEmperorPrefab");
		GameAPP.plantPrefab.RegisterPath(901, "plants/ultimategatling/UltimateGatlingPrefab");
		GameAPP.plantPrefab.RegisterPath(902, "plants/torchwood/ultimatetorch/UltimateTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(903, "plants/_mixer/superchomper/UltimateChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(904, "plants/_mixer/icedoomfume/FinalFumePrefab");
		GameAPP.plantPrefab.RegisterPath(905, "plants/travel/supersunnut/SuperSunNutPrefab");
		GameAPP.plantPrefab.RegisterPath(906, "plants/travel/obsidianspike/ObsidianSpikePrefab");
		GameAPP.plantPrefab.RegisterPath(1000, "plants/_mixer/peasunflower/PeaSunFlowerPrefab");
		GameAPP.plantPrefab.RegisterPath(1001, "plants/_mixer/cherryshooter/CherryshooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1002, "plants/_mixer/sunbomb/SunBombPrefab");
		GameAPP.plantPrefab.RegisterPath(1003, "plants/_mixer/cherrynut/CherryNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1004, "plants/_mixer/nutshooter/NutShooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1005, "plants/_mixer/supercherryshooter/SuperCherryShooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1006, "plants/_mixer/sunnut/SunNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1007, "plants/_mixer/peamine/PeaMinePrefab");
		GameAPP.plantPrefab.RegisterPath(1008, "plants/_mixer/doublecherry/DoubleCherryPrefab");
		GameAPP.plantPrefab.RegisterPath(1009, "plants/_mixer/sunmine/SunMinePrefab");
		GameAPP.plantPrefab.RegisterPath(1010, "plants/_mixer/potatonut/PotatoNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1011, "plants/_mixer/peachomper/PeaChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1012, "plants/_mixer/nutchomper/NutChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1013, "plants/_mixer/superchomper/SuperChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1014, "plants/_mixer/sunchomper/SunChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1015, "plants/_mixer/potatochomper/PotatoChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1016, "plants/_mixer/cherrychomper/CherryChomperPrefab");
		GameAPP.plantPrefab.RegisterPath(1017, "plants/_mixer/cherrygatlingpea/CherryGatlingPrefab");
		GameAPP.plantPrefab.RegisterPath(1018, "plants/_mixer/peasmallpuff/PeaSmallPuffPrefab");
		GameAPP.plantPrefab.RegisterPath(1019, "plants/_mixer/doublepuff/DoublePuffPrefab");
		GameAPP.plantPrefab.RegisterPath(1020, "plants/_mixer/ironpea/IronPeaPrefab");
		GameAPP.plantPrefab.RegisterPath(1021, "plants/_mixer/puffnut/PuffNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1022, "plants/_mixer/hypnopuff/HypnoPuffPrefab");
		GameAPP.plantPrefab.RegisterPath(1023, "plants/_mixer/hypnofume/HypnoFumePrefab");
		GameAPP.plantPrefab.RegisterPath(1024, "plants/_mixer/scaredyhypno/ScaredyHypnoPrefab");
		GameAPP.plantPrefab.RegisterPath(1025, "plants/_mixer/scaredfume/ScaredFumePrefab");
		GameAPP.plantPrefab.RegisterPath(1026, "plants/_mixer/superhypno/SuperHypnoPrefab");
		GameAPP.plantPrefab.RegisterPath(1027, "plants/tallnut/TallNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1028, "plants/tallnut/TallNutFootballPrefab");
		GameAPP.plantPrefab.RegisterPath(1029, "plants/wallnut/IronNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1030, "plants/doublepea/DoubleShooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1031, "plants/sunshroom/SunShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(1032, "plants/gatlingpea/GatlingPeaPrefab");
		GameAPP.plantPrefab.RegisterPath(1033, "plants/twinflower/TwinFlowerPrefab");
		GameAPP.plantPrefab.RegisterPath(1034, "plants/showpeashooter/SnowPeashooterPrefab");
		GameAPP.plantPrefab.RegisterPath(1035, "plants/_mixer/icepuff/IcePuffPrefab");
		GameAPP.plantPrefab.RegisterPath(1036, "plants/_mixer/smalliceshroom/SmallIceShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(1037, "plants/_mixer/icefumeshroom/IceFumeShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(1038, "plants/_mixer/icescaredyshroom/IceScaredyShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(1039, "plants/tallnut/TallIceNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1040, "plants/_mixer/icedoom/IceDoomPrefab");
		GameAPP.plantPrefab.RegisterPath(1041, "plants/_mixer/icehypno/IceHypnoPrefab");
		GameAPP.plantPrefab.RegisterPath(1042, "plants/_mixer/scaredydoom/ScaredyDoomPrefab");
		GameAPP.plantPrefab.RegisterPath(1043, "plants/_mixer/doomfume/DoomFumePrefab");
		GameAPP.plantPrefab.RegisterPath(1044, "plants/_mixer/doompuff/PuffDoomPrefab");
		GameAPP.plantPrefab.RegisterPath(1045, "plants/_mixer/hypnodoom/HypnoDoomPrefab");
		GameAPP.plantPrefab.RegisterPath(1046, "plants/_mixer/icedoomfume/IceDoomFumePrefab");
		GameAPP.plantPrefab.RegisterPath(1047, "plants/_mixer/threesquash/ThreeSquashPrefab");
		GameAPP.plantPrefab.RegisterPath(1048, "plants/wallnut/caltropnut/CaltropNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1049, "plants/_mixer/jalatang/JalatangPrefab");
		GameAPP.plantPrefab.RegisterPath(1050, "plants/_mixer/squashtang/SquashtangPrefab");
		GameAPP.plantPrefab.RegisterPath(1051, "plants/_mixer/threetang/ThreetangPrefab");
		GameAPP.plantPrefab.RegisterPath(1052, "plants/torchwood/supertorch/SuperTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(1053, "plants/torchwood/jalatorch/JalaTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(1054, "plants/squash/JalaSquashPrefab");
		GameAPP.plantPrefab.RegisterPath(1055, "plants/_mixer/threetorch/ThreeTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(1056, "plants/_mixer/kelptorch/KelpTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(1057, "plants/squash/FireSquashPrefab");
		GameAPP.plantPrefab.RegisterPath(1058, "plants/threepeater/DarkThreePeaterPrefab");
		GameAPP.plantPrefab.RegisterPath(1059, "plants/torchwood/SquashTorchPrefab");
		GameAPP.plantPrefab.RegisterPath(1060, "plants/caltrop/spikerock/SpikerockPrefab");
		GameAPP.plantPrefab.RegisterPath(1061, "plants/caltrop/firespike/FireSpikePrefab");
		GameAPP.plantPrefab.RegisterPath(1062, "plants/caltrop/jalaspike/JalaSpikePrefab");
		GameAPP.plantPrefab.RegisterPath(1063, "plants/caltrop/squashspike/SquashSpikePrefab");
		GameAPP.plantPrefab.RegisterPath(1064, "plants/caltrop/threespike/ThreeSpikePrefab");
		GameAPP.plantPrefab.RegisterPath(1065, "plants/_mixer/doublepuff/GatlingPuffPrefab");
		GameAPP.plantPrefab.RegisterPath(1066, "plants/_mixer/superkelp/SuperKelpPrefab");
		GameAPP.plantPrefab.RegisterPath(1067, "plants/cattailplant/CattailPlantPrefab");
		GameAPP.plantPrefab.RegisterPath(1068, "plants/cattailplant/IceCattailPrefab");
		GameAPP.plantPrefab.RegisterPath(1069, "plants/cattailplant/FireCattailPrefab");
		GameAPP.plantPrefab.RegisterPath(1070, "plants/gloomshroom/GloomShroomPrefab");
		GameAPP.plantPrefab.RegisterPath(1071, "plants/gloomshroom/FireGloomPrefab");
		GameAPP.plantPrefab.RegisterPath(1072, "plants/gloomshroom/IceGloomPrefab");
		GameAPP.plantPrefab.RegisterPath(1073, "plants/tallnut/TallFireNutPrefab");
		GameAPP.plantPrefab.RegisterPath(1074, "plants/caltrop/spikerock/IceSpikerockPrefab");
		GameAPP.plantPrefab.RegisterPath(1075, "plants/caltrop/spikerock/FireSpikerockPrefab");
	}

	private static void RegisterPrePlant()
	{
		GameAPP.prePlantPrefab.RegisterPath(0, "plants/peashooter/PeaShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1, "plants/sunflower/SunflowerPreview");
		GameAPP.prePlantPrefab.RegisterPath(2, "plants/cherrybomb/CherryBombPreview");
		GameAPP.prePlantPrefab.RegisterPath(3, "plants/wallnut/WallNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(4, "plants/potatomine/PotatoMinePreview");
		GameAPP.prePlantPrefab.RegisterPath(5, "plants/chomper/ChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(6, "plants/smallpuff/SmallPuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(7, "plants/fumeshroom/FumeShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(8, "plants/hypnoshroom/HypnoShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(9, "plants/scaredyshroom/ScaredyShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(10, "plants/iceshroom/IceShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(11, "plants/doomshroom/DoomShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(12, "plants/lilypad/LilyPadPreview");
		GameAPP.prePlantPrefab.RegisterPath(13, "plants/squash/SquashPreview");
		GameAPP.prePlantPrefab.RegisterPath(14, "plants/threepeater/ThreePeaterPreview");
		GameAPP.prePlantPrefab.RegisterPath(15, "plants/tanglekelp/TanglekelpPreview");
		GameAPP.prePlantPrefab.RegisterPath(16, "plants/jalapeno/JalapenoPreview");
		GameAPP.prePlantPrefab.RegisterPath(17, "plants/caltrop/CaltropPreview");
		GameAPP.prePlantPrefab.RegisterPath(18, "plants/torchwood/TorchWoodPreview");
		GameAPP.prePlantPrefab.RegisterPath(252, "plants/uniqueplants/plantgirls/cattail/CattailPreview");
		GameAPP.prePlantPrefab.RegisterPath(253, "plants/uniqueplants/wheat/WheatPreview");
		GameAPP.prePlantPrefab.RegisterPath(254, "plants/uniqueplants/endoflame/EndoFlamePreview");
		GameAPP.prePlantPrefab.RegisterPath(256, "plants/present/PresentPreview");
		GameAPP.prePlantPrefab.RegisterPath(900, "plants/travel/hyponot/HypnoEmperorPreview");
		GameAPP.prePlantPrefab.RegisterPath(901, "plants/ultimategatling/UltimateGatlingPreview");
		GameAPP.prePlantPrefab.RegisterPath(902, "plants/torchwood/ultimatetorch/UltimateTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(903, "plants/_mixer/superchomper/UltimateChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(904, "plants/_mixer/icedoomfume/FinalFumePreview");
		GameAPP.prePlantPrefab.RegisterPath(905, "plants/travel/supersunnut/SuperSunNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(906, "plants/travel/obsidianspike/ObsidianSpikePreview");
		GameAPP.prePlantPrefab.RegisterPath(1000, "plants/_mixer/peasunflower/PeaSunFlowerPreview");
		GameAPP.prePlantPrefab.RegisterPath(1001, "plants/_mixer/cherryshooter/CherryShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1002, "plants/_mixer/sunbomb/SunBombPreview");
		GameAPP.prePlantPrefab.RegisterPath(1003, "plants/_mixer/cherrynut/CherryNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1004, "plants/_mixer/nutshooter/NutShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1005, "plants/_mixer/supercherryshooter/SuperCherryShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1006, "plants/_mixer/sunnut/SunNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1007, "plants/_mixer/peamine/PeaMinePreview");
		GameAPP.prePlantPrefab.RegisterPath(1008, "plants/_mixer/doublecherry/DoubleCherryPreview");
		GameAPP.prePlantPrefab.RegisterPath(1009, "plants/_mixer/sunmine/SunMinePreview");
		GameAPP.prePlantPrefab.RegisterPath(1010, "plants/_mixer/potatonut/PotatoNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1011, "plants/_mixer/peachomper/PeaChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1012, "plants/_mixer/nutchomper/NutChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1013, "plants/_mixer/superchomper/SuperChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1014, "plants/_mixer/sunchomper/SunChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1015, "plants/_mixer/potatochomper/PotatoChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1016, "plants/_mixer/cherrychomper/CherryChomperPreview");
		GameAPP.prePlantPrefab.RegisterPath(1017, "plants/_mixer/cherrygatlingpea/CherryGatlingPreview");
		GameAPP.prePlantPrefab.RegisterPath(1018, "plants/_mixer/peasmallpuff/PeaSmallPuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(1019, "plants/_mixer/doublepuff/DoublePuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(1020, "plants/_mixer/ironpea/IronPeaPreview");
		GameAPP.prePlantPrefab.RegisterPath(1021, "plants/_mixer/puffnut/PuffNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1022, "plants/_mixer/hypnopuff/HypnoPuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(1023, "plants/_mixer/hypnofume/HypnoFumePreview");
		GameAPP.prePlantPrefab.RegisterPath(1024, "plants/_mixer/scaredyhypno/ScaredyHypnoPreview");
		GameAPP.prePlantPrefab.RegisterPath(1025, "plants/_mixer/scaredfume/ScaredFumePreview");
		GameAPP.prePlantPrefab.RegisterPath(1026, "plants/_mixer/superhypno/SuperHypnoPreview");
		GameAPP.prePlantPrefab.RegisterPath(1027, "plants/tallnut/TallNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1028, "plants/tallnut/TallNutFootballPreview");
		GameAPP.prePlantPrefab.RegisterPath(1029, "plants/wallnut/IronNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1030, "plants/doublepea/DoubleShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1031, "plants/sunshroom/SunShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1032, "plants/gatlingpea/GatlingPeaPreview");
		GameAPP.prePlantPrefab.RegisterPath(1033, "plants/twinflower/TwinFlowerPreview");
		GameAPP.prePlantPrefab.RegisterPath(1034, "plants/showpeashooter/SnowPeaShooterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1035, "plants/_mixer/icepuff/IcePuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(1036, "plants/_mixer/smalliceshroom/SmallIceShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1037, "plants/_mixer/icefumeshroom/IceFumeShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1038, "plants/_mixer/icescaredyshroom/IceScaredyShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1039, "plants/tallnut/TallIceNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1040, "plants/_mixer/icedoom/IceDoomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1041, "plants/_mixer/icehypno/IceHypnoPreview");
		GameAPP.prePlantPrefab.RegisterPath(1042, "plants/_mixer/scaredydoom/ScaredyDoomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1043, "plants/_mixer/doomfume/DoomFumePreview");
		GameAPP.prePlantPrefab.RegisterPath(1044, "plants/_mixer/doompuff/PuffDoomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1045, "plants/_mixer/hypnodoom/HypnoDoomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1046, "plants/_mixer/icedoomfume/IceDoomFumePreview");
		GameAPP.prePlantPrefab.RegisterPath(1047, "plants/_mixer/threesquash/ThreeSquashPreview");
		GameAPP.prePlantPrefab.RegisterPath(1048, "plants/wallnut/caltropnut/CaltropNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1049, "plants/_mixer/jalatang/JalatangPreview");
		GameAPP.prePlantPrefab.RegisterPath(1050, "plants/_mixer/squashtang/SquashtangPreview");
		GameAPP.prePlantPrefab.RegisterPath(1051, "plants/_mixer/threetang/ThreetangPreview");
		GameAPP.prePlantPrefab.RegisterPath(1052, "plants/torchwood/supertorch/SuperTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(1053, "plants/torchwood/jalatorch/JalaTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(1054, "plants/squash/JalaSquashPreview");
		GameAPP.prePlantPrefab.RegisterPath(1055, "plants/_mixer/threetorch/ThreeTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(1056, "plants/_mixer/kelptorch/KelpTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(1057, "plants/squash/FireSquashPreview");
		GameAPP.prePlantPrefab.RegisterPath(1058, "plants/threepeater/DarkThreePeaterPreview");
		GameAPP.prePlantPrefab.RegisterPath(1059, "plants/torchwood/SquashTorchPreview");
		GameAPP.prePlantPrefab.RegisterPath(1060, "plants/caltrop/spikerock/SpikeRockPreview");
		GameAPP.prePlantPrefab.RegisterPath(1061, "plants/caltrop/firespike/FireSpikePreview");
		GameAPP.prePlantPrefab.RegisterPath(1062, "plants/caltrop/jalaspike/JalaSpikePreview");
		GameAPP.prePlantPrefab.RegisterPath(1063, "plants/caltrop/squashspike/SquashSpikePreview");
		GameAPP.prePlantPrefab.RegisterPath(1064, "plants/caltrop/threespike/ThreeSpikePreview");
		GameAPP.prePlantPrefab.RegisterPath(1065, "plants/_mixer/doublepuff/GatlingPuffPreview");
		GameAPP.prePlantPrefab.RegisterPath(1066, "plants/_mixer/superkelp/SuperKelpPreview");
		GameAPP.prePlantPrefab.RegisterPath(1067, "plants/cattailplant/CattailPlantPreview");
		GameAPP.prePlantPrefab.RegisterPath(1068, "plants/cattailplant/IceCattailPreview");
		GameAPP.prePlantPrefab.RegisterPath(1069, "plants/cattailplant/FireCattailPreview");
		GameAPP.prePlantPrefab.RegisterPath(1070, "plants/gloomshroom/GloomShroomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1071, "plants/gloomshroom/FireGloomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1072, "plants/gloomshroom/IceGloomPreview");
		GameAPP.prePlantPrefab.RegisterPath(1073, "plants/tallnut/TallFireNutPreview");
		GameAPP.prePlantPrefab.RegisterPath(1074, "plants/caltrop/spikerock/IceSpikeRockPreview");
		GameAPP.prePlantPrefab.RegisterPath(1075, "plants/caltrop/spikerock/FireSpikeRockPreview");
	}

	private static void RegisterZombie()
	{
		GameAPP.zombiePrefab.RegisterPath(0, "zombies/zombie/Zombie");
		GameAPP.zombiePrefab.RegisterPath(1, "zombies/_prefab/FlagZombie");
		GameAPP.zombiePrefab.RegisterPath(2, "zombies/zombie/ConeZombie");
		GameAPP.zombiePrefab.RegisterPath(3, "zombies/zombie_polevaulter/PolevaulterZombie");
		GameAPP.zombiePrefab.RegisterPath(4, "zombies/zombie/BucketZombie");
		GameAPP.zombiePrefab.RegisterPath(5, "zombies/paperzombie/PaperZombie");
		GameAPP.zombiePrefab.RegisterPath(6, "zombies/zombie_polevaulter/dance/DancePolevaulterPrefab");
		GameAPP.zombiePrefab.RegisterPath(7, "zombies/zombie_polevaulter/dance/DancePolevaulter2Prefab");
		GameAPP.zombiePrefab.RegisterPath(8, "zombies/door/ZombieDoor");
		GameAPP.zombiePrefab.RegisterPath(9, "zombies/zombie_football/Zombie_footballPrefab");
		GameAPP.zombiePrefab.RegisterPath(10, "zombies/zombie_jackson/Zombie_JacksonPrefab");
		GameAPP.zombiePrefab.RegisterPath(11, "zombies/zombie/inwater/ZombieDuck");
		GameAPP.zombiePrefab.RegisterPath(12, "zombies/zombie/inwater/ZombieDuckCone");
		GameAPP.zombiePrefab.RegisterPath(13, "zombies/zombie/inwater/ZombieDuckBucket");
		GameAPP.zombiePrefab.RegisterPath(14, "zombies/submarinezombie/SubmarineZombiePrefab");
		GameAPP.zombiePrefab.RegisterPath(15, "zombies/paperzombie/PaperZombie95");
		GameAPP.zombiePrefab.RegisterPath(16, "zombies/zombie_driver/ZombieDriverPrefab");
		GameAPP.zombiePrefab.RegisterPath(17, "zombies/zombie_snorkle/Zombie_snorklePrefab");
		GameAPP.zombiePrefab.RegisterPath(18, "zombies/zombie_driver/superdriver/SuperDriverPrefab");
		GameAPP.zombiePrefab.RegisterPath(19, "zombies/zombie_dolphinrider/DolphinriderPrefab");
		GameAPP.zombiePrefab.RegisterPath(20, "zombies/zombie_drown/DrownZombie");
		GameAPP.zombiePrefab.RegisterPath(21, "zombies/zombie/DollDiamondZombie");
		GameAPP.zombiePrefab.RegisterPath(22, "zombies/zombie/DollGoldZombie");
		GameAPP.zombiePrefab.RegisterPath(23, "zombies/zombie/DollSilverZombie");
		GameAPP.zombiePrefab.RegisterPath(100, "zombies/plantzombie/PeaShooterZ");
		GameAPP.zombiePrefab.RegisterPath(101, "zombies/plantzombie/CherryShooterZ");
		GameAPP.zombiePrefab.RegisterPath(102, "zombies/plantzombie/SuperCherryZ");
		GameAPP.zombiePrefab.RegisterPath(103, "zombies/plantzombie/WallNutZ");
		GameAPP.zombiePrefab.RegisterPath(104, "zombies/plantzombie/paper/CherryPaper");
		GameAPP.zombiePrefab.RegisterPath(105, "zombies/zombie/RandomZombie");
		GameAPP.zombiePrefab.RegisterPath(106, "zombies/plantzombie/BucketNutZ");
		GameAPP.zombiePrefab.RegisterPath(107, "zombies/plantzombie/cherrynutz/CherryNutZ");
		GameAPP.zombiePrefab.RegisterPath(108, "zombies/plantzombie/ironpeaz/IronPeaZPrefab");
		GameAPP.zombiePrefab.RegisterPath(109, "zombies/zombie_football/tallnutfootballz/TallNutFootballZPrefab");
		GameAPP.zombiePrefab.RegisterPath(110, "zombies/zombie/RandomPlusZombie");
		GameAPP.zombiePrefab.RegisterPath(111, "zombies/plantzombie/tallicenutz/TallIceNutZ");
		GameAPP.zombiePrefab.RegisterPath(200, "zombies/intravel/supersubmarine/SuperSubmarinePrefab");
		GameAPP.zombiePrefab.RegisterPath(201, "zombies/intravel/jacksondriver/JacksonDriverPrefab");
		GameAPP.zombiePrefab.RegisterPath(202, "zombies/intravel/footballdrown/FootballDrownPrefab");
		GameAPP.zombiePrefab.RegisterPath(203, "zombies/intravel/cherrypaper95/CherryPaper95");
	}

	private static void RegisterPreZombie()
	{
		GameAPP.preZombiePrefab.RegisterPath(0, "zombies/zombie/ZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(1, "zombies/zombie/ZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(2, "zombies/zombie/ConeZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(3, "zombies/zombie_polevaulter/PolevaulterZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(4, "zombies/zombie/BucketZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(5, "zombies/paperzombie/PaperZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(8, "zombies/door/ZombieDoorPreview");
		GameAPP.preZombiePrefab.RegisterPath(9, "zombies/zombie_football/Zombie_footballPreview");
		GameAPP.preZombiePrefab.RegisterPath(10, "zombies/zombie_jackson/Zombie_JacksonPreview");
		GameAPP.preZombiePrefab.RegisterPath(14, "zombies/submarinezombie/SubmarineZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(16, "zombies/zombie_driver/ZombieDriverPreview");
		GameAPP.preZombiePrefab.RegisterPath(17, "zombies/zombie_snorkle/Zombie_snorklePreview");
		GameAPP.preZombiePrefab.RegisterPath(19, "zombies/zombie_dolphinrider/DolphinriderPreview");
		GameAPP.preZombiePrefab.RegisterPath(104, "zombies/plantzombie/paper/CherryPaperPreview");
		GameAPP.preZombiePrefab.RegisterPath(105, "zombies/zombie/RandomZombiePreview");
		GameAPP.preZombiePrefab.RegisterPath(109, "zombies/zombie_football/tallnutfootballz/TallNutFootballZPreview");
	}

	private static void RegisterBullet()
	{
		GameAPP.bulletPrefab.RegisterPath(0, "bullet/prefabs/ProjectilePea");
		GameAPP.bulletPrefab.RegisterPath(1, "bullet/prefabs/CherryBullet");
		GameAPP.bulletPrefab.RegisterPath(2, "bullet/prefabs/NutBullet");
		GameAPP.bulletPrefab.RegisterPath(3, "bullet/prefabs/SuperCherryBullet");
		GameAPP.bulletPrefab.RegisterPath(4, "bullet/prefabs/zombieblock1");
		GameAPP.bulletPrefab.RegisterPath(5, "bullet/prefabs/zombieblock2");
		GameAPP.bulletPrefab.RegisterPath(6, "bullet/prefabs/zombieblock3");
		GameAPP.bulletPrefab.RegisterPath(7, "bullet/prefabs/ProjectilePotato");
		GameAPP.bulletPrefab.RegisterPath(8, "bullet/prefabs/BulletSun");
		GameAPP.bulletPrefab.RegisterPath(9, "bullet/prefabs/Puff");
		GameAPP.bulletPrefab.RegisterPath(10, "bullet/prefabs/PuffPea");
		GameAPP.bulletPrefab.RegisterPath(11, "bullet/prefabs/ProjectileIronPea");
		GameAPP.bulletPrefab.RegisterPath(12, "bullet/threespikebullet/ThreeSpikeBullet");
		GameAPP.bulletPrefab.RegisterPath(13, "bullet/prefabs/PuffRandomColor");
		GameAPP.bulletPrefab.RegisterPath(14, "bullet/prefabs/PuffLove");
		GameAPP.bulletPrefab.RegisterPath(15, "bullet/prefabs/ProjectileSnowPea");
		GameAPP.bulletPrefab.RegisterPath(16, "bullet/prefabs/PuffSnowPea");
		GameAPP.bulletPrefab.RegisterPath(17, "bullet/prefabs/ProjectileIcicle");
		GameAPP.bulletPrefab.RegisterPath(18, "bullet/prefabs/ProjectileIcicleSmall");
		GameAPP.bulletPrefab.RegisterPath(19, "bullet/prefabs/FirePuffPea");
		GameAPP.bulletPrefab.RegisterPath(20, "bullet/prefabs/TrackBullet");
		GameAPP.bulletPrefab.RegisterPath(21, "bullet/prefabs/PuffSnow");
		GameAPP.bulletPrefab.RegisterPath(22, "bullet/prefabs/PuffBlack");
		GameAPP.bulletPrefab.RegisterPath(23, "bullet/prefabs/DoomBullet");
		GameAPP.bulletPrefab.RegisterPath(24, "bullet/prefabs/IceDoomBullet");
		GameAPP.bulletPrefab.RegisterPath(25, "bullet/prefabs/FirePea1");
		GameAPP.bulletPrefab.RegisterPath(26, "bullet/prefabs/FirePea2");
		GameAPP.bulletPrefab.RegisterPath(27, "bullet/prefabs/FirePea3");
		GameAPP.bulletPrefab.RegisterPath(28, "bullet/prefabs/SquashBullet");
		GameAPP.bulletPrefab.RegisterPath(29, "bullet/prefabs/TangkelpBullet");
		GameAPP.bulletPrefab.RegisterPath(30, "bullet/prefabs/FirekelpBullet");
		GameAPP.bulletPrefab.RegisterPath(31, "bullet/firecherryan/FireCherry");
		GameAPP.bulletPrefab.RegisterPath(32, "bullet/prefabs/SquashKelpBullet");
		GameAPP.bulletPrefab.RegisterPath(33, "bullet/prefabs/ProjectileCactus");
		GameAPP.bulletPrefab.RegisterPath(34, "bullet/prefabs/ProjectileIceCactus");
		GameAPP.bulletPrefab.RegisterPath(35, "bullet/prefabs/ProjectileFireCactus");
		GameAPP.bulletPrefab.RegisterPath(36, "bullet/prefabs/CherrySquashBullet");
	}

	private static void RegisterParticle()
	{
		GameAPP.particlePrefab.RegisterPath(0, "particle/prefabs/PeaSplat");
		GameAPP.particlePrefab.RegisterPath(1, "particle/prefabs/Dirt");
		GameAPP.particlePrefab.RegisterPath(2, "particle/prefabs/BombCloud");
		GameAPP.particlePrefab.RegisterPath(3, "particle/prefabs/SunBombCloud");
		GameAPP.particlePrefab.RegisterPath(4, "particle/prefabs/CherrySplat");
		GameAPP.particlePrefab.RegisterPath(5, "particle/prefabs/NutPartical");
		GameAPP.particlePrefab.RegisterPath(6, "particle/prefabs/CherryNutPartical");
		GameAPP.particlePrefab.RegisterPath(7, "particle/prefabs/NutSplat");
		GameAPP.particlePrefab.RegisterPath(8, "particle/prefabs/PotaoParticle");
		GameAPP.particlePrefab.RegisterPath(9, "particle/prefabs/PotatoRise");
		GameAPP.particlePrefab.RegisterPath(10, "particle/prefabs/GreenCherrySplat");
		GameAPP.particlePrefab.RegisterPath(11, "particle/prefabs/RandomCloud");
		GameAPP.particlePrefab.RegisterPath(12, "particle/prefabs/ZombieBlockSplat");
		GameAPP.particlePrefab.RegisterPath(13, "particle/prefabs/PurpleNutDust");
		GameAPP.particlePrefab.RegisterPath(14, "particle/prefabs/BombCloudSmall");
		GameAPP.particlePrefab.RegisterPath(15, "particle/prefabs/PotatoSplat");
		GameAPP.particlePrefab.RegisterPath(16, "particle/prefabs/Health");
		GameAPP.particlePrefab.RegisterPath(17, "particle/prefabs/PuffSplat");
		GameAPP.particlePrefab.RegisterPath(18, "particle/prefabs/IronPeaSplat");
		GameAPP.particlePrefab.RegisterPath(19, "particle/prefabs/Fume");
		GameAPP.particlePrefab.RegisterPath(20, "particle/prefabs/MindControl");
		GameAPP.particlePrefab.RegisterPath(21, "particle/prefabs/FumeColorful");
		GameAPP.particlePrefab.RegisterPath(22, "particle/prefabs/FumeColorful2");
		GameAPP.particlePrefab.RegisterPath(23, "particle/prefabs/Star");
		GameAPP.particlePrefab.RegisterPath(24, "particle/prefabs/SnowPeaSplat");
		GameAPP.particlePrefab.RegisterPath(25, "particle/prefabs/Doom");
		GameAPP.particlePrefab.RegisterPath(26, "particle/prefabs/PuffBlackSplat");
		GameAPP.particlePrefab.RegisterPath(27, "particle/prefabs/DoomSplat");
		GameAPP.particlePrefab.RegisterPath(28, "particle/prefabs/IceDoomSplat");
		GameAPP.particlePrefab.RegisterPath(29, "particle/prefabs/IceDoom");
		GameAPP.particlePrefab.RegisterPath(30, "particle/prefabs/FumeIce");
		GameAPP.particlePrefab.RegisterPath(31, "particle/prefabs/FumeDoom");
		GameAPP.particlePrefab.RegisterPath(32, "particle/prefabs/WaterSplats");
		GameAPP.particlePrefab.RegisterPath(33, "particle/prefabs/Fire");
		GameAPP.particlePrefab.RegisterPath(34, "particle/prefabs/MachineExplode");
		GameAPP.particlePrefab.RegisterPath(35, "particle/prefabs/FireFree");
		GameAPP.particlePrefab.RegisterPath(36, "particle/prefabs/MachineExplodeRed");
		GameAPP.particlePrefab.RegisterPath(37, "particle/prefabs/Gloom");
		GameAPP.particlePrefab.RegisterPath(38, "particle/prefabs/GloomFire");
		GameAPP.particlePrefab.RegisterPath(39, "particle/prefabs/GloomIce");
	}

	private static void RegisterSprite()
	{
		GameAPP.spritePrefab.RegisterPath(0, "zombies/image/reanim/Zombie_outerarm_upper2");
		GameAPP.spritePrefab.RegisterPath(1, "zombies/image/reanim/Zombie_cone2");
		GameAPP.spritePrefab.RegisterPath(2, "zombies/image/reanim/Zombie_cone3");
		GameAPP.spritePrefab.RegisterPath(3, "zombies/image/reanim/Zombie_bucket2");
		GameAPP.spritePrefab.RegisterPath(4, "zombies/image/reanim/Zombie_bucket3");
		GameAPP.spritePrefab.RegisterPath(5, "zombies/paperzombie/paper_bone");
		GameAPP.spritePrefab.RegisterPath(6, "zombies/paperzombie/paper2");
		GameAPP.spritePrefab.RegisterPath(7, "zombies/paperzombie/paper3");
		GameAPP.spritePrefab.RegisterPath(8, "plants/wallnut/crackedA");
		GameAPP.spritePrefab.RegisterPath(9, "plants/wallnut/crackedB");
		GameAPP.spritePrefab.RegisterPath(10, "zombies/plantzombie/paper/CherryPaper1");
		GameAPP.spritePrefab.RegisterPath(11, "zombies/plantzombie/paper/CherryPaper2");
		GameAPP.spritePrefab.RegisterPath(12, "zombies/zombie/Zombie_cone2");
		GameAPP.spritePrefab.RegisterPath(13, "zombies/zombie/Zombie_cone3");
		GameAPP.spritePrefab.RegisterPath(14, "zombies/plantzombie/ironNut2");
		GameAPP.spritePrefab.RegisterPath(15, "zombies/plantzombie/ironNut3");
		GameAPP.spritePrefab.RegisterPath(16, "plants/_mixer/cherrynut/crack1");
		GameAPP.spritePrefab.RegisterPath(17, "plants/_mixer/cherrynut/crack2");
		GameAPP.spritePrefab.RegisterPath(18, "zombies/door/Zombie_screendoor2");
		GameAPP.spritePrefab.RegisterPath(19, "zombies/door/Zombie_screendoor3");
		GameAPP.spritePrefab.RegisterPath(20, "zombies/zombie_football/Zombie_football_helmet2");
		GameAPP.spritePrefab.RegisterPath(21, "zombies/zombie_football/Zombie_football_helmet3");
		GameAPP.spritePrefab.RegisterPath(22, "zombies/zombie_football/tallnutfootballz/tnf2");
		GameAPP.spritePrefab.RegisterPath(23, "zombies/zombie_football/tallnutfootballz/tnf3");
		GameAPP.spritePrefab.RegisterPath(24, "zombies/zombie/Gold2");
		GameAPP.spritePrefab.RegisterPath(25, "zombies/zombie/Gold3");
		GameAPP.spritePrefab.RegisterPath(26, "zombies/zombie_jackson/Zombie_Jackson_outerarm_upper2");
		GameAPP.spritePrefab.RegisterPath(27, "zombies/plantzombie/tallicenutz/TallIceCracked1");
		GameAPP.spritePrefab.RegisterPath(28, "zombies/plantzombie/tallicenutz/TallIceCracked2");
		GameAPP.spritePrefab.RegisterPath(29, "zombies/zombie_driver/Zombie_zamboni_1_damage1");
		GameAPP.spritePrefab.RegisterPath(30, "zombies/zombie_driver/Zombie_zamboni_1_damage2");
		GameAPP.spritePrefab.RegisterPath(31, "zombies/zombie_driver/Zombie_zamboni_2_damage2");
		GameAPP.spritePrefab.RegisterPath(32, "zombies/zombie_driver/Zombie_zamboni_2_damage2");
		GameAPP.spritePrefab.RegisterPath(33, "zombies/zombie_driver/superdriver/body_dmg1");
		GameAPP.spritePrefab.RegisterPath(34, "zombies/zombie_driver/superdriver/lower_dmg1");
		GameAPP.spritePrefab.RegisterPath(35, "zombies/zombie_driver/superdriver/body_dmg2");
		GameAPP.spritePrefab.RegisterPath(36, "zombies/zombie_driver/superdriver/lower_dmg2");
		GameAPP.spritePrefab.RegisterPath(37, "zombies/zombie_driver/superdriver/below_dmg");
		GameAPP.spritePrefab.RegisterPath(38, "zombies/paperzombie/paper_bone1");
		GameAPP.spritePrefab.RegisterPath(39, "bullet/fireironpea");
		GameAPP.spritePrefab.RegisterPath(40, "zombies/intravel/footballdrown/dmg1");
		GameAPP.spritePrefab.RegisterPath(41, "zombies/intravel/footballdrown/dmg2");
		GameAPP.spritePrefab.RegisterPath(42, "zombies/paperzombie/book2");
		GameAPP.spritePrefab.RegisterPath(43, "zombies/paperzombie/book3");
		GameAPP.spritePrefab.RegisterPath(44, "zombies/zombie/DiamondDoll2");
		GameAPP.spritePrefab.RegisterPath(45, "zombies/zombie/DiamondDoll3");
		GameAPP.spritePrefab.RegisterPath(46, "zombies/zombie/GoldDoll2");
		GameAPP.spritePrefab.RegisterPath(47, "zombies/zombie/GoldDoll3");
		GameAPP.spritePrefab.RegisterPath(48, "zombies/zombie/SilverDoll2");
		GameAPP.spritePrefab.RegisterPath(49, "zombies/zombie/SilverDoll3");
		GameAPP.spritePrefab.RegisterPath(50, "bullet/colorfulpuffs/ColorfulPuff1");
		GameAPP.spritePrefab.RegisterPath(51, "bullet/colorfulpuffs/ColorfulPuff2");
		GameAPP.spritePrefab.RegisterPath(52, "bullet/colorfulpuffs/ColorfulPuff3");
		GameAPP.spritePrefab.RegisterPath(53, "bullet/colorfulpuffs/ColorfulPuff4");
		GameAPP.spritePrefab.RegisterPath(54, "bullet/colorfulpuffs/ColorfulPuff5");
		GameAPP.spritePrefab.RegisterPath(55, "bullet/colorfulpuffs/ColorfulPuff6");
		GameAPP.spritePrefab.RegisterPath(56, "bullet/colorfulpuffs/ColorfulPuff7");
	}

	private static void RegisterCoin()
	{
		GameAPP.coinPrefab.RegisterPath((int)ItemType.NormalSun, "items/sun/Sun");
		GameAPP.coinPrefab.RegisterPath((int)ItemType.BigSun, "items/sun/BigSun");
		GameAPP.coinPrefab.RegisterPath((int)ItemType.SmallSun, "items/sun/SmallSun");
		GameAPP.coinPrefab.RegisterPath((int)ItemType.BlueSun, "items/sun/BlueSun");
		GameAPP.coinPrefab.RegisterPath((int)ItemType.SmallBlueSun, "items/sun/SmallBlueSun");
	}

	private static void RegisterMusic()
	{
		GameAPP.musicPrefab.RegisterPath(0, "music/MainMenu");
		GameAPP.musicPrefab.RegisterPath(1, "music/SelectCard");
		GameAPP.musicPrefab.RegisterPath(2, "music/Day");
		GameAPP.musicPrefab.RegisterPath(3, "music/Day1");
		GameAPP.musicPrefab.RegisterPath(4, "music/Night");
		GameAPP.musicPrefab.RegisterPath(5, "music/Night1");
		GameAPP.musicPrefab.RegisterPath(6, "music/Pool");
		GameAPP.musicPrefab.RegisterPath(7, "music/Pool1");
		GameAPP.musicPrefab.RegisterPath(12, "music/loon");
		GameAPP.musicPrefab.RegisterPath(13, "music/battle");
		GameAPP.musicPrefab.RegisterPath(15, "music/IZE");
	}

	internal static bool EvictModeAssets()
	{
		// Visit every map even when an earlier map released assets.
		return GameAPP.audioPrefab.EvictModeAssets()
			| GameAPP.plantPrefab.EvictModeAssets()
			| GameAPP.prePlantPrefab.EvictModeAssets()
			| GameAPP.zombiePrefab.EvictModeAssets()
			| GameAPP.preZombiePrefab.EvictModeAssets()
			| GameAPP.bulletPrefab.EvictModeAssets()
			| GameAPP.particlePrefab.EvictModeAssets()
			| GameAPP.coinPrefab.EvictModeAssets()
			| GameAPP.gridItemPrefab.EvictModeAssets()
			| GameAPP.spritePrefab.EvictModeAssets()
			| GameAPP.musicPrefab.EvictModeAssets()
			| Port41M10Resources.Evict();
	}
}
