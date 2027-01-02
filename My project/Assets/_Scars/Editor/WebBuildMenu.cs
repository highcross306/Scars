using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Scars.Editor
{
    // 웹 빌드 한 번에 하기: 메뉴 [Scars > 웹 빌드], 또는 명령줄 -executeMethod Scars.Editor.WebBuildMenu.BuildFromCommandLine -scarsOutput <폴더>
    public static class WebBuildMenu
    {
        [MenuItem("Scars/웹 빌드")]
        static void BuildFromMenu()
        {
            string output = EditorUtility.SaveFolderPanel("웹 빌드를 저장할 폴더", "", "");
            if (string.IsNullOrEmpty(output)) return;
            Build(output);
            EditorUtility.RevealInFinder(Path.Combine(output, "index.html"));
        }

        public static void BuildFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-scarsOutput");
            if (i < 0 || i + 1 >= args.Length) throw new BuildFailedException("-scarsOutput <폴더>가 필요하다");
            Build(args[i + 1]);
        }

        static void Build(string output)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("웹 빌드 실패: " + report.summary.result + " (오류 " + report.summary.totalErrors + "개)");
            Debug.Log("[WebBuildMenu] 웹 빌드 완료: " + output);
        }
    }
}
