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

        static Rect Layout(SerializedProperty p)
        {
            float cx = p.FindPropertyRelative("centerX").floatValue, cy = p.FindPropertyRelative("centerY").floatValue;
            float w = p.FindPropertyRelative("width").floatValue, h = p.FindPropertyRelative("height").floatValue;
            return new Rect(cx - w / 2f, cy - h / 2f, w, h);
        }

        [Test]
        public void StudyDoor_DoesNotOverlapAnySpot()
        {
            var view = Load("StudyExplore").GetComponentInChildren<StudyExploreView>(true);
            var so = new SerializedObject(view);
            var door = Layout(so.FindProperty("door"));
            var spots = so.FindProperty("spots");
            for (int i = 0; i < spots.arraySize; i++)
            {
                var spot = spots.GetArrayElementAtIndex(i);
                var name = spot.FindPropertyRelative("inspectable").objectReferenceValue.name;
                Assert.IsFalse(door.Overlaps(Layout(spot)), "서재 나가기 영역이 " + name + "과 겹친다");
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
