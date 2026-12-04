using System.Collections;
using UnityEngine;

public class AnimUIOver : MonoBehaviour
{
	private Board board;
	private bool completed;

	private void Start()
	{
		board = GetComponentInParent<Board>();
		if (board == null) board = Board.Instance;
	}

	public void Die()
	{
		if (completed) return;
		completed = true;
		CompleteIntro(board);
		Object.Destroy(base.gameObject);
	}

	internal static void CompleteIntro(Board board)
	{
		if (board == null || board != Board.Instance) return;
		var hud = board.theInGameUI;
		var plantHud = hud != null ? hud.GetComponent<InGameUIMgr>() : null;
		if (plantHud == null && (!board.isIZ || hud == null || !hud.TryGetComponent<InGameUI_IZ>(out _))) return;
		GameAPP.theGameStatus = 0;
		board.droppedAwardOrOver = false;
		foreach (Transform item in board.transform)
		{
			if (item.CompareTag("Zombie"))
			{
				Object.Destroy(item.gameObject);
			}
		}
		int scene = UIMgr.GetSceneType(GameAPP.theBoardType, GameAPP.theBoardLevel);
		if (board.boardTag.snowBoss)
			GameAPP.ChangeMusic(MusicType.Snow_boss);
		else
			GameAPP.ChangeLawnMusic(scene, System.Array.IndexOf(board.roadType, 1) >= 0);
		TowerData.SetCamera();
		plantHud?.ShowBattleHud();
		if (board.boardTag.snowBoss)
		{
			var spawn = CreateZombie.Instance;
			var zombie = spawn != null ? spawn.SetZombie(9, 2, (int)ZombieType.UltimateSnowZombie, 9.9f) : null;
			if (zombie != null && zombie.TryGetComponent<UltimateSnowZombie>(out var snowBoss))
			{
				snowBoss.boss = true;
				snowBoss.theMaxHealth = GameAPP.theBoardType == (int)LevelType.NewAdvanture ? 60000 : 90000;
				snowBoss.theHealth = snowBoss.theMaxHealth;
				snowBoss.theAttackDamage = 100;
			}
		}

		if (board.boardTag.isBejeweled && (board.plantArray == null || System.Array.TrueForAll(board.plantArray, p => p == null)))
		{
			BejeweledManager bm = BejeweledManager.Instance != null
				? BejeweledManager.Instance
				: Object.FindFirstObjectByType<BejeweledManager>();
			bm?.SetBejeweledPlant();
		}

		AdvantureManager.Instance?.OnGameStart();
		SeedLibrary.Instance?.OnStartGame();
		if (GameAPP.theBoardType == (int)LevelType.Challenge)
		{
			var challenge = (ChallengeLevel)GameAPP.theBoardLevel;
			if (challenge is ChallengeLevel.Shooting6 or ChallengeLevel.Shooting7 or ChallengeLevel.Shooting8)
				ShootingData.PrepareUpgradeCards(board, challenge);
			else Mouse.PrepareShootingCards(challenge);
		}

		if (GameAPP.theBoardType != 1 || GameAPP.theBoardLevel != 114)
		{
			ShowText(board);
		}
		else
		{
			ShowText(board);
		}

		if (board.boardTag.enableTravelBuff)
		{
			TravelMgr.Instance?.OnGameStart(board);
		}

		if (board.boardTag.oppsiteBuff)
		{
			OppsiteConfig(board);
		}

		if (GameLevel.LevelManager.TryGetLevelData(out var ld) && ld != null)
		{
			ld.OnAnimUIOver(board);
		}
	}

	private static void OppsiteConfig(Board board)
	{
		if (board == null) return;
		board.StartCoroutine(OppsiteConfigRoutine(board));
	}

	private static IEnumerator OppsiteConfigRoutine(Board board)
	{
		yield return new WaitForSecondsRealtime(0.1f);
		if (board != null && board == Board.Instance)
		{
			OppsiteBuff.ShowConfig(board);
		}
	}

	public void ShowText()
	{
		ShowText(board != null ? board : Board.Instance);
	}

	private static string BattlePanHint()
	{
		if (!BoardViewportController.CanPan(Camera.main)) return null;
		return Application.isMobilePlatform ? "双指横向拖动可查看战场" : "按住鼠标中键横向拖动可查看战场";
	}

