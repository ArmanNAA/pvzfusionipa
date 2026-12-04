using System;
using Cysharp.Threading.Tasks;
using Spine;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

public static class Port41BootstrapValidator
{
    public static void ValidateCompileAndPackages()
    {
        try
        {
            Type spineCSharpType = typeof(SkeletonData);
            Type spineUnityType = typeof(SkeletonAnimation);
            Type uniTaskType = typeof(UniTask);
            Type gameAppType = typeof(GameAPP);
            Type mixDataType = typeof(MixData);

            BuildTarget activeTarget = EditorUserBuildSettings.activeBuildTarget;
            if (activeTarget != BuildTarget.iOS)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
                activeTarget = EditorUserBuildSettings.activeBuildTarget;
            }

            Debug.Log($"[Port41BootstrapValidator] OK: BuildTarget={activeTarget}");
            Debug.Log($"[Port41BootstrapValidator] SpineCSharp={spineCSharpType.AssemblyQualifiedName}");
            Debug.Log($"[Port41BootstrapValidator] SpineUnity={spineUnityType.AssemblyQualifiedName}");
            Debug.Log($"[Port41BootstrapValidator] UniTask={uniTaskType.AssemblyQualifiedName}");
            Debug.Log($"[Port41BootstrapValidator] GameAPP={gameAppType.AssemblyQualifiedName}");
            Debug.Log($"[Port41BootstrapValidator] MixData={mixDataType.AssemblyQualifiedName}");

            EditorApplication.Exit(activeTarget == BuildTarget.iOS ? 0 : 2);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Port41BootstrapValidator] Validation failed: {ex}");
            EditorApplication.Exit(1);
        }
    }
}
