#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ConquerorOfDimension.Editor
{
    [InitializeOnLoad]
    public static class AppIconSetter
    {
        private const string IconAssetPath = "Assets/Resources/Intro/game_logo.jpg";
        private const string TornButtonPath = "Assets/Resources/UI/torn_paper_button.png";

        static AppIconSetter()
        {
            EditorApplication.delayCall += ApplyIconIfNeeded;
        }

        [MenuItem("Conqueror Of Dimension/Apply Game Icon")]
        public static void ApplyIconIfNeeded()
        {
            TextureImporter btnImporter = AssetImporter.GetAtPath(TornButtonPath) as TextureImporter;
            if (btnImporter != null && (!btnImporter.isReadable || !btnImporter.alphaIsTransparency))
            {
                btnImporter.isReadable = true;
                btnImporter.alphaIsTransparency = true;
                btnImporter.SaveAndReimport();
            }

            TextureImporter iconImporter = AssetImporter.GetAtPath(IconAssetPath) as TextureImporter;
            if (iconImporter != null && !iconImporter.isReadable)
            {
                iconImporter.isReadable = true;
                iconImporter.SaveAndReimport();
            }

            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = true;

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconAssetPath);
            if (iconTex == null) return;

            ApplyIconsToTargetGroup(BuildTargetGroup.Unknown, iconTex);
            ApplyIconsToTargetGroup(BuildTargetGroup.Standalone, iconTex);
        }

        private static void ApplyIconsToTargetGroup(BuildTargetGroup group, Texture2D iconTex)
        {
            Texture2D[] currentIcons = PlayerSettings.GetIconsForTargetGroup(group);
            if (currentIcons != null && currentIcons.Length > 0 && currentIcons[0] == iconTex) return;

            int[] sizes = PlayerSettings.GetIconSizesForTargetGroup(group);
            if (sizes == null || sizes.Length == 0)
            {
                PlayerSettings.SetIconsForTargetGroup(group, new[] { iconTex });
            }
            else
            {
                Texture2D[] icons = new Texture2D[sizes.Length];
                for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
                PlayerSettings.SetIconsForTargetGroup(group, icons);
            }
        }
    }
}
#endif
