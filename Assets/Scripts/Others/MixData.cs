using System;
using System.Collections.Generic;
using UnityEngine;

public partial class MixData
{
	public enum PlantType
	{
		Peashooter = 0,
		SunFlower = 1,
		CherryBomb = 2,
		WallNut = 3,
		PotatoMine = 4,
		Chomper = 5,
		SmallPuff = 6,
		FumeShroom = 7,
		HypnoShroom = 8,
		ScaredyShroom = 9,
		IceShroom = 10,
		DoomShroom = 11,
		LilyPad = 12,
		Squash = 13,
		ThreePeater = 14,
		Tanglekelp = 15,
		Jalapeno = 16,
		Caltrop = 17,
		TorchWood = 18,
		BigSunNut = 251,
		CattailGirl = 252,
		Wheat = 253,
		EndoFlame = 254,
		BigWallNut = 255,
		Present = 256,
		HyponoEmperor = 900,
		JalaSquashTorch = 902,
		SuperCherryChomper = 903,
		FinalFume = 904,
		SuperSunNut = 905,
		ObsidianSpike = 906,
		PeaSunFlower = 1000,
		Cherryshooter = 1001,
		SunBomb = 1002,
		CherryNut = 1003,
		PeaNut = 1004,
		SuperCherryShooter = 1005,
		SunNut = 1006,
		PeaMine = 1007,
		DoubleCherry = 1008,
		SunMine = 1009,
		PotatoNut = 1010,
		PeaChomper = 1011,
		NutChomper = 1012,
		SuperChomper = 1013,
		SunChomper = 1014,
		PotatoChomper = 1015,
		CherryChomper = 1016,
		CherryGatling = 1017,
		PeaSmallPuff = 1018,
		DoublePuff = 1019,
		IronPea = 1020,
		PuffNut = 1021,
		HypnoPuff = 1022,
		HypnoFume = 1023,
		ScaredyHypno = 1024,
		ScaredFume = 1025,
		SuperHypno = 1026,
		TallNut = 1027,
		TallNutFootball = 1028,
		IronNut = 1029,
		DoubleShooer = 1030,
		SunShroom = 1031,
		GatlingPea = 1032,
		TwinFlower = 1033,
		SnowPeaShooter = 1034,
		IcePuff = 1035,
		SmallIceShroom = 1036,
		IceFumeShroom = 1037,
		IceScaredyShroom = 1038,
		TallIceNut = 1039,
		IceDoom = 1040,
		IceHypno = 1041,
		ScaredyDoom = 1042,
		DoomFume = 1043,
		PuffDoom = 1044,
		HypnoDoom = 1045,
		IceDoomFume = 1046,
		ThreeSquash = 1047,
		EliteTorchWood = 1048,
		Jalakelp = 1049,
		Squashkelp = 1050,
		Threekelp = 1051,
		SuperTorch = 1052,
		JalaTorch = 1053,
		JalaSquash = 1054,
		ThreeTorch = 1055,
		KelpTorch = 1056,
		FireSquash = 1057,
		DarkThreePeater = 1058,
		SquashTorch = 1059,
		SpikeRock = 1060,
		FireSpike = 1061,
		JalaSpike = 1062,
		SquashSpike = 1063,
		ThreeSpike = 1064,
		GatlingPuff = 1065,
		SuperKelp = 1066,
		CattailPlant = 1067,
		IceCattail = 1068,
		FireCattail = 1069,
		GloomShroom = 1070,
		FireGloom = 1071,
		IceGloom = 1072,
		TallFireNut = 1073,
		IceSpikeRock = 1074,
		FireSpikeRock = 1075,
		Nothing = -1,
		SeaShroom = 19,
		Plantern = 20,
		Cactus = 21,
		Blover = 22,
		StarFruit = 23,
		Pumpkin = 24,
		Magnetshroom = 25,
		Cabbagepult = 26,
		Pot = 27,
		Cornpult = 28,
		Garlic = 29,
		Umbrellaleaf = 30,
		Marigold = 31,
		Melonpult = 32,
		Shulkflower = 33,
		ElectricOnion = 34,
		PineFurnace = 35,
		SpruceShooter = 36,
		IceLotus = 37,
		WaterAloes = 38,
		Bamboo = 39,
		Thorns = 40,
		TumbleSnow = 41,
		Swordshroom = 42,
		Shieldshroom = 43,
		Lichen = 44,
		Paintingflower = 210,
		CoffeeBean = 211,
		JackboxPlant = 212,
		PickaxePlant = 213,
		PortalPlant = 214,
		MachineShardPlant = 215,
		SuperMachineShardPlant = 216,
		HolographicPlant = 217,
		Pudding = 218,
		VectorPlant = 219,
		GoldScaryPot = 220,
		MixAnim = 221,
		Firecracker = 222,
		Apple = 223,
		BucketPlant = 224,
		HelmetPlant = 225,
		XXSPot = 226,
		DiamondImitater = 227,
		ZombieEndoFlame = 228,
		LuckyBlover = 229,
		FireSunshroom_a = 230,
		FireSunshroom_b = 231,
		FireSunshroom_c = 232,
		SnowPresent = 233,
		DiamondPotatoNut = 234,
		PassionFruit = 235,
		FrozenPear = 236,
		IcePeach = 237,
		Chrysantheautumn = 238,
		Gravebuster = 239,
		ObsidianWheat = 240,
		IceBean = 241,
		EndoFlameGirl = 242,
		Hamburger = 243,
		MixBomb = 244,
		Imitater = 245,
		MagnetBox = 246,
		MagnetInterface = 247,
		Squalour = 248,
		SwordStar = 249,
		PresentZombie = 250,
		Pit = 257,
		Refrash = 258,
		Extract_single = 259,
		Extract_ten = 260,
		Synergy_蘑菇岛 = 261,
		Synergy_后院守卫 = 262,
		Synergy_寰宇 = 263,
		Synergy_爆破王 = 264,
		Synergy_磁力科技 = 265,
		Synergy_持续伤害 = 266,
		Synergy_召唤师 = 267,
		Synergy_魅惑僵尸 = 268,
		Synergy_阳光反应器 = 269,
		Synergy_锤子 = 270,
		Synergy_迷你领袖 = 271,
		Synergy_月光反应器 = 272,
		Synergy_业火 = 273,
		Synergy_机械飞船 = 274,
		Synergy_天罚 = 275,
		AbyssSwordStar = 300,
		UltimateMinigun = 301,
		UltimateRedLunar = 302,
		ImitateWheat = 303,
		SolarSunflower = 304,
		UltimateHypnoDoom = 305,
		UltimatePoisonFume = 306,
		AcientSunNut = 307,
		BedRockTallNut = 308,
		UltimateSniperGatling = 309,
		UltimateMachineNut = 310,
		UltimateHolyStar = 311,
		UltimateJalaGatling = 312,
		BlackHoleTorch = 313,
		FearlessCattail = 314,
		Tower_peasunflower = 350,
		Tower_BigSunShroom = 351,
		Tower_cherryShooter = 352,
		Tower_starNut = 353,
		Tower_sunmine = 354,
		Tower_iceGloom = 355,
		Tower_cherryChomper = 356,
		Tower_electricOnion = 357,
		Tower_peaPuff = 358,
		Tower_sunShroom = 359,
		Tower_doomFume = 360,
		Tower_gravebuster = 361,
		Tower_scaredyfume = 362,
		Tower_iceblover = 363,
		Tower_doomStar = 364,
		Tower_waterCan = 365,
		Tower_lilyPad = 366,
		Tower_squashNut = 367,
		Tower_threeMine = 368,
		HypnoEmperor = 900,
		UltimateGatling = 901,
		UltimateTorch = 902,
		UltimateChomper = 903,
		UltimateFume = 904,
		DoomGatling = 907,
		SnowGatlingPuff = 908,
		UltimateStar = 909,
		UltimateGloom = 910,
		UltimatePumpkin = 911,
		UltimateFly = 912,
		UltimateTallNut = 913,
		UltimateMelon = 914,
		UltimateCannon = 915,
		EmeraldUmbrella = 916,
		HypnoQueen = 917,
		AshThreePeater = 918,
		SuperThreePeater = 919,
		UltimateBlover = 920,
		GarlicUltimateChomper = 921,
		CherryUltimatePumpkin = 922,
		RedEmeraldUmbrella = 923,
		UltimateHypno = 924,
		UltimatePotatoNut = 925,
		CattailLour = 926,
		UltimateBigGatling = 927,
		SuperHypnoDoom = 928,
		SunGatlingPuff = 929,
		GatlingDoomScaredy = 930,
		ObsidianWallNut = 931,
		GoldThreeTorch = 932,
		UltimateCactus = 933,
		UltimateCabbage = 934,
		IFVPumpkin = 935,
		SolarPot = 936,
		LaserUmbrella = 937,
		GoldHypnoDoom = 938,
		UltimateGatlingBlover = 939,
		UltimateSpring = 940,
		UltimateKelp = 941,
		IFVIronPuff = 942,
		UltimateCorn = 943,
		UltimateMagnet = 944,
		UltimatePortalNut = 945,
		UltimateBigSniper = 946,
		UltimateSpruce = 947,
		UltimateStarTorch = 948,
		UltimatePlantern = 949,
		SolarLily = 950,
		UltimateBigChomper = 951,
		UltimateMelonPuff = 952,
		UltimateExplodeCannon = 953,
		UltimateSunflower = 954,
		UltimateLunarCabbage = 955,
		DeathChomper = 956,
		UltimateWinterMelon = 957,
		UltimateCattail = 958,
		NuclearDoomCherry = 959,
		UltimateSeaShroom = 960,
		IFVBlover = 961,
		FlyingThreePeater = 962,
		UltimateSunNut = 963,
		UltimateMelonCannon = 964,
		NuclearSquash = 965,
		UltimateCabbageCannon = 966,
		UltimateHypnoPumpkin = 967,
		SuperJalaNut = 968,
		UltimateJalaNut = 969,
		SuperCaltrop = 970,
		UltimateDoomGatling = 971,
		UltimateDoomScaredy = 972,
		PinkOnion = 973,
		UltimateSunMagnet = 974,
		IceLaserUmbrella = 975,
		IFVStar = 976,
		UltimateJalapeno = 977,
		SuperCaltropPot = 978,
		BambooDragon = 979,
		UltimateBamboo = 980,
		UltimateIceDoom = 981,
		GoldThreePlantern = 982,
		DeathMine = 983,
		UltimateLanternSplit = 984,
		UltimateHelmetGatling = 985,
		UltimatePortalSniper = 986,
		UltimateSnowGatlingPuff = 987,
		UltimateSunGatlingPuff = 988,
		UltimateGarlicSplit = 989,
		UltimateJalaPuff = 990,
		UltimateCornFume = 991,
		UltimateIceShroom = 992,
		HypnoCattailGirl = 993,
		HypnoCattailGirl_land = 994,
		UltimateIceShroom2 = 995,
		UltimateFireSeaShroom = 996,
		UltimateHugeNut = 997,
		SuperHurricaneBlover = 998,
		SuperThreePeater_sp = 999,
		PeaPuff = 1018,
		DoubleShooter = 1030,
		SuperFume = 1046,
		CaltropNut = 1048,
		TorchSpike = 1061,
		JalaCaltrop = 1062,
		SeaCactus = 1076,
		SeaSunShroom = 1077,
		SeaLantern = 1078,
		LanternCactus = 1079,
		LanternBlover = 1080,
		LanternStar = 1081,
		CactusBlover = 1082,
		SeaStarfruit = 1083,
		StarBlover = 1084,
		CacstusStar = 1085,
		SeaBlover = 1086,
		LanternPumpkin = 1087,
		CactusPumpkin = 1088,
		StarPumpkin = 1089,
		SplitPea = 1090,
		BlowerPumpkin = 1091,
		MagnetPumpkin = 1092,
		MagnetStar = 1093,
		JackboxStar = 1094,
		PickaxeStar = 1095,
		IronStar = 1096,
		IronPumpkin = 1097,
		JackboxPumpkin = 1098,
		PickaxePumpkin = 1099,
		LanternMagnet = 1100,
		SeaMagnet = 1101,
		MagnetBlover = 1102,
		MagnetCactus = 1103,
		SuperStar = 1104,
		DoubleSnow = 1105,
		SnowGatling = 1106,
		SnowSplit = 1107,
		CherrySplit = 1108,
		SniperPea = 1109,
		SuperPumpkin = 1110,
		SunCabbage = 1111,
		CabbagePot = 1112,
		CornCabbage = 1113,
		CornPot = 1114,
		CornUmbrella = 1115,
		WinterMelon = 1116,
		GarlicCorn = 1117,
		GarlicCabbage = 1118,
		GarlicMelon = 1119,
		CobCannon = 1120,
		CornMelon = 1121,
		FireCannon = 1122,
		IceCannon = 1123,
		CabbageMelon = 1124,
		MelonPot = 1125,
		SuperMelon = 1126,
		GarlicUmbrella = 1127,
		CabbageUmbrella = 1128,
		MachineNut = 1129,
		GarlicPot = 1130,
		MelonUmbrella = 1131,
		MelonCannon = 1132,
		UmbrellaPot = 1133,
		SilverCabbage = 1134,
		GoldCabbage = 1135,
		SilverPot = 1136,
		GoldPot = 1137,
		SilverCorn = 1138,
		GoldCorn = 1139,
		TwinMarigold = 1140,
		SilverMelon = 1141,
		GoldMelon = 1142,
		SilverUmbrella = 1143,
		GoldUmbrella = 1144,
		SilverGarlic = 1145,
		GoldGarlic = 1146,
		HypnoNut = 1147,
		SuperUmbrella = 1148,
		FireMelon = 1149,
		GoldMagnet = 1150,
		SuperMachineNut = 1151,
		IronPuff = 1152,
		SplitPuff = 1153,
		SunMagnet = 1154,
		FireCaltrop = 1155,
		Firekelp = 1156,
		HypnoMagnet = 1157,
		MagnetFume = 1158,
		IronFume = 1159,
		HelmetFume = 1160,
		BigGatling = 1161,
		CherryMine = 1162,
		JalaMine = 1163,
		CherryPumpkin = 1164,
		SuperSnowGatling = 1165,
		CherryMagnet = 1166,
		FireSniper = 1167,
		SuperGatling = 1168,
		BigPumpkin = 1169,
		PotatoPuff = 1170,
		ScaredyPotato = 1171,
		GarlicFume = 1172,
		ObsidianJalapeno = 1173,
		BigChomper = 1174,
		BigSeaShroom = 1175,
		HypnoBlover = 1176,
		Twinshulk = 1177,
		CherryTorch = 1178,
		CherryJalapeno = 1179,
		IceCaltrop = 1180,
		GarlicBlover = 1181,
		IceTorch = 1182,
		StarPuff = 1183,
		SunPot = 1184,
		LanternUmbrella = 1185,
		CactusUmbrella = 1186,
		SilverSunflower = 1187,
		GoldSunflower = 1188,
		IceNut = 1189,
		PotatoPumpkin = 1190,
		DoomCactus = 1191,
		DoomChomper = 1192,
		FireFume = 1193,
		DoomPeashooter = 1194,
		LanternPot = 1195,
		MelonFume = 1196,
		StarTorch = 1197,
		JalaStar = 1198,
		DoomTorch = 1199,
		ScaredyPumpkin = 1200,
		ScaredyStar = 1201,
		SquashPumpkin = 1202,
		CornPuff = 1203,
		BloverUmbrella = 1204,
		HypnoPumpkin = 1205,
		NutUmbrella = 1206,
		CherryUmbrella = 1207,
		PortalPea = 1208,
		MagnetCorn = 1209,
		PortalCorn = 1210,
		IronCorn = 1211,
		IceCherry = 1212,
		MagnetDoom = 1213,
		PortalDoom = 1214,
		PortalNut = 1215,
		PeaBlover = 1216,
		SpruceShulk = 1217,
		WaterShulk = 1218,
		WaterSpruce = 1219,
		SuperSpruce = 1220,
		LotusSpruce = 1221,
		ShulkLotus = 1222,
		SpruceFurnace = 1223,
		ShulkFurnace = 1224,
		IceFurnace = 1225,
		WaterFurnace = 1226,
		LotusAloes = 1227,
		IceSquash = 1228,
		HypnoSquash = 1229,
		HypnoGarlic = 1230,
		HypnoMine = 1231,
		KelpMine_land = 1232,
		KelpMine_water = 1233,
		SuperFurnace = 1234,
		FireNut = 1235,
		DoomNut = 1236,
		CaltropKelp_water = 1237,
		CaltropKelp_land = 1238,
		BucketDoom = 1239,
		ThreeMine = 1240,
		LanternChomper = 1241,
		JackboxDoom = 1242,
		CherryPot = 1243,
		CherryBlover = 1244,
		BigSunShroom = 1245,
		ScaredSun = 1246,
		SpruceBallista = 1247,
		DoomSunflower = 1248,
		DoomSeed = 1249,
		SquashNut = 1250,
		SilverDoom = 1251,
		GoldDoom = 1252,
		IronSquash = 1253,
		WaterBallista = 1254,
		NutBlover = 1255,
		CactusNut = 1256,
		StarNut = 1257,
		LotusBamboo = 1258,
		WaterBamboo = 1259,
		BambooSpruce = 1260,
		MelonNut = 1261,
		CabbageNut = 1262,
		CornNut = 1263,
		ShulkBamboo = 1264,
		BambooFurnace = 1265,
		HugeWallNut = 1266,
		HypnoPeashooter = 1267,
		HypnoRepeater = 1268,
		HypnoSplit = 1269,
		HypnoGatling = 1270,
		SuperThreeGatling = 1271,
		DoomSniper = 1272,
		ScaredyBlover = 1273,
		CherryScaredy = 1274,
		DoomBlover = 1275,
		IceBlover = 1276,
		DoomStar = 1277,
		GarlicNut = 1278,
		MagnetNut = 1279,
		MelonPuff = 1280,
		CabbagePuff = 1281,
		NutTorch = 1282,
		TorchFireNut = 1283,
		SilverNut = 1284,
		GoldNut = 1285,
		HypnoMelon = 1286,
		IcePot = 1287,
		TorchPumpkin = 1288,
		TorchFirePumpkin = 1289,
		SniperPuff = 1290,
		SeaFume = 1291,
		SuperHypnoGatling = 1292,
		SeaNut = 1293,
		SeaScaredyshroom = 1294,
		ThreeNut = 1295,
		TreasureMine = 1296,
		IceSeashroom = 1297,
		PeaFume = 1298,
		NutPumpkin = 1299,
		BigGloom = 1300,
		SmallUmbrella = 1301,
		PuffSeaShroom = 1302,
		DoomSeaShroom = 1303,
		TorchSunflower = 1304,
		SeaHypno = 1305,
		HelmetGatling = 1306,
		SunStar = 1307,
		SunJalapeno = 1308,
		LanternNut = 1309,
		ScaredyNut = 1310,
		NutPot = 1311,
		NutFume = 1312,
		KelpNut = 1313,
		MagnetMelon = 1314,
		IronMelon = 1315,
		PortalMelon = 1316,
		DoomJalapeno = 1317,
		PeaPumpkin = 1318,
		JalaPeashooter = 1319,
		JalaDoubleshooter = 1320,
		JalaSplit = 1321,
		JalaGatling = 1322,
		GarlicPumpkin = 1323,
		SunPumpkin = 1324,
		SunIceShroom = 1325,
		SunHypno = 1326,
		ChomperPumpkin = 1327,
		GarlicThreePeater = 1328,
		GarlicSniper = 1329,
		CherryThreePeater = 1330,
		SuperCherryGatling = 1331,
		DoomCherry = 1332,
		CherryHypno = 1333,
		SeaPumpkin = 1334,
		HypnoChomper = 1335,
		HypnoJalapeno = 1336,
		CornCaltrop = 1337,
		IcePlantern = 1338,
		SeaMine_land = 1339,
		SeaMine_water = 1340,
		DoomPlantern = 1341,
		CabbageCannon = 1342,
		SquashMelon = 1343,
		CherrySquash = 1344,
		DoomSquash = 1345,
		CornFume = 1346,
		AllPeater = 1347,
		SunBlover = 1348,
		PuffPumpkin = 1349,
		FumePumpkin = 1350,
		SunSquash = 1351,
		MelonPumpkin = 1352,
		PotatoSquashBody = 1353,
		PotatoSquash = 1354,
		DoomGarlic = 1355,
		StarFume = 1356,
		ScaredyPot = 1357,
		LanternFume = 1358,
		CabbageBlover = 1359,
		CornBlover = 1360,
		MelonBlover = 1361,
		PotatoFume = 1362,
		SquashCorn = 1363,
		PotatoDoom = 1364,
		StarHypno = 1365,
		PeaSquash = 1366,
		SilverIceShroom = 1367,
		GoldIceShroom = 1368,
		CabbageFume = 1369,
		PuffSquash = 1370,
		DoomPumpkin = 1371,
		CaltropPot = 1372,
		LanternPea = 1373,
		SquashBlover = 1374,
		IceCabbage = 1375,
		IceCorn = 1376,
		KelpPuff = 1377,
		CabbageSquash = 1378,
		ThreePlantern = 1379,
		HypnoPot = 1380,
		LanternRepeater = 1381,
		LanternSplit = 1382,
		LanternGatling = 1383,
		PuffJalapeno = 1384,
		GarlicPea = 1385,
		GarlicRepeater = 1386,
		GarlicSplit = 1387,
		GarlicGatling = 1388,
		TorchFume = 1389,
		ChomperSquash = 1390,
		GarlicTorch = 1391,
		SeaSquash = 1392,
		CactusFume = 1393,
		HypnoTorch = 1394,
		KelpFume = 1395,
		SpreadFume = 1396,
		SpreadScaredyShroom = 1397,
		FireCabbage = 1398,
		DoomCabbage = 1399,
		JalaCorn = 1400,
		IceMine = 1401,
		ThornsBamboo = 1402,
		ThornsLotus = 1403,
		PeaPot = 1404,
		SniperPot = 1405,
		ThornsSpruce = 1406,
		SuperGatlingPumpkin = 1407,
		DoomMelon = 1408,
		ThronsAloes = 1409,
		Pumpiner = 1410,
		DoomCorn = 1411,
		StarPea = 1412,
		JalaPumpkin = 1413,
		DoomKelp = 1414,
		CactusCaltrop = 1415,
		ThornsShulk = 1416,
		CabbageCaltrop = 1417,
		MelonCaltrop = 1418,
		SunCaltrop = 1419,
		HurricaneBlover = 1420,
		TorchMine = 1421,
		FireMine = 1422,
		SuperNutShooter = 1423,
		SniperChomper = 1424,
		PeaScaredy = 1425,
		BloverMine = 1426,
		IceCactus = 1427,
		CherryFume = 1428,
		StarSniper = 1429,
		TorchSeaShroom = 1430,
		FireSeaShroom = 1431,
		SuperGatlingPeaMine = 1432,
		ThreeMelon = 1433,
		ThreeCorn = 1434,
		ThreePumpkin = 1435,
		IcePumpkin = 1436,
		BloverPot = 1437,
		CaltropFume = 1438,
		ThreeCabbage = 1439,
		DoomThreePeater = 1440,
		StarSquash = 1441,
		ThreePot = 1442,
		MagicSnowPea = 1443,
		EnderPumpkin = 1444,
		SuperGatlingFume = 1445,
		CoinShroom = 1446,
		BigCoinShroom = 1447,
		SniperScaredy = 1448,
		SilverHypnoShroom = 1449,
		GoldHypnoShroom = 1450,
		CherryPuff = 1451,
		ChomperScaredy = 1452,
		UmbrellaFume = 1453,
		DoomPot = 1454,
		DoomUmbrella = 1455,
		SeaChomper = 1456,
		IceStar = 1457,
		FumeChomper = 1458,
		PuffChomper = 1459,
		SeaPot = 1460,
		GarlicStar = 1461,
		IceChomper = 1462,
		CactusSquash = 1463,
		CaltropPumpkin = 1464,
		TumbleSword = 1465,
		TumbleShield = 1466,
		SwordShieldshroom = 1467,
		TumbleWater = 1468,
		WaterSwordshroom = 1469,
		WaterShieldshroom = 1470,
		SuperGatlingBlover = 1471,
		ThreeFume = 1472,
		SniperLily = 1473,
		JalaPot = 1474,
		TumbleLichen = 1475,
		SwordLichen = 1476,
		ShieldLichen = 1477,
		SniperCattail = 1478,
		WaterLichen = 1479,
		ThornsFurnace = 1480,
		TumbleFurnace = 1481,
		SwordFurnace = 1482,
		ShieldFurnace = 1483,
		SuperGatlingGloom = 1484,
		IceThreePeater = 1485,
		ChomperBlover = 1486,
		BigSpikeRock = 1487,
		CactusPuff = 1488,
		MagnetCabbage = 1489,
		IronCabbage = 1490,
		PortalCabbage = 1491,
		FloatingFumeShroom = 1492,
		FumePot = 1493,
		MagnetSquash = 1494,
		UmbrellaSquash = 1495,
		PeaMelon = 1496,
		ThreeScaredy = 1497,
		FumeSquash = 1498,
		PeaCabbage = 1499,
		MelonScaredy = 1500,
		GarlicSquash = 1501,
		SilverSquash = 1502,
		GoldSquash = 1503,
		HypnoCaltrop = 1504,
		SquashPot = 1505,
		DoomCaltrop = 1506,
		CaltropUmbrella = 1507,
		SilverCaltrop = 1508,
		GoldCaltrop = 1509,
		SunThreePeater = 1510,
		ThreeMagnetshroom = 1511,
		ThreePuff = 1512,
		SilverThreePeater = 1513,
		GoldThreePeater = 1514,
		ThreeHypnoShroom = 1515,
		StarThreePeater = 1516,
		AirThreePeater = 1517,
		ThreeChomper = 1518,
		ThreeSeaShroom = 1519,
		LanternSquash = 1520,
		Ulti_cherryGatling = 3000,
		Curse_Peashooter = 3500,
		Curse_Sunflower = 3501,
		Curse_Pumpkin = 3502,
		Legion = 4000,
		SnowBird = 4001,
		FlyingThreePeater_sp = 5000,
		MagicSnowPea2 = 5001,
		EndPumpiner = 5002,
		UltimatePresentKelp = 5003,
		UltimateFurnace = 5004,
		DragonPot = 5005,
		SuperHypnoDoom_sp = 5006,
		GoldHypnoDoom_sp = 5007,
		MagnetSquashNut = 5008,
		BigDoomNut = 5009,
		LongDoomCaltrop = 5010,
	}

