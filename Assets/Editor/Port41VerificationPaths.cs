using System;
using System.IO;
using UnityEngine;

internal static class Port41VerificationPaths
{
    // Batch verification can keep all intermediate bundles and save fixtures in the project.
    private static string OutputRoot => Environment.GetEnvironmentVariable("PORT41_VERIFICATION_ROOT");

    internal static string Artifact(string name) => Path.GetFullPath(Path.Combine(
        OutputRoot ?? Path.Combine(Application.dataPath, "../../logs"), name));

    internal static string Scratch(string name) => Path.GetFullPath(Path.Combine(
        OutputRoot ?? Application.temporaryCachePath, name));

    internal static IDisposable UseSaveProfile() => OutputRoot == null ? null :
        EvolutionSaveProfiles.UseTestDirectory(Scratch("engineering-profile-" + Guid.NewGuid().ToString("N")));
}
