using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    // 프리팹으로 옮긴 화면(5단계): 프리팹 안 모든 Scars 컴포넌트의 [SerializeField] 칸이 이어져 있어야 하고,
    // 씬에는 자리 표시가 아니라 프리팹 인스턴스가 들어 있어야 한다
    // (프리팹을 고치다 칸이 끊기면 실행 중 NullReference 대신 여기서 잡힌다)
    public class ScreenPrefabTests
    {
        const string Prefabs = "Assets/_Scars/Prefabs/UI/";
        const string Scenes = "Assets/_Scars/Scenes/";

        [TestCase("NotebookView.prefab", typeof(Scars.UI.NotebookView))]
        [TestCase("CharacterJournalView.prefab", typeof(Scars.UI.CharacterJournalView))]
        [TestCase("PauseMenuView.prefab", typeof(Scars.UI.PauseMenuView))]
        [TestCase("StudyExplore.prefab", typeof(Scars.UI.Study.StudyExploreView))]
        [TestCase("PrecisionInspection.prefab", typeof(Scars.UI.Study.PrecisionInspectionView))]
        public void ScreenPrefab_AllSlotsConnected(string file, System.Type viewType)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + file);
            Assert.IsNotNull(prefab, file);
            Assert.IsNotNull(prefab.GetComponentInChildren(viewType, true), viewType.Name + " 컴포넌트");
            foreach (var component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.IsNotNull(component, file + ": 스크립트가 빠진 컴포넌트");
                var type = component.GetType();
                if (type.Namespace == null || !type.Namespace.StartsWith("Scars")) continue;
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
                {
                    if (field.GetCustomAttribute<SerializeField>() == null) continue;
                    if (!typeof(Object).IsAssignableFrom(field.FieldType)) continue;
                    Assert.IsTrue((Object)field.GetValue(component) != null,
                        $"{file}: {component.name}/{type.Name}.{field.Name} 빈 칸");
                }
            }
        }

        [TestCase("Corridor", "NotebookView.prefab", "Scripts/UI/NotebookView.cs")]
        [TestCase("Office", "NotebookView.prefab", "Scripts/UI/NotebookView.cs")]
        [TestCase("Study", "NotebookView.prefab", "Scripts/UI/NotebookView.cs")]
        [TestCase("Corridor", "CharacterJournalView.prefab", "Scripts/UI/CharacterJournalView.cs")]
        [TestCase("Office", "CharacterJournalView.prefab", "Scripts/UI/CharacterJournalView.cs")]
        [TestCase("Study", "CharacterJournalView.prefab", "Scripts/UI/CharacterJournalView.cs")]
        [TestCase("Corridor", "PauseMenuView.prefab", "Scripts/UI/PauseMenuView.cs")]
        [TestCase("Office", "PauseMenuView.prefab", "Scripts/UI/PauseMenuView.cs")]
        [TestCase("Study", "PauseMenuView.prefab", "Scripts/UI/PauseMenuView.cs")]
        [TestCase("Study", "StudyExplore.prefab", "Scripts/UI/Study/StudyExploreView.cs")]
        public void Scene_UsesScreenPrefab(string scene, string prefabFile, string script)
        {
            var prefabGuid = AssetDatabase.AssetPathToGUID(Prefabs + prefabFile);
            Assert.IsNotEmpty(prefabGuid, prefabFile);
            var text = System.IO.File.ReadAllText(Scenes + scene + ".unity");
            StringAssert.Contains("m_SourcePrefab: {fileID: 100100000, guid: " + prefabGuid, text);
            var scriptGuid = AssetDatabase.AssetPathToGUID("Assets/_Scars/" + script);
            Assert.IsNotEmpty(scriptGuid, script);
            // 프리팹 인스턴스의 요약 항목(stripped)만 스크립트를 가리켜야 한다
            foreach (var doc in text.Split(new[] { "\n--- " }, System.StringSplitOptions.None))
            {
                if (!doc.Contains("guid: " + scriptGuid)) continue;
                var header = doc.Substring(0, doc.IndexOf('\n'));
                StringAssert.Contains("stripped", header, $"{scene}: 프리팹 밖 {prefabFile} 화면이 남아 있다");
            }
        }
    }
}
