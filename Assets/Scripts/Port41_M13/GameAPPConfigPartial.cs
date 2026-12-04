using GameLevel.RogueShooting;
using UnityEngine;

public partial class GameAPP
{
    public static bool TravelMenu;
    public static KeyCode keyCode = KeyCode.None;
    public static readonly System.Collections.Generic.List<KeyCode> keyCode2 = new System.Collections.Generic.List<KeyCode>();
    public static GameAPP Instance => gameAPP != null ? gameAPP.GetComponent<GameAPP>() : null;

    public static bool GetKey(KeyCode code) =>
        code != KeyCode.None && (Input.GetKey(code) || keyCode2.Contains(code));

    public static bool GetKeyDown(KeyCode code) =>
        code != KeyCode.None && (Input.GetKeyDown(code) || keyCode == code);

    private void LateUpdate()
    {
        keyCode = KeyCode.None;
    }
    public static DelayAction delayAction
    {
        get
        {
            if (gameAPP == null) return null;
            var actions = gameAPP.GetComponent<DelayAction>();
            return actions != null ? actions : gameAPP.AddComponent<DelayAction>();
        }
    }
    public static GameConfig config = new GameConfig();
    public static string playerName = "";
    public static ResourcesManager resourcesManager = new ResourcesManager();
    public static System.Collections.Generic.List<MixData.PlantType> bannedInPVPScaryPot = new System.Collections.Generic.List<MixData.PlantType>();
    public static System.Collections.Generic.List<ZombieType> bannedInPVPScaryPot_zombie = new System.Collections.Generic.List<ZombieType>();
    public static bool[] IZLevelCompleted = new bool[128];
    public static System.Collections.Generic.HashSet<int> exploreLevelCompleted = new System.Collections.Generic.HashSet<int>();
    public static System.Collections.Generic.HashSet<int> skinLevelCompleted = new System.Collections.Generic.HashSet<int>();
    public static System.Collections.Generic.HashSet<int> customCompleted = new System.Collections.Generic.HashSet<int>();
    public static System.Collections.Generic.HashSet<string> nameLevelCompleted = new System.Collections.Generic.HashSet<string>();

    public static void PlaySound(int theSoundID, float theVolume, float pitch)
    {
        if (theSoundID < 0) return;
        PlayResolvedSound(theSoundID, audioPrefab[theSoundID], Mathf.Clamp01(theVolume), pitch);
    }
}
