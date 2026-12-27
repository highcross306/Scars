using System;
using System.Collections.Generic;
using Scars.Core;
using Scars.Data;
using UnityEngine;

namespace Scars.Dialogue
{
    // 대화·심문 한 묶음. 플레이어 이름은 정하지 않았다 (호칭은 "탐정")
    [CreateAssetMenu(menuName = "Scars/Dialogue")]
    public class DialogueData : DataAsset
    {
        [SerializeField] string startNodeId;
        public string StartNodeId { get => startNodeId; internal set => startNodeId = value; }
        [Tooltip("이 대화가 나오는 동안 깔리는 배경 그림 (예: 복도 대사 → 복도). 비우면 배경 없음 (그 장소 화면 그대로)")]
        [SerializeField] Sprite background;
        public Sprite Background { get => background; internal set => background = value; }
        [SerializeField] List<DialogueNode> nodes = new List<DialogueNode>();
        public IReadOnlyList<DialogueNode> Nodes { get => nodes; internal set => nodes = DataCopy.ToList(value); }
        internal void AddNodes(params DialogueNode[] added) { nodes.AddRange(added); }
    }

    [Serializable]
    public class DialogueNode
    {
        [SerializeField] string id;
        public string Id { get => id; internal set => id = value; }
        [Tooltip("CharacterProfileData id. 비우면 내레이션·독백")]
        [SerializeField] string speakerId;
        public string SpeakerId { get => speakerId; internal set => speakerId = value; }
        [SerializeField] [TextArea] string text;
        public string Text { get => text; internal set => text = value; }
        [Tooltip("이 대사부터 배경을 바꿀 때만 넣는다. 비우면 대화의 배경")]
        [SerializeField] Sprite background;
        public Sprite Background { get => background; internal set => background = value; }
        [SerializeField] GameEffect onEnter = new GameEffect();
        public GameEffect OnEnter { get => onEnter; internal set => onEnter = value; }
        [Tooltip("이 대사가 보일 때 나는 효과음 id (Audio/SoundIds, 예: sfx-sting-reveal). 비우면 넘김음만")]
        [SerializeField] string soundId;
        public string SoundId { get => soundId; internal set => soundId = value; }
        [Tooltip("선택지가 없을 때 다음 대사")]
        [SerializeField] string nextId;
        public string NextId { get => nextId; internal set => nextId = value; }
        [Tooltip("선택지가 없을 때, 조건을 만족하는 첫 갈래의 대사로 간다 (예: 제출한 가설·편지 상태별 심문). 아무것도 맞지 않으면 nextId")]
        [SerializeField] List<DialogueBranch> branches = new List<DialogueBranch>();
        public IReadOnlyList<DialogueBranch> Branches { get => branches; internal set => branches = DataCopy.ToList(value); }
        internal void AddBranch(DialogueBranch branch) { branches.Add(branch); }
        [SerializeField] List<DialogueChoice> choices = new List<DialogueChoice>();
        public IReadOnlyList<DialogueChoice> Choices { get => choices; internal set => choices = DataCopy.ToList(value); }
        internal void AddChoices(params DialogueChoice[] added) { choices.AddRange(added); }
        [Tooltip("보이지 않는 갈림길·전환 노드: 들어오면 onEnter만 반영하고 바로 다음으로 간다 (보이는 선택지가 있으면 멈춘다)")]
        [SerializeField] bool passThrough;
        public bool PassThrough { get => passThrough; internal set => passThrough = value; }
    }

    [Serializable]
    public class DialogueBranch
    {
        [SerializeField] Condition condition = new Condition();
        public Condition Condition { get => condition; internal set => condition = value; }
        [SerializeField] string nextId;
        public string NextId { get => nextId; internal set => nextId = value; }
    }

    [Serializable]
    public class DialogueChoice
    {
        [SerializeField] [TextArea] string text;
        public string Text { get => text; internal set => text = value; }
        [Tooltip("이 조건을 만족해야 선택지가 보인다 (예: 진실 가설일 때만)")]
        [SerializeField] Condition condition = new Condition();
        public Condition Condition { get => condition; internal set => condition = value; }
        [Tooltip("증거 제시 선택지면 내야 하는 카드")]
        [SerializeField] string[] presentClueIds = new string[0];
        public IReadOnlyList<string> PresentClueIds { get => presentClueIds; internal set => presentClueIds = DataCopy.ToArray(value); }
        [SerializeField] GameEffect effect = new GameEffect();
        public GameEffect Effect { get => effect; internal set => effect = value; }
        [SerializeField] string nextId;
        public string NextId { get => nextId; internal set => nextId = value; }
    }
}
