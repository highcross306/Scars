using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Scars.Audio;
using Scars.Data;
using Scars.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Scars.Tests
{
    // 소리 목록(Resources/Audio/sound-library)과 데이터가 쓰는 소리 id가 서로 맞는지
    public class SoundLibraryTests
    {
        static SoundLibrary Library()
        {
            var library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            Assert.IsNotNull(library, "Resources/" + SoundLibrary.ResourcePath + " 없음");
            return library;
        }

        static IEnumerable<string> AllSoundIds()
        {
            foreach (var field in typeof(SoundIds).GetFields(BindingFlags.Public | BindingFlags.Static))
                if (field.IsLiteral && field.FieldType == typeof(string)) yield return (string)field.GetRawConstantValue();
        }

        static void AssertKnown(SoundLibrary library, string id, string where)
        {
            if (string.IsNullOrEmpty(id)) return;
            var entry = library.Find(id);
            Assert.IsNotNull(entry, where + ": 목록에 없는 소리 " + id);
            Assert.IsNotNull(entry.Clip, where + ": 파일이 연결되지 않은 소리 " + id);
        }

        [Test]
        public void EverySoundId_HasClip()
        {
            var library = Library();
            int count = 0;
            foreach (var id in AllSoundIds())
            {
                AssertKnown(library, id, "SoundIds");
                count++;
            }
            Assert.AreEqual(48, count, "R2 파일 48개");
            Assert.AreEqual(48, library.Entries.Count);
        }

        // manifest.csv의 loop = 1 (일곱 개)
        [Test]
        public void LoopFlags_MatchManifest()
        {
            var loops = new HashSet<string>
            {
                SoundIds.BgmDeduction, SoundIds.BgmExplore, SoundIds.AmbCorridor, SoundIds.AmbFireplace,
                SoundIds.AmbStudyRoom, SoundIds.AmbWindowRain, SoundIds.TimeoutTick,
            };
            foreach (var entry in Library().Entries)
                Assert.AreEqual(loops.Contains(entry.Id), entry.Loop, entry.Id);
        }

        [Test]
        public void DataSoundIds_AreInLibrary()
        {
            var library = Library();
            foreach (var phase in LoadAll<PhaseData>())
            {
                AssertKnown(library, phase.BgmId, phase.name);
                AssertKnown(library, phase.AmbienceId, phase.name);
                AssertKnown(library, phase.EnterSoundId, phase.name);
                AssertKnown(library, phase.StartDialogueSoundId, phase.name);
            }
            foreach (var target in LoadAll<InspectableData>())
            {
                foreach (var id in target.StepSoundIds) AssertKnown(library, id, target.name);
                foreach (var id in target.StepStartSoundIds) AssertKnown(library, id, target.name);
                foreach (var id in target.SplitSoundIds) AssertKnown(library, id, target.name);
                AssertKnown(library, target.BatchSoundId, target.name);
                AssertKnown(library, target.ItemSoundId, target.name);
                AssertKnown(library, target.RevealSoundId, target.name);
                AssertKnown(library, target.ExtraActionSoundId, target.name);
                AssertKnown(library, target.NearAmbienceId, target.name);
            }
            foreach (var dialogue in LoadAll<DialogueData>())
                foreach (var node in dialogue.Nodes)
                    AssertKnown(library, node.SoundId, dialogue.name + "/" + node.Id);
        }

        static IEnumerable<T> LoadAll<T>() where T : Object
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Scars/Data" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) yield return asset;
            }
        }
    }
}
