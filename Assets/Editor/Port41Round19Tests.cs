using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor.iOS.Xcode;
using UnityEngine;
using static Port41EngineeringTests;

public static class Port41Round19Tests
{
    internal static string CaptureDirectory => Environment.GetEnvironmentVariable("PORT41_E22_CAPTURE_ROOT")
        ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Codex_Runs/R19_Screenshots"));

    public static void TestE22()
    {
        string project = Path.GetDirectoryName(Application.dataPath);
        string quality = File.ReadAllText(Path.Combine(project, "ProjectSettings/QualitySettings.asset"));
        var levels = Regex.Matches(quality, @"(?m)^\s*vSyncCount: (\d+)\s*$").Cast<Match>().ToArray();
        Require(levels.Length == QualitySettings.names.Length && levels.All(level => level.Groups[1].Value == "0"),
            "E22 every serialized quality level disables vSync.");
        string settings = File.ReadAllText(Path.Combine(project, "ProjectSettings/ProjectSettings.asset"));
        Require(Regex.IsMatch(settings, @"(?m)^  appleEnableProMotion: 1\s*$"), "E22 Unity's iOS ProMotion support is enabled.");

        int oldRate = Application.targetFrameRate;
        int oldSync = QualitySettings.vSyncCount;
        const string preferenceKey = "Evolution.Display.FrameRate";
        bool hadPreference = PlayerPrefs.HasKey(preferenceKey);
        int oldPreference = PlayerPrefs.GetInt(preferenceKey);
        string tempPath = Port41VerificationPaths.Scratch($"e22-{Guid.NewGuid():N}.plist");
        try
        {
            MobileFrameRate.Apply(MobileFrameRate.Default);
            Require(Application.targetFrameRate == 120 && QualitySettings.vSyncCount == 0, "E22 runtime defaults to a 120 fps request.");
            MobileFrameRate.SetPreference(60);
            Require(Application.targetFrameRate == 60 && MobileFrameRate.Preferred == 60,
                "E22 the 60 fps setting updates the runtime and persists independently of game saves.");
            var plist = new PlistDocument();
            plist.root.SetString("CFBundleIdentifier", "com.example.pvzrh");
            plist.WriteToFile(tempPath);
            IOSPortBuilder.SetProMotion(tempPath);
            plist.ReadFromFile(tempPath);
            Require(plist.root.values[IOSPortBuilder.ProMotionPlistKey].AsBoolean()
                && plist.root.values["CFBundleIdentifier"].AsString() == "com.example.pvzrh",
                "E22 the export writer inserts a boolean true and preserves signed bundle metadata.");
        }
        finally
        {
            Application.targetFrameRate = oldRate;
            QualitySettings.vSyncCount = oldSync;
            if (hadPreference) PlayerPrefs.SetInt(preferenceKey, oldPreference);
            else PlayerPrefs.DeleteKey(preferenceKey);
            PlayerPrefs.Save();
            File.Delete(tempPath);
        }

        Port41Round19RecognitionTests.Run();
        Port41Round19DrawingTests.Run();
        Port41Round19ViewTests.Run();
        Debug.Log($"[E22 PASS] Offline MaLiang, 60/120 fps requests, {levels.Length} quality levels, and iOS ProMotion plist export.");
    }

    public static IEnumerator RunLive() => Port41Round4PlayRunner.RunSuites(19,
        ("Board gestures and transition budget", Port41Round19ControlTests.RunLive()),
        ("Garden tools", Port41Round19GardenTests.RunLive()),
        ("Offline MaLiang drawing and selection", Port41Round19DrawingTests.RunLive()),
        ("Fixed view bindings", Port41Round19ViewTests.RunLive()),
        ("4:3 Metal screenshots", Port41Round18VisualTests.RunRound19Views()));
}