	public static readonly MixMatrixAdapter data = new MixMatrixAdapter();
	private static readonly Dictionary<(int, int), int> randomRecipes = new Dictionary<(int, int), int>();
	private static readonly System.Random randomRecipePicker = new System.Random();
	private static Port41Manifest version42Manifest;

	public static Dictionary<PlantType, List<PlantType>> BaseOfUltimatePlants { get; private set; }


	public sealed partial class MixMatrixAdapter
	{
		private readonly Dictionary<(int, int), int> recipes = new Dictionary<(int, int), int>();
		private readonly Dictionary<PlantType, (PlantType left, PlantType right)> firstParents =
			new Dictionary<PlantType, (PlantType left, PlantType right)>();

		public int this[int a, int b]
		{
			get => recipes.TryGetValue((a, b), out int result) ? result : 0;
			set
			{
				if (a < 0 || b < 0)
				{
					return;
				}

				// Zero is the value the old matrix returned for an empty recipe.
				if (value == 0)
				{
					recipes.Remove((a, b));
					return;
				}

				recipes[(a, b)] = value;
				var result = (PlantType)value;
				if (!firstParents.ContainsKey(result))
					firstParents.Add(result, ((PlantType)a, (PlantType)b));
			}
		}

		internal bool TryGetResult(int first, int second, out int result)
		{
			return recipes.TryGetValue((first, second), out result);
		}

