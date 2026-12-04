using System;

/// <summary>Changes to the current lawn are session options, independent of saved progression.</summary>
public static class EvolutionModeDirector
{
	public static event Action Changed;

	public static bool OdysseySpeedBoostEnabled { get; private set; }
	public static bool OdysseyRewardBoostEnabled { get; private set; }
	public static bool UltimateFusionUnlocked { get; private set; }
	public static bool ExtendedWavesEnabled { get; private set; }
	public static float OdysseyAttackMultiplier => OdysseySpeedBoostEnabled ? 1.25f : 1f;

	public static void SetOdysseySpeedBoost(bool enabled)
	{
		OdysseySpeedBoostEnabled = enabled;
		Changed?.Invoke();
	}

	public static void SetOdysseyRewardBoost(bool enabled)
	{
		OdysseyRewardBoostEnabled = enabled;
		Changed?.Invoke();
	}

	public static void SetUltimateFusionUnlocked(bool enabled)
	{
		UltimateFusionUnlocked = enabled;
		Changed?.Invoke();
	}

	public static void SetExtendedWavesEnabled(bool enabled)
	{
		ExtendedWavesEnabled = enabled;
		Changed?.Invoke();
	}

	public static void SetFogEnabled(bool enabled)
	{
		EvolutionFogSystem.SetFogEnabled(enabled);
		Changed?.Invoke();
	}

	public static void SetSnowEnvironmentActive(bool enabled)
	{
		if (enabled != EvolutionSnowSystem.IsSnowEnvironmentActive)
			ApplySnowTransition(enabled);
		EvolutionSnowSystem.SetSnowEnvironmentActive(enabled);
		Changed?.Invoke();
	}

	public static bool GrantsUltimateFusion(int seedType) =>
		UltimateFusionUnlocked && seedType >= 900 && seedType < 1000;

	// Round down half units and saturate the 32-bit reward counter.
	public static int ApplyRewardBoost(int amount) =>
		OdysseyRewardBoostEnabled && amount > 0
			? (int)Math.Min(int.MaxValue, (long)amount + amount / 2)
			: amount;

	internal static void ResetForLawn()
	{
		if (EvolutionSnowSystem.IsSnowEnvironmentActive)
			ApplySnowTransition(false);
		OdysseySpeedBoostEnabled = OdysseyRewardBoostEnabled = UltimateFusionUnlocked = ExtendedWavesEnabled = false;
		EvolutionFogSystem.ResetForTests();
		EvolutionSnowSystem.ResetForTests();
		Changed?.Invoke();
	}

	public static void ResetForTests() => ResetForLawn();

	private static void ApplySnowTransition(bool enabling)
	{
		var board = Board.Instance;
		if (board == null || board.plantArray == null)
			return;

		foreach (var unit in board.plantArray)
		{
			if (unit == null || !unit.TryGetComponent<Plant>(out var plant))
				continue;
			if (enabling)
			{
				plant.SpeedBeforeSnow = plant.thePlantSpeed;
				continue;
			}

			if (plant.SpeedBeforeSnow is float previousSpeed)
			{
				float frost = EvolutionSnowSystem.GetFrostLevel(plant);
				float snowSpeed = frost >= 80f ? 0.5f : frost >= 40f ? 0.75f : 1f;
				// Leave independent changes such as a nut's paused animation alone.
				if (plant.thePlantSpeed == snowSpeed)
					plant.thePlantSpeed = previousSpeed;
				plant.SpeedBeforeSnow = null;
			}
		}
	}
}
