using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Scars.Editor
{
    // WebGL 빌드가 끝나면 자동으로 WebBuildPacker를 돌린다 (시작 페이지: Assets/WebGLTemplates/Scars)
    public class WebBuildPackager : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.WebGL) return;
            try
            {
                if (WebBuildPacker.Pack(report.summary.outputPath)) Debug.Log("[WebBuildPackager] 웹 빌드를 나누어 압축했다: " + report.summary.outputPath);
            }
            catch (System.Exception e)
            {
                throw new BuildFailedException(e);
            }
        }
    }
}