		internal bool TryGetFirstParents(PlantType type, out (PlantType left, PlantType right) parents)
		{
			// PC registers these pairs first for de-fusion. Other recipes can still produce the same plant.
			(PlantType left, PlantType right) canonical = type switch
			{
				PlantType.DoubleCherry => (PlantType.Peashooter, PlantType.Cherryshooter),
				PlantType.CherryGatling => (PlantType.Peashooter, PlantType.CherrySplit),
				PlantType.GatlingPea => (PlantType.Peashooter, PlantType.SplitPea),
				PlantType.FireGloom => (PlantType.FireFume, PlantType.GloomShroom),
				PlantType.IceGloom => (PlantType.IceFumeShroom, PlantType.GloomShroom),
				_ => (PlantType.Nothing, PlantType.Nothing),
			};
			if (canonical.left != PlantType.Nothing && this[(int)canonical.left, (int)canonical.right] == (int)type)
			{
				parents = canonical;
				return true;
			}
			return firstParents.TryGetValue(type, out parents);
		}

		internal bool TryGetParents(int resultPlant, out int a, out int b)
		{
			a = 0;
			b = 0;
			bool found = false;
			foreach (var recipe in recipes)
			{
				if (recipe.Value != resultPlant)
				{
					continue;
				}

				(int first, int second) = recipe.Key;
				// Choose the first pair in row-major order when several pairs fuse to the same plant.
				if (!found || first < a || (first == a && second < b))
				{
					a = first;
					b = second;
					found = true;
				}
			}

			return found;
		}
	}

