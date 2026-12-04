using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Radiat
{
    public sealed class RadiatApplicationIcon : IPreprocessBuildWithReport
    {
        const string IconPath = "Assets/Radiat/Branding/RadiatIcon.png";
        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.StandaloneWindows ||
                report.summary.platform == BuildTarget.StandaloneWindows64)
                Apply();
        }

        [MenuItem("Radiat/Use Radik as Windows build icon")]
        public static void Apply()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (!icon)
            {
                Debug.LogWarning("Radiat: could not find " + IconPath);
                return;
            }

            var target = NamedBuildTarget.Standalone;
            var sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes.Length == 0) return;
            var current = PlayerSettings.GetIcons(target, IconKind.Application);
            bool alreadySet = current.Length == sizes.Length;
            foreach (var texture in current) alreadySet &= texture == icon;
            if (alreadySet) return;
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
        }
    }
}
