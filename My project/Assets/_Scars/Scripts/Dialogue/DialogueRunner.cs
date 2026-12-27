using System;
using System.Collections.Generic;
using Scars.Core;
using UnityEngine;

namespace Scars.Dialogue
{
    // 대화·심문 한 묶음을 진행한다. 대사에 들어가면 onEnter, 선택하면 effect를 GameState에 반영하고,
    // effect에 endingId가 있으면 EndingReached를 알리고 끝난다
    public class DialogueRunner
    {
        static readonly DialogueChoice[] NoChoices = new DialogueChoice[0];

        // 노드 id → 노드. Start 때 한 번 만든다 (같은 id가 여럿이면 앞의 것)
        readonly Dictionary<string, DialogueNode> _nodes = new Dictionary<string, DialogueNode>();
        GameState _state;

        public event Action<string> EndingReached;

        public DialogueNode Current { get; private set; }

        // effect.nextDialogueId로 끝났으면 그 대화 묶음 id. GameFlow가 이어서 시작한다
        public string NextDialogueId { get; private set; }

        public bool IsFinished => Current == null;

        // 지금 대사에 보이는 선택지가 있다 (있으면 Advance 대신 고른다)
        public bool HasChoices => Current != null && HasAvailableChoice();

        // 증거 제시 선택지: Choose로는 못 고르고 Present(카드)로만 진행한다
        public static bool IsEvidenceChoice(DialogueChoice choice) { return choice != null && NeedsClues(choice); }

        // 진행 중인 대화 묶음 (배경 그림 등)
        public DialogueData Data { get; private set; }

        // 지금 대사의 배경: 대화의 그림으로 시작하고, 배경을 따로 정한 대사를 지나면 그 뒤로는 그 그림. 대화가 끝났으면 null
        public Sprite CurrentBackground => Current != null ? _background : null;

        Sprite _background;

        public void Start(DialogueData dialogue, GameState state) { Start(dialogue, state, null); }

        // startNodeId를 주면 그 대사부터 (예: 판별 답에 따른 반응 대사). 비우면 대화의 startNodeId
        public void Start(DialogueData dialogue, GameState state, string startNodeId)
        {
            _state = state;
            Data = dialogue;
            _background = dialogue != null ? dialogue.Background : null;
            Current = null;
            NextDialogueId = null;
            _nodes.Clear();
            if (dialogue == null || state == null) return;
            if (dialogue.Nodes != null)
                foreach (var node in dialogue.Nodes)
                    if (node != null && !string.IsNullOrEmpty(node.Id) && !_nodes.ContainsKey(node.Id))
                        _nodes.Add(node.Id, node);
            Enter(string.IsNullOrEmpty(startNodeId) ? dialogue.StartNodeId : startNodeId);
        }

        // 조건을 만족하는 선택지만
        public IReadOnlyList<DialogueChoice> AvailableChoices()
        {
            if (Current == null || Current.Choices == null) return NoChoices;
            var available = new List<DialogueChoice>(Current.Choices.Count);
            foreach (var choice in Current.Choices)
                if (IsAvailable(choice)) available.Add(choice);
            return available;
        }

        // 고를 선택지가 없을 때만 넘어간다: 조건이 맞는 첫 갈래, 없으면 nextId. 다음 대사가 없으면 대화가 끝난다
        public bool Advance()
        {
            if (Current == null || HasAvailableChoice()) return false;
            Enter(NextOf(Current));
            return true;
        }

        string NextOf(DialogueNode node)
        {
            if (node.Branches != null)
                foreach (var branch in node.Branches)
                    if (branch != null && (branch.Condition == null || branch.Condition.IsMet(_state))) return branch.NextId;
            return node.NextId;
        }

        // index는 AvailableChoices() 기준. 증거 제시 선택지는 Present로만 고른다
        public bool Choose(int index)
        {
            var choice = AvailableAt(index);
            if (choice == null || NeedsClues(choice)) return false;
            Take(choice);
            return true;
        }