	public static bool TryGetMix(int first, int second, out int result, bool order = true)
	{
		if (data.TryGetResult(first, second, out result) || (!order && data.TryGetResult(second, first, out result)))
			return true;
		result = (int)PlantType.Nothing;
		return false;
	}

	public static bool TryGetRandomMix(int first, int second, out int result)
	{
		if (randomRecipes.TryGetValue((first, second), out result) || randomRecipes.TryGetValue((second, first), out result))
			return true;
		result = (int)PlantType.Nothing;
		return false;
	}

	public static void UpdateRandomMix()
	{
		var candidates = GameAPP.plantPrefab.GetRegisteredIds();
		candidates.RemoveAll(id => TypeMgr.IsWaterPlant(id) || TypeMgr.IsLily(id)
			|| CreatePlant.ExtraWaterPlantIds.Contains(id));
		randomRecipes.Clear();
		if (candidates.Count == 0)
			return;

		foreach (var recipe in data.AllRecipes())
			randomRecipes[recipe.Key] = candidates[randomRecipePicker.Next(candidates.Count)];
	}

	public static bool TryGetMix(PlantType first, PlantType second, out PlantType result, bool order = true)
	{
		bool found = TryGetMix((int)first, (int)second, out int type, order);
		result = (PlantType)type;
		return found;
	}

