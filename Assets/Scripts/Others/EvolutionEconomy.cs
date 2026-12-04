using System;
using UnityEngine;

public static class EvolutionEconomy
{
	private const string WalletKey = "PvZFusion.Evolution.Wallet.Coins.v1";
	private const string TestWalletKey = WalletKey + ".Test";
	private static string activeKey = WalletKey;

	public static event Action<int> OnMoneyChanged;

	public static int GetMoney()
	{
		return Math.Max(0, PlayerPrefs.GetInt(activeKey, 0));
	}

	// Port41 resolves this entry point by reflection in the iOS player.
	[UnityEngine.Scripting.Preserve]
	public static void AddMoney(int amount)
	{
		if (amount <= 0)
			return;

		int current = GetMoney();
		int next = (int)Math.Min(int.MaxValue, (long)current + EvolutionModeDirector.ApplyRewardBoost(amount));
		if (next != current)
			Store(next);
	}

	public static bool TrySpendMoney(int amount)
	{
		int current = GetMoney();
		if (amount <= 0 || amount > current)
			return false;

		Store(current - amount);
		return true;
	}

	private static void Store(int balance)
	{
		PlayerPrefs.SetInt(activeKey, balance);
		PlayerPrefs.Save();
		OnMoneyChanged?.Invoke(balance);
	}

	// Test runs use a separate preference even when run inside an existing player's editor.
	public static void ResetForTests()
	{
		int previous = GetMoney();
		activeKey = TestWalletKey;
		PlayerPrefs.DeleteKey(TestWalletKey);
		PlayerPrefs.Save();
		if (previous != 0)
			OnMoneyChanged?.Invoke(0);
	}

	public static void EndTests()
	{
		if (activeKey != TestWalletKey)
			return;

		int previous = GetMoney();
		activeKey = WalletKey;
		PlayerPrefs.DeleteKey(TestWalletKey);
		PlayerPrefs.Save();
		int current = GetMoney();
		if (previous != current)
			OnMoneyChanged?.Invoke(current);
	}
}