	internal static void ShowText(Board board)
	{
		string text = null;
		float duration = 7f;
		bool force = false;

		if (GameAPP.theBoardType == 0)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 1:
				text = "试试把豌豆种到向日葵上面";
				break;
			case 2:
				text = "手里拿着植物时可以融合的植物会发光";
				break;
			case 3:
				text = "坚果融合后可以回满血哦";
				break;
			case 4:
				text = "手套可以自由移动或融合植物";
				break;
			case 7:
				text = "礼盒可开出基础植物，亦可作为任意基础植物进行融合";
				break;
			case 8:
				text = "僵尸掉落的铁桶可以放到豌豆射手和坚果墙上";
				break;
			case 9:
				text = "高坚果作为紫卡只能放在坚果墙上";
				break;
			case 10:
				text = "一个格子里可以放3个小喷菇";
				break;
			case 11:
				text = "小秘密：小喷菇+向日葵=阳光菇";
				break;
			case 13:
				text = "肥料可用于给植物回血，更多用法自行探索";
				break;
			case 16:
				text = "毁灭大喷菇要手动点击哦";
				break;
			case 17:
				text = "橄榄帽可以放到高坚果上";
				break;
			case 18:
				text = "忧郁菇作为紫卡只能放在大喷菇上";
				break;
			case 19:
				text = "听说了吗？有的睡莲头上会长植物";
				break;
			case 24:
				text = "传说有些僵尸被刺红温了更容易受伤";
				break;
			case 26:
				text = "地刺王作为紫卡只能放在地刺上";
				break;
			case 27:
				text = "猫尾草作为紫卡只能放在睡莲上";
				break;
			case 28:
				text = "海光菇的效率似乎比阳光菇还要高";
				break;
			case 31:
				text = "木锤会送一只僵尸归西";
				break;
			}
		}
		else if (GameAPP.theBoardType == 1)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 1:
				text = "超级樱桃射手+樱桃机枪射手";
				break;
			case 2:
				text = "火爆窝瓜+超级火炬";
				break;
			case 3:
				text = "魅惑菇+魅惑菇";
				break;
			case 4:
				text = "超级大喷菇+寒冰魅惑菇";
				break;
			case 5:
				text = "超级大嘴花+樱桃大嘴花";
				break;
			case 6:
				text = "小心你没见过的僵尸！";
				break;
			case 7:
				text = "豌豆+樱桃+樱桃";
				break;
			case 10:
				text = "豌豆+坚果+大嘴花";
				break;
			case 19:
				text = "大喷菇+胆小菇+魅惑菇";
				break;
			case 22:
				text = "大喷菇+寒冰菇+毁灭菇";
				break;
			case 25:
				text = "使用豌豆、双发、裂荚、机枪来传递胆小菇的子弹";
				break;
			case 29:
				text = "这一关只能种植或融合小喷菇！";
				break;
			case 31:
				text = "火炬+辣椒+辣椒";
				break;
			case 32:
				text = "水草+窝瓜+三线";
				break;
			case 35:
			case 36:
				text = "击败僵尸以获取阳光";
				break;
			case 40:
				text = "这关手套没有冷却，请放心使用";
				break;
			case 45:
				text = "超级杨桃+磁力仙人掌";
				break;
			case 46:
				text = "超级大喷菇+寒冰忧郁菇";
				break;
			case 47:
				text = BattlePanHint();
				break;
			case 50:
				text = "向狙击豌豆售卖机枪来获得奖励";
				break;
			case 51:
				text = "超级南瓜+磁力三叶草";
				break;
			case 54:
				text = "杨桃+路灯花+磁力菇";
				break;
			case 55:
				text = "仙人掌+南瓜+三叶草";
				break;
			case 60:
				text = "超级投手+蒜瓜";
				break;
			case 70:
				text = "寒冰加农炮+寒冰毁灭菇";
				break;
			case 71:
				text = "超级伞+菜伞";
				break;
			case 74:
				text = "西瓜+卷心菜+玉米";
				break;
			case 75:
				text = "金伞+大蒜或金蒜+伞";
				break;
			case 78:
				text = "保护你的吸金磁";
				break;
			case 79:
				text = "三线+火爆辣椒x3";
				break;
			case 81:
			case 138:
				text = "保护你的胆小菇";
					var panHint = BattlePanHint();
					if (!string.IsNullOrEmpty(panHint)) text += "\n" + panHint;
				break;
			case 83:
			case 97:
				text = "保护你的超级保龄球坚果";
				break;
			case 94:
				text = "超级魅惑菇+磁力魅惑菇";
				break;
			case 96:
				text = "抓取植物后点击自身即可拆解";
				break;
			case 98:
				text = "WASD控制植物移动，Q植物显血，R僵尸显血\n植物碰撞道具箱视为拾取道具";
				break;
			case 100:
				text = "完成75次配对以赢得游戏";
				break;
			case 101:
				text = "猫瓜+香蒲";
				break;
			case 104:
				text = "使用花园中2~4行植物参战，相同类型的植物只能使用一株";
				break;
			case 108:
				text = "机枪炮台+黑曜石辣椒";
				break;
			case 111:
				text = "按V键切换僵尸手套来挪动僵尸";
				break;
			case 114:
				text = "点击射手、投手来操控（按WASD）（僵尸显血由W调整为R）\n使用手套点击植物点击自己来升级，融合时重置植物等级，但会返还升级消耗的阳光\n阳光来源为铲植物或者击杀僵尸，礼盒前期不会开强力植物，会随关卡进程逐步解锁\n卡槽中的4个空位定期刷新，可用于直接购买植物";
				duration = 15f;
				force = true;
				break;
			case 121:
				text = "闪电洋葱不能死亡";
				break;
			case 128:
				text = "云杉+钢叶草+水滴芦荟";
				break;
			case 132:
				text = "让窝瓜砸空可以获得奖励！";
				break;
			case 145:
				text = "用左侧摇杆移动，双击摇杆中心切换镜头跟随";
				break;
			case 148:
				text = "让魅惑僵尸走到旗帜附近以夺取旗帜\n赚取1000分或坚持到100波胜利";
				break;
			case 152:
			case 153:
			case 154:
			case 155:
				text = "在剩余时间结束前撤离";
				duration = 3f;
				break;
			case 156:
				text = "按W和S控制移动，按tab切换控制模式\n击碎3组墓碑来获取胜利";
				break;
			case 159:
				text = "磁力坚果不能死亡";
				break;
			case 162:
				text = "在三线射手上放置融合洋芋";
				break;
			case 165:
				text = "一次性消除4个及以上植物会有额外效果";
				break;
			case 169:
				text = "按WASD来操控迷你巨人，持续5秒不操控则迷你巨人会自动攻击";
				break;
			case 170:
				text = "力量会给予希望";
				break;
			}
		}
		else if (GameAPP.theBoardType == 6)
		{
			if (GameAPP.theBoardLevel == 3)
			{
				text = "按V切换僵尸手套，此关卡僵尸手套无cd";
			}
		}
		else if (GameAPP.theBoardType == 8)
		{
			switch (GameAPP.theBoardLevel)
			{
			case 1:
				text = "小松炉可以保护本格植物不被冰冻\n也可以缓慢消除本格的冰块";
				break;
			case 2:
				text = "云杉弓箭手不怕寒冷效果，而且攻击附带穿透";
				break;
			case 3:
				text = "钢叶草的近战伤害非常高";
				break;
			case 4:
				text = "雪莲可以从雪球效果中获益";
				break;
			case 5:
				text = "芦荟可以从雪球和寒冰菇效果中获益";
				break;
			}
		}
		else if (GameAPP.theBoardType == 4)
		{
			text = ExploreDataManager.GetLevelData((MixData.PlantType)GameAPP.theBoardLevel)?.tips;
		}
		else if (GameAPP.theBoardType == 10)
		{
			if (AdvantureConfig._levelStrategies != null &&
				AdvantureConfig._levelStrategies.TryGetValue((AdvantureLevel)GameAPP.theBoardLevel, out var strat) &&
				strat != null)
			{
				string tip = strat.GetLevelTip();
				if (!string.IsNullOrEmpty(tip))
				{
					text = tip;
				}
			}
		}

		if (board.boardTag.isTowerDefence)
			text = string.IsNullOrEmpty(text) ? "拿起炮塔后长按草坪可转向" : text + "\n拿起炮塔后长按草坪可转向";
		if (board.boardTag.rogueShooting)
		{
			string moveHint = GameAPP.config?.shootingWithoutGlove == true
				? "长按可移动植物，切换连续移动" : "用手套拿起植物后长按草坪，切换连续移动";
			text = string.IsNullOrEmpty(text) ? moveHint : text + "\n" + moveHint;
		}
		if (!string.IsNullOrEmpty(text))
		{
			if (InGameText.Instance != null)
			{
				InGameText.Instance.ShowText(text, duration, force, 0);
			}
		}
	}

	private void DieHugeWave()
	{
		if (completed) return;
		completed = true;
		if (board != null && board == Board.Instance && board.boardTag.oppsiteBuff
			&& GameAPP.theGameStatus == (int)GameAPP.GameStatus.InGame)
			OppsiteBuff.ShowChoice();
		Die1();
	}

	public void Die1()
	{
		Object.Destroy(base.gameObject);
	}
}