	public static bool TryGetDisMix(PlantType plantType, out (PlantType left, PlantType right) parents)
	{
		parents = default;
		if (Lawnf.IsBasicPlant(plantType)) return false;
		return data.TryGetFirstParents(plantType, out parents);
	}

	internal static void ApplyVersion42Recipes()
	{
		if (version42Manifest == null)
		{
			var asset = Resources.Load<TextAsset>("Port41Data/port41_v42_manifest");
			if (asset != null) version42Manifest = JsonUtility.FromJson<Port41Manifest>(asset.text);
		}
		if (version42Manifest == null) return;

		foreach (var recipe in version42Manifest.recipes)
		{
			data[recipe.left, recipe.right] = recipe.result;
			if (!recipe.ordered) data[recipe.right, recipe.left] = recipe.result;
		}

		foreach (var recipe in Bucket.Recipes)
		{
			if (Bucket.TryGetStoredPlant(recipe.Key.bucket, out var card)
				&& !data.TryGetResult(recipe.Key.plant, (int)card, out _))
				data[recipe.Key.plant, (int)card] = recipe.Value;
		}

		HandleSubUlti();
	}

	private static void HandleSubUlti()
	{
		BaseOfUltimatePlants = CreateUltimateBases();
		foreach (var entry in TravelDictionary.PlantInfo)
		{
			var upgrade = entry.Value.Item1;
			if (!upgrade.HasValue || !BaseOfUltimatePlants.TryGetValue(entry.Key, out var source)) continue;
			var ingredients = new List<PlantType>(source);
			BaseOfUltimatePlants[upgrade.Value] = ingredients;
			if (!TryGetDisMix(upgrade.Value, out var parents)) continue;
			if (parents.left == entry.Key) ingredients.Add(parents.right);
			else if (parents.right == entry.Key) ingredients.Add(parents.left);
		}

		AddUltimateIngredient(976, 23);
		AddUltimateIngredient(969, 16);
		AddUltimateIngredient(901, 2);
		AddUltimateIngredient(939, 2);
		AddUltimateIngredient(940, 224);
		AddUltimateIngredient(988, 1);
		AddUltimateIngredient(988, 6);
		AddUltimateIngredient(987, 6);
		AddUltimateIngredient(916, 30);
		AddUltimateIngredient(923, 30);
	}

	private static void AddUltimateIngredient(int ultimate, int ingredient)
	{
		if (BaseOfUltimatePlants.TryGetValue((PlantType)ultimate, out var ingredients))
			ingredients.Add((PlantType)ingredient);
	}

