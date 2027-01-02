using NUnit.Framework;
using Scars.UI.Study;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Scars.Tests
{
    // 화면 배치: 버튼·조사 지점이 서로 겹치지 않는다
    public class StudyLayoutTests
    {
        static GameObject Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Scars/Prefabs/UI/" + name + ".prefab");
        }

        static Vector2[] DoorOutline(SerializedObject view)
        {
            var p = view.FindProperty("doorOutline");
            var outline = new Vector2[p.arraySize];
            for (int i = 0; i < outline.Length; i++) outline[i] = p.GetArrayElementAtIndex(i).vector2Value;
            return outline;
        }

        [Test]
        public void StudyDoor_CoversDoorOnly()
        {
            var outline = DoorOutline(new SerializedObject(Load("StudyExplore").GetComponentInChildren<StudyExploreView>(true)));
            Assert.IsTrue(StudySpot.Contains(outline, new Vector2(9f, 20f)), "문 위쪽");
            Assert.IsTrue(StudySpot.Contains(outline, new Vector2(9f, 70f)), "문 아래쪽");
            Assert.IsFalse(StudySpot.Contains(outline, new Vector2(18f, 40f)), "문 오른쪽 기둥");
            Assert.IsFalse(StudySpot.Contains(outline, new Vector2(9f, 90f)), "문 앞 바닥");
        }

        // 문 안에 있는 단서는 열쇠구멍(피아노 줄)뿐이다. 이 자리는 실행할 때 서재 나가기에서 빠진다
        [Test]
        public void StudyDoor_ContainsOnlyKeyholeSpot()
        {
            var so = new SerializedObject(Load("StudyExplore").GetComponentInChildren<StudyExploreView>(true));
            var outline = DoorOutline(so);
            var spots = so.FindProperty("spots");
            for (int i = 0; i < spots.arraySize; i++)
            {
                var spot = spots.GetArrayElementAtIndex(i);
                var name = spot.FindPropertyRelative("inspectable").objectReferenceValue.name;
                var center = new Vector2(spot.FindPropertyRelative("centerX").floatValue, spot.FindPropertyRelative("centerY").floatValue);
                Assert.AreEqual(name == "inspect-pianowire", StudySpot.Contains(outline, center), name);
            }
        }

        [Test]
        public void ToolCards_ScrollInsideTheirArea_AboveCloseButton()
        {
            var root = Load("PrecisionInspection").transform;
            var frame = root.Find("PrecisionInspectionCanvas/Inspection/Frame");
            var viewport = (RectTransform)frame.Find("ToolScroll");
            var close = (RectTransform)frame.Find("Close");
            var scroll = viewport.GetComponent<ScrollRect>();
            Assert.IsNotNull(viewport.GetComponent<RectMask2D>(), "칸 밖의 카드는 가려진다");
            Assert.AreEqual("ToolTray", scroll.content.name);
            Assert.IsTrue(scroll.vertical);
            Assert.IsFalse(scroll.horizontal);
            Assert.IsNotNull(scroll.content.GetComponent<ContentSizeFitter>());
            Assert.Greater(viewport.anchorMin.y, close.anchorMax.y, "카드 칸이 '현장으로 돌아가기' 위에 있다");
        }
    }
}
