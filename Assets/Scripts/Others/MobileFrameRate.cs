using UnityEngine;

public static class MobileFrameRate
{
    public const int Default = 120;
    private const string PreferenceKey = "Evolution.Display.FrameRate";

    public static int Preferred => Normalize(PlayerPrefs.GetInt(PreferenceKey, Default));

    public static int Normalize(int requested) => requested == 60 ? 60 : Default;

    public static void Apply(int requested)
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Normalize(requested);
    }

    public static void SetPreference(int requested)
    {
        int value = Normalize(requested);
        PlayerPrefs.SetInt(PreferenceKey, value);
        PlayerPrefs.Save();
        Apply(value);
    }
}