	private static Dictionary<PlantType, List<PlantType>> CreateUltimateBases() => new Dictionary<PlantType, List<PlantType>>
	{
		[PlantType.HypnoEmperor] = new List<PlantType> { PlantType.HypnoShroom, PlantType.HypnoShroom },
		[PlantType.DoomGatling] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.DoomShroom },
		[PlantType.SuperSunNut] = new List<PlantType> { PlantType.WallNut, PlantType.SunFlower, PlantType.WallNut },
		[PlantType.ObsidianSpike] = new List<PlantType> { PlantType.IceShroom, PlantType.Jalapeno, PlantType.SpikeRock, PlantType.SpikeRock },
		[PlantType.SuperThreePeater] = new List<PlantType> { PlantType.ThreePeater, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.Jalapeno },
		[PlantType.SnowGatlingPuff] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.IceShroom, PlantType.SmallPuff },
		[PlantType.SolarPot] = new List<PlantType> { PlantType.SunFlower, PlantType.Marigold, PlantType.Pot },
		[PlantType.EmeraldUmbrella] = new List<PlantType> { PlantType.Umbrellaleaf, PlantType.Marigold, PlantType.Garlic, PlantType.Cabbagepult },
		[PlantType.CattailLour] = new List<PlantType> { PlantType.CattailPlant, PlantType.Squalour },
		[PlantType.SuperHypnoDoom] = new List<PlantType> { PlantType.HypnoShroom, PlantType.DoomShroom, PlantType.DoomShroom },
		[PlantType.GoldThreeTorch] = new List<PlantType> { PlantType.ThreePeater, PlantType.TorchWood, PlantType.Marigold, PlantType.Magnetshroom },
		[PlantType.LaserUmbrella] = new List<PlantType> { PlantType.Cactus, PlantType.Umbrellaleaf, PlantType.Plantern, PlantType.Plantern },
		[PlantType.IFVIronPuff] = new List<PlantType> { PlantType.SmallPuff, PlantType.SmallPuff, PlantType.SmallPuff, PlantType.BucketPlant, PlantType.Peashooter, PlantType.Magnetshroom },
		[PlantType.UltimateMagnet] = new List<PlantType> { PlantType.Magnetshroom, PlantType.Magnetshroom, PlantType.CherryBomb, PlantType.Plantern },
		[PlantType.DeathChomper] = new List<PlantType> { PlantType.DoomShroom, PlantType.DoomShroom, PlantType.Jalapeno, PlantType.Chomper },
		[PlantType.NuclearDoomCherry] = new List<PlantType> { PlantType.CherryBomb, PlantType.CherryBomb, PlantType.DoomShroom },
		[PlantType.SuperCaltrop] = new List<PlantType> { PlantType.Caltrop, PlantType.Caltrop, PlantType.Cornpult, PlantType.Squash },
		[PlantType.IFVPumpkin] = new List<PlantType> { PlantType.Pumpkin, PlantType.Magnetshroom, PlantType.Magnetshroom },
		[PlantType.BambooDragon] = new List<PlantType> { PlantType.CherryBomb, PlantType.Jalapeno, PlantType.Firecracker },
		[PlantType.UltimateIceShroom] = new List<PlantType> { PlantType.DoomShroom, PlantType.IceShroom, PlantType.IceShroom },
		[PlantType.HypnoCattailGirl] = new List<PlantType> { PlantType.CattailGirl, PlantType.HypnoShroom },
		[PlantType.HypnoCattailGirl_land] = new List<PlantType> { PlantType.CattailGirl, PlantType.HypnoShroom },
		[PlantType.EndPumpiner] = new List<PlantType> { PlantType.Pumpkin, PlantType.Pumpkin, PlantType.WallNut, PlantType.PortalPlant },
		[PlantType.MagnetSquashNut] = new List<PlantType> { PlantType.Squash, PlantType.WallNut, PlantType.WallNut, PlantType.Magnetshroom },
		[PlantType.BigDoomNut] = new List<PlantType> { PlantType.WallNut, PlantType.DoomShroom, PlantType.WallNut, PlantType.DoomShroom },
		[PlantType.UltimateDoomGatling] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.DoomShroom, PlantType.DoomShroom },
		[PlantType.UltimateSunNut] = new List<PlantType> { PlantType.WallNut, PlantType.SunFlower, PlantType.WallNut, PlantType.WallNut },
		[PlantType.UltimateSnowGatlingPuff] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.IceShroom },
		[PlantType.SuperThreePeater_sp] = new List<PlantType> { PlantType.ThreePeater, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.Jalapeno },
		[PlantType.SuperHypnoDoom_sp] = new List<PlantType> { PlantType.HypnoShroom, PlantType.DoomShroom, PlantType.DoomShroom, PlantType.DoomShroom },
		[PlantType.UltimateChomper] = new List<PlantType> { PlantType.Peashooter, PlantType.WallNut, PlantType.Chomper, PlantType.Chomper, PlantType.CherryBomb },
		[PlantType.UltimateGatling] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.CherryBomb, PlantType.CherryBomb },
		[PlantType.UltimateFume] = new List<PlantType> { PlantType.FumeShroom, PlantType.IceShroom, PlantType.DoomShroom, PlantType.IceShroom, PlantType.HypnoShroom },
		[PlantType.UltimateTorch] = new List<PlantType> { PlantType.TorchWood, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.Squash },
		[PlantType.UltimateStar] = new List<PlantType> { PlantType.StarFruit, PlantType.Plantern, PlantType.Magnetshroom, PlantType.Magnetshroom, PlantType.Cactus },
		[PlantType.UltimateGloom] = new List<PlantType> { PlantType.FumeShroom, PlantType.IceShroom, PlantType.DoomShroom, PlantType.GloomShroom, PlantType.IceShroom },
		[PlantType.UltimateMelon] = new List<PlantType> { PlantType.Cabbagepult, PlantType.Cornpult, PlantType.Melonpult, PlantType.Melonpult, PlantType.Garlic },
		[PlantType.UltimateCannon] = new List<PlantType> { PlantType.CobCannon, PlantType.IceShroom, PlantType.IceShroom, PlantType.DoomShroom },
		[PlantType.UltimateTallNut] = new List<PlantType> { PlantType.TallNut, PlantType.TallNut, PlantType.IceShroom, PlantType.Jalapeno },
		[PlantType.UltimateHypno] = new List<PlantType> { PlantType.ScaredyShroom, PlantType.FumeShroom, PlantType.HypnoShroom, PlantType.HypnoShroom, PlantType.Magnetshroom },
		[PlantType.UltimateBigGatling] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.ThreePeater, PlantType.Jalapeno, PlantType.IceShroom },
		[PlantType.UltimateCabbage] = new List<PlantType> { PlantType.Cabbagepult, PlantType.Cabbagepult, PlantType.SunFlower, PlantType.Marigold },
		[PlantType.UltimatePumpkin] = new List<PlantType> { PlantType.Pumpkin, PlantType.Cactus, PlantType.Blover, PlantType.Magnetshroom, PlantType.Blover },
		[PlantType.UltimateSpring] = new List<PlantType> { PlantType.FumeShroom, PlantType.Magnetshroom, PlantType.HelmetPlant, PlantType.Melonpult, PlantType.Jalapeno },
		[PlantType.UltimateKelp] = new List<PlantType> { PlantType.Tanglekelp, PlantType.Squash, PlantType.ThreePeater, PlantType.Marigold, PlantType.Marigold },
		[PlantType.UltimateCorn] = new List<PlantType> { PlantType.SmallPuff, PlantType.SmallPuff, PlantType.SmallPuff, PlantType.Cornpult, PlantType.Cornpult, PlantType.Magnetshroom, PlantType.PortalPlant },
		[PlantType.UltimateSpruce] = new List<PlantType> { PlantType.SpruceShooter, PlantType.Shulkflower, PlantType.IceLotus, PlantType.SpruceShooter, PlantType.WaterAloes },
		[PlantType.UltimateBigChomper] = new List<PlantType> { PlantType.Chomper, PlantType.Chomper, PlantType.Chomper, PlantType.Chomper, PlantType.Plantern },
		[PlantType.UltimateExplodeCannon] = new List<PlantType> { PlantType.CobCannon, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.CherryBomb },
		[PlantType.UltimateSunflower] = new List<PlantType> { PlantType.SunFlower, PlantType.SunFlower, PlantType.TorchWood, PlantType.Marigold },
		[PlantType.UltimateWinterMelon] = new List<PlantType> { PlantType.Melonpult, PlantType.IceShroom, PlantType.Melonpult, PlantType.Magnetshroom, PlantType.PortalPlant },
		[PlantType.UltimateCattail] = new List<PlantType> { PlantType.CattailPlant, PlantType.Jalapeno, PlantType.Jalapeno, PlantType.CherryBomb },
		[PlantType.UltimateSeaShroom] = new List<PlantType> { PlantType.SmallPuff, PlantType.SeaShroom, PlantType.SeaShroom, PlantType.Tanglekelp, PlantType.Tanglekelp },
		[PlantType.UltimateJalapeno] = new List<PlantType> { PlantType.IceShroom, PlantType.IceShroom, PlantType.Jalapeno, PlantType.Jalapeno },
		[PlantType.UltimateLanternSplit] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Plantern, PlantType.Peashooter, PlantType.PortalPlant },
		[PlantType.UltimateHelmetGatling] = new List<PlantType> { PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.Peashooter, PlantType.BucketPlant, PlantType.HelmetPlant },
		[PlantType.UltimateHugeNut] = new List<PlantType> { PlantType.WallNut, PlantType.WallNut, PlantType.TallNut, PlantType.IceShroom, PlantType.Jalapeno },
		[PlantType.SuperHurricaneBlover] = new List<PlantType> { PlantType.Blover, PlantType.Blover, PlantType.Blover },
		[PlantType.UltimateFurnace] = new List<PlantType> { PlantType.PineFurnace, PlantType.WaterAloes, PlantType.IceLotus, PlantType.Thorns, PlantType.WaterAloes },
	};

	public static bool TryGetParents(int resultPlant, out int a, out int b)
	{
		return data.TryGetParents(resultPlant, out a, out b);
	}

	public static void InitMixData()
	{
		InitTravel();
		SpecialPlant();
		data[0, 0] = 1030;
		data[3, 3] = 255;
		data[1030, 1030] = 1032;
		data[1, 1] = 1033;
		data[2, 4] = 1162;
		data[4, 2] = 1162;
		data[0, 1] = 1000;
		data[1, 0] = 1000;
		data[0, 2] = 1001;
		data[2, 0] = 1001;
		data[1, 2] = 1002;
		data[2, 1] = 1002;
		data[2, 3] = 1003;
		data[3, 2] = 1003;
		data[0, 3] = 1004;
		data[3, 0] = 1004;
		data[1001, 2] = 1005;
		data[2, 1001] = 1005;
		data[1, 3] = 1006;
		data[3, 1] = 1006;
		data[0, 4] = 1007;
		data[4, 0] = 1007;
		data[1030, 2] = 1008;
		data[2, 1030] = 1008;
		data[1001, 0] = 1008;
		data[0, 1001] = 1008;
		data[1, 4] = 1009;
		data[4, 1] = 1009;
		data[3, 4] = 1010;
		data[4, 3] = 1010;
		data[0, 5] = 1011;
		data[5, 0] = 1011;
		data[3, 5] = 1012;
		data[5, 3] = 1012;
		data[1012, 0] = 1013;
		data[0, 1012] = 1013;
		data[1011, 3] = 1013;
		data[3, 1011] = 1013;
		data[1004, 5] = 1013;
		data[5, 1004] = 1013;
		data[1, 5] = 1014;
		data[5, 1] = 1014;
		data[5, 4] = 1015;
		data[4, 5] = 1015;
		data[5, 2] = 1016;
		data[2, 5] = 1016;
		data[1032, 2] = 1017;
		data[2, 1032] = 1017;
		data[1008, 1030] = 1017;
		data[1030, 1008] = 1017;
		data[6, 1] = 1031;
		data[6, 0] = 1018;
		data[6, 1030] = 1019;
		data[6, 3] = 1021;
		data[6, 7] = 1396;
		data[6, 9] = 1397;
		data[6, 8] = 1022;
		data[6, 10] = 1036;
		data[6, 11] = 1044;
		data[6, 1032] = 1065;
		data[7, 8] = 1023;
		data[8, 7] = 1023;
		data[8, 9] = 1024;
		data[9, 8] = 1024;
		data[7, 9] = 1025;
		data[9, 7] = 1025;
		data[1025, 8] = 1026;
		data[8, 1025] = 1026;
		data[1024, 7] = 1026;
		data[7, 1024] = 1026;
		data[1023, 9] = 1026;
		data[9, 1023] = 1026;
		data[10, 0] = 1034;
		data[0, 10] = 1034;
		data[6, 1034] = 1035;
		data[10, 7] = 1037;
		data[7, 10] = 1037;
		data[10, 9] = 1038;
		data[9, 10] = 1038;
		data[1027, 10] = 1039;
		data[10, 8] = 1041;
		data[8, 10] = 1041;
		data[10, 11] = 1040;
		data[11, 10] = 1040;
		data[7, 11] = 1043;
		data[11, 7] = 1043;
		data[9, 11] = 1042;
		data[11, 9] = 1042;
		data[8, 11] = 1045;
		data[11, 8] = 1045;
		data[1040, 7] = 1046;
		data[7, 1040] = 1046;
		data[1037, 11] = 1046;
		data[11, 1037] = 1046;
		data[1043, 10] = 1046;
		data[10, 1043] = 1046;
		data[1070, 16] = 1071;
		data[1070, 10] = 1072;
		data[1037, 1070] = 1072;
		data[14, 13] = 1047;
		data[13, 14] = 1047;
		data[14, 18] = 1055;
		data[18, 14] = 1055;
		data[13, 16] = 1054;
		data[16, 13] = 1054;
		data[14, 16] = 1058;
		data[16, 14] = 1058;
		data[13, 18] = 1059;
		data[18, 13] = 1059;
		data[18, 16] = 1053;
		data[16, 18] = 1053;
		data[16, 1053] = 1052;
		data[1053, 16] = 1052;
		data[15, 16] = 1049;
		data[15, 13] = 1050;
		data[15, 14] = 1051;
		data[15, 18] = 1056;
		data[17, 18] = 1061;
		data[18, 17] = 1061;
		data[17, 16] = 1062;
		data[16, 17] = 1062;
		data[17, 13] = 1063;
		data[13, 17] = 1063;
		data[17, 14] = 1064;
		data[14, 17] = 1064;
		data[1050, 14] = 1066;
		data[1051, 13] = 1066;
		data[15, 1047] = 1066;
		data[1067, 10] = 1068;
		data[1067, 16] = 1069;
		data[1027, 16] = 1073;
		data[1060, 16] = 1075;
		data[1062, 1060] = 1075;
		data[1060, 10] = 1074;
		ApplyVersion42Recipes();
	}

	private static void InitTravel()
	{
		data[8, 8] = 900;
		data[1006, 3] = 905;
		data[3, 1006] = 905;
		data[1074, 1075] = 906;
		data[1075, 1074] = 906;
		data[1017, 1005] = 901;
		data[1005, 1017] = 901;
		data[1013, 1016] = 903;
		data[1016, 1013] = 903;
	}

	private static void SpecialPlant()
	{
		data[3, 1027] = 1027;
		data[17, 1060] = 1060;
		data[7, 1070] = 1070;
		data[12, 1067] = 1067;
		data[(int)PlantType.Cornpult, (int)PlantType.CobCannon] = (int)PlantType.CobCannon;
		data[(int)PlantType.SpruceShooter, (int)PlantType.SpruceBallista] = (int)PlantType.SpruceBallista;
	}

	public static void SetPlants(int level)
	{
		switch (level)
		{
		case 2:
			SetPlantsInLv2();
			break;
		case 3:
			SetPlantsInLv3();
			break;
		case 4:
			SetPlantsInLv4();
			break;
		case 5:
			SetPlantsInLv5();
			break;
		case 6:
			SetPlantsInLv6();
			break;
		case 7:
			SetPlantsInLv7();
			break;
		case 8:
			SetPlantsInLv8();
			break;
		case 9:
			SetPlantsInLv9();
			break;
		case 10:
			SetPlantsInLv10();
			break;
		case 11:
			SetPlantsInLv11();
			break;
		case 12:
			SetPlantsInLv12();
			break;
		case 13:
			SetPlantsInLv13();
			break;
		case 14:
			SetPlantsInLv14();
			break;
		case 15:
			SetPlantsInLv15();
			break;
		case 16:
			SetPlantsInLv16();
			break;
		case 17:
			SetPlantsInLv17();
			break;
		case 18:
			SetPlantsInLv18();
			break;
		}
	}

	private static int GetRandomNumberInNumbers(int[] numbers)
	{
		int num = new System.Random().Next(numbers.Length);
		return numbers[num];
	}

	private static void SetPlantsInLv2()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1030, 1032, 0, 1034, 1030, 1020 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				component.SetPlant(i, j, GetRandomNumberInNumbers(numbers));
			}
		}
	}

	private static void SetPlantsInLv3()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1016, 1012, 1011, 1015, 1034, 1030 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				if (i == 0)
				{
					component.SetPlant(i, j, 1005);
				}
				else
				{
					component.SetPlant(i, j, GetRandomNumberInNumbers(numbers));
				}
			}
		}
	}

	private static void SetPlantsInLv4()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1015, 4, 1010, 1007, 5, 1016 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				if (i == 0)
				{
					component.SetPlant(i, j, 1013);
					continue;
				}
				var planted = component.SetPlant(i, j, GetRandomNumberInNumbers(numbers));
				if (planted != null && planted.TryGetComponent<PotatoMine>(out var mine))
					mine.attributeCountdown = 0f;
			}
		}
	}

	private static void SetPlantsInLv5()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1012, 1003, 1029, 1004, 3, 1034 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				component.SetPlant(i, j, GetRandomNumberInNumbers(numbers));
			}
		}
	}

	private static void SetPlantsInLv6()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[10] { 1001, 1008, 1017, 1003, 1010, 1013, 1034, 1029, 1020, 1016 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				component.SetPlant(i, j, GetRandomNumberInNumbers(numbers));
			}
		}
	}

	private static void SetPlantsInLv7()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1021, 1022, 1019, 1018, 6, 1036 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv8()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 7, 1023, 1037, 1025, 6, 1018 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv9()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[7] { 1022, 8, 1041, 1024, 7, 1021, 1018 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv10()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[7] { 1025, 1024, 9, 1026, 1038, 7, 1018 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv11()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1035, 1041, 1037, 1036, 1039, 1038 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv12()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[14]
		{
			1037, 1038, 1046, 1026, 1023, 1024, 1044, 1042, 1021, 1026,
			1035, 1019, 1025, 1028
		};
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				int randomNumberInNumbers = GetRandomNumberInNumbers(numbers);
				component.SetPlant(i, j, randomNumberInNumbers);
				if (GameAPP.board.GetComponent<CreatePlant>().IsPuff(randomNumberInNumbers))
				{
					component.SetPlant(i, j, randomNumberInNumbers);
					component.SetPlant(i, j, randomNumberInNumbers);
				}
			}
		}
	}

	private static void SetPlantsInLv13()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1005, 1032, 1034, 17, 1032, 1047 };
		int[] numbers2 = new int[3] { 12, 15, 1051 };
		int[] numbers3 = new int[4] { 1005, 1032, 1034, 1032 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3);
				}
			}
		}
	}

	private static void SetPlantsInLv14()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[4] { 14, 1055, 1064, 1047 };
		int[] numbers2 = new int[2] { 12, 1051 };
		int[] numbers3 = new int[3] { 14, 1055, 1047 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3);
				}
			}
		}
	}

	private static void SetPlantsInLv15()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 13, 1054, 1063, 5, 1016, 3 };
		int[] numbers2 = new int[1] { 12 };
		int[] numbers3 = new int[4] { 13, 1054, 5, 3 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3);
				}
			}
		}
	}

	private static void SetPlantsInLv16()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[6] { 1061, 1062, 1063, 1064, 1060, 3 };
		int[] numbers2 = new int[3] { 12, 1049, 15 };
		int[] numbers3 = new int[2] { 1070, 3 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2, null, default(Vector2), isFreeSet: true);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3, null, default(Vector2), isFreeSet: true);
				}
			}
		}
	}

	private static void SetPlantsInLv17()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[7] { 1032, 1017, 14, 1052, 1055, 1053, 1061 };
		int[] numbers2 = new int[2] { 12, 1050 };
		int[] numbers3 = new int[5] { 1032, 1017, 1052, 1055, 1053 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2, null, default(Vector2), isFreeSet: true);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3, null, default(Vector2), isFreeSet: true);
				}
			}
		}
	}

	private static void SetPlantsInLv18()
	{
		CreatePlant component = GameAPP.board.GetComponent<CreatePlant>();
		int[] numbers = new int[11]
		{
			1047, 1073, 1052, 1058, 1060, 1063, 14, 1062, 1016, 1020,
			1055
		};
		int[] numbers2 = new int[5] { 12, 1067, 15, 1051, 1056 };
		int[] numbers3 = new int[8] { 1047, 1052, 1058, 14, 1073, 1016, 1020, 1055 };
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 6; j++)
			{
				if (j == 2 || j == 3)
				{
					int randomNumberInNumbers = GetRandomNumberInNumbers(numbers2);
					component.SetPlant(i, j, randomNumberInNumbers, null, default(Vector2), isFreeSet: true);
					if (randomNumberInNumbers == 12)
					{
						int randomNumberInNumbers2 = GetRandomNumberInNumbers(numbers3);
						component.SetPlant(i, j, randomNumberInNumbers2, null, default(Vector2), isFreeSet: true);
					}
				}
				else
				{
					int randomNumberInNumbers3 = GetRandomNumberInNumbers(numbers);
					component.SetPlant(i, j, randomNumberInNumbers3, null, default(Vector2), isFreeSet: true);
				}
			}
		}
	}
}