        // 증거 제시. 낸 카드 묶음(순서 무관)이 선택지의 presentClueIds와 같고 모두 가지고 있으면 그 선택지로 진행(true).
        // 맞지 않으면 아무것도 바뀌지 않는다(false)
        public bool Present(IEnumerable<string> clueIds)
        {
            if (Current == null || clueIds == null || Current.Choices == null) return false;
            var given = new HashSet<string>();
            foreach (var id in clueIds)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (!_state.Clues.Has(id)) return false;
                given.Add(id);
            }
            if (given.Count == 0) return false;

            foreach (var choice in Current.Choices)
            {
                if (!IsAvailable(choice) || !NeedsClues(choice) || !SameClues(given, choice.PresentClueIds)) continue;
                Take(choice);
                return true;
            }
            return false;
        }

        bool IsAvailable(DialogueChoice choice)
        {
            return choice != null && (choice.Condition == null || choice.Condition.IsMet(_state));
        }

        bool HasAvailableChoice()
        {
            if (Current.Choices == null) return false;
            foreach (var choice in Current.Choices)
                if (IsAvailable(choice)) return true;
            return false;
        }

        // AvailableChoices()[index]와 같은 선택지를 리스트를 만들지 않고 찾는다. 범위 밖이면 null
        DialogueChoice AvailableAt(int index)
        {
            if (Current == null || Current.Choices == null || index < 0) return null;
            foreach (var choice in Current.Choices)
            {
                if (!IsAvailable(choice)) continue;
                if (index == 0) return choice;
                index--;
            }
            return null;
        }

        static bool NeedsClues(DialogueChoice choice)
        {
            if (choice.PresentClueIds == null) return false;
            foreach (var id in choice.PresentClueIds)
                if (!string.IsNullOrEmpty(id)) return true;
            return false;
        }

        // 빈 칸은 무시하고, 겹치는 id는 하나로 본다 (HashSet.SetEquals와 같은 결과). 제시 카드는 몇 장뿐이라 새 집합을 만들지 않는다
        static bool SameClues(HashSet<string> given, IReadOnlyList<string> required)
        {
            int distinct = 0;
            for (int i = 0; i < required.Count; i++)
            {
                var id = required[i];
                if (string.IsNullOrEmpty(id) || SeenBefore(required, id, i)) continue;
                if (!given.Contains(id)) return false;
                distinct++;
            }
            return distinct == given.Count;
        }

        static bool SeenBefore(IReadOnlyList<string> list, string id, int end)
        {
            for (int j = 0; j < end; j++)
                if (list[j] == id) return true;
            return false;
        }

        void Take(DialogueChoice choice)
        {
            if (ApplyAndCheckEnding(choice.Effect)) return;
            Enter(choice.NextId);
        }

        // 없는 id면 대화가 끝난다. passThrough 노드(갈림길·전환 표시)는 고를 선택지가 없으면 바로 지나간다
        void Enter(string nodeId)
        {
            for (int guard = 0; guard < 64; guard++)
            {
                Current = null;
                if (!string.IsNullOrEmpty(nodeId) && _nodes.TryGetValue(nodeId, out var found)) Current = found;
                if (Current == null) return;
                if (Current.Background != null) _background = Current.Background;
                if (ApplyAndCheckEnding(Current.OnEnter)) return;
                if (!Current.PassThrough || HasAvailableChoice()) return;
                nodeId = NextOf(Current);
            }
            Current = null; // passThrough 노드끼리 도는 잘못된 데이터
        }

        bool ApplyAndCheckEnding(GameEffect effect)
        {
            if (effect == null) return false;
            effect.Apply(_state);
            if (effect.HasEnding)
            {
                Current = null;
                EndingReached?.Invoke(effect.EndingId);
                return true;
            }
            if (!effect.HasNextDialogue) return false;
            Current = null;
            NextDialogueId = effect.NextDialogueId;
            return true;
        }
    }
}
