// Licensed under the MIT License. See LICENSE in the project root for license information.

using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Utilities.Editor.BuildPipeline
{
    public class IOSBuildInfo : BuildInfo
    {
        public override BuildTarget BuildTarget => BuildTarget.iOS;

        public override BuildTargetGroup BuildTargetGroup => BuildTargetGroup.iOS;

        public override void OnPostProcessBuild(BuildReport report)
        {
            base.OnPostProcessBuild(report);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget) { return; }
#if PLATFORM_IOS
            var projectPath = FindXcodeProject(report.summary.outputPath);

            if (string.IsNullOrEmpty(projectPath))
            {
                UnityEngine.Debug.LogWarning($"No Xcode project found in {report.summary.outputPath}, skipping the Xcode project settings.");
                return;
            }

            var pbxProject = new UnityEditor.iOS.Xcode.PBXProject();
            pbxProject.ReadFromFile(projectPath);
#if UNITY_2019_3_OR_NEWER
            var mainTargetGuid = pbxProject.GetUnityMainTargetGuid();
#else
            var targetName = PBXProject.GetUnityTargetName();
            var mainTargetGuid = pbxProject.TargetGuidByName(targetName);
#endif // UNITY_2019_3_OR_NEWER
            // https://discussions.unity.com/t/2019-3-validation-on-upload-to-store-gives-unityframework-framework-contains-disallowed-file/759612/27
            pbxProject.SetBuildProperty(pbxProject.GetUnityFrameworkTargetGuid(), "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "NO");
            pbxProject.SetBuildProperty(mainTargetGuid, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
#if !UNITY_2022_1_OR_NEWER
            // https://discussions.unity.com/t/bitcode-bundle-could-not-be-generated-issue/792591/4
            pbxProject.SetBuildProperty(mainTargetGuid, "ENABLE_BITCODE", "NO");
            pbxProject.WriteToFile(projectPath);
            var projectInString = System.IO.File.ReadAllText(projectPath);
            projectInString = projectInString.Replace("ENABLE_BITCODE = YES;", "ENABLE_BITCODE = NO;");
            System.IO.File.WriteAllText(projectPath, projectInString);
#else
            pbxProject.WriteToFile(projectPath);
#endif // !UNITY_2022_1_OR_NEWER
#endif // PLATFORM_IOS
        }

        /// <summary>
        /// The project.pbxproj of the Xcode project a build wrote. Unity 7000 names the project after the product
        /// instead of Unity-iPhone, so the one project in the output folder is used when Unity-iPhone is not there.
        /// </summary>
        private static string FindXcodeProject(string outputPath)
        {
            var legacyPath = System.IO.Path.Combine(outputPath, "Unity-iPhone.xcodeproj", "project.pbxproj");

            if (System.IO.File.Exists(legacyPath)) { return legacyPath; }
            if (!System.IO.Directory.Exists(outputPath)) { return null; }

            foreach (var xcodeProject in System.IO.Directory.GetDirectories(outputPath, "*.xcodeproj"))
            {
                // CocoaPods writes Pods.xcodeproj next to the Unity project
                if (System.IO.Path.GetFileName(xcodeProject) == "Pods.xcodeproj") { continue; }

                var projectPath = System.IO.Path.Combine(xcodeProject, "project.pbxproj");

                if (System.IO.File.Exists(projectPath)) { return projectPath; }
            }

            return null;
        }
    }
}
