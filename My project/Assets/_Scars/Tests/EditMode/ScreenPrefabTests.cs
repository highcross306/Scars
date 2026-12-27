using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    // 프리팹으로 옮긴 화면(5단계): View 컴포넌트의 [SerializeField] 칸이 모두 이어져 있어야 한다
    // (프리팹을 고치다 칸이 끊기면 실행 중 NullReference 대신 여기서 잡힌다)
    public class ScreenPrefabTests
    {
        [TestCase("Assets/_Scars/Prefabs/UI/NotebookView.prefab", typeof(Scars.UI.NotebookView))]
        public void ScreenPrefab_AllSlotsConnected(string path, System.Type viewType)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            var view = prefab.GetComponent(viewType);
            Assert.IsNotNull(view, viewType.Name + " 컴포넌트가 프리팹 뿌리에 있어야 한다");
            foreach (var field in viewType.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (field.GetCustomAttribute<SerializeField>() == null) continue;
                if (!typeof(Object).IsAssignableFrom(field.FieldType)) continue;
                Assert.IsTrue((Object)field.GetValue(view) != null, "빈 칸: " + field.Name);
            }
        }

        [TestCase("Assets/_Scars/Scenes/Corridor.unity")]
        [TestCase("Assets/_Scars/Scenes/Office.unity")]
        [TestCase("Assets/_Scars/Scenes/Study.unity")]
        public void Scene_UsesNotebookPrefab(string scenePath)
        {
            // 씬 파일에 자리 표시 대신 프리팹 인스턴스가 들어 있다
            var prefabGuid = AssetDatabase.AssetPathToGUID("Assets/_Scars/Prefabs/UI/NotebookView.prefab");
            var text = System.IO.File.ReadAllText(scenePath);
            StringAssert.Contains("m_SourcePrefab: {fileID: 100100000, guid: " + prefabGuid, text);
            var scriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Scars/Scripts/UI/NotebookView.cs");
            // 프리팹 인스턴스의 요약 항목(stripped)만 스크립트를 가리켜야 한다
            foreach (var doc in text.Split(new[] { "\n--- " }, System.StringSplitOptions.None))
            {
                if (!doc.Contains("guid: " + scriptGuid)) continue;
                var header = doc.Substring(0, doc.IndexOf('\n'));
                StringAssert.Contains("stripped", header, "씬에 프리팹 밖 NotebookView가 남아 있다");
            }
        }
    }
}
