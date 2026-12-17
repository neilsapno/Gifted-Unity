#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace Gifted.Editor
{
    /// <summary>
    /// Ensures Unity Services Push Notifications Android classes and callback interface
    /// are preserved when R8/ProGuard minification is enabled on Android Release builds.
    /// </summary>
    internal sealed class AndroidProguardPostProcessor : IPostGenerateGradleAndroidProject
    {
        private const string KeepRuleMarker = "com.unity.services.pushnotifications.android";
        private const string KeepRules =
            "\n# Keep UGS Push Notifications JNI classes & callback interface from R8 stripping/obfuscation\n" +
            "-keep class com.unity.services.pushnotifications.android.** { *; }\n" +
            "-keep interface com.unity.services.pushnotifications.android.** { *; }\n";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            string proguardPath = Path.Combine(path, "proguard-unity.txt");
            string content = File.Exists(proguardPath) ? File.ReadAllText(proguardPath) : string.Empty;

            if (!content.Contains(KeepRuleMarker))
            {
                File.WriteAllText(proguardPath, content + KeepRules);
            }
        }
    }
}
#endif
