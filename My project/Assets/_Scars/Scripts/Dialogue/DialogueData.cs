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
        public string startNodeId;
        [Tooltip("이 대화가 나오는 동안 깔리는 배경 그림 (예: 복도 대사 → 복도). 비우면 배경 없음 (그 장소 화면 그대로)")]
        public Sprite background;
        public List<DialogueNode> nodes = new List<DialogueNode>();
    }

    [Serializable]
    public class DialogueNode
    {
        public string id;
        [Tooltip("CharacterProfileData id. 비우면 내레이션·독백")]
        public string speakerId;
        [TextArea] public string text;
        [Tooltip("이 대사부터 배경을 바꿀 때만 넣는다. 비우면 대화의 배경")]
        public Sprite background;
        public GameEffect onEnter = new GameEffect();
        [Tooltip("이 대사가 보일 때 나는 효과음 id (Audio/SoundIds, 예: sfx-sting-reveal). 비우면 넘김음만")]
        public string soundId;
        [Tooltip("선택지가 없을 때 다음 대사")]
        public string nextId;
        [Tooltip("선택지가 없을 때, 조건을 만족하는 첫 갈래의 대사로 간다 (예: 제출한 가설·편지 상태별 심문). 아무것도 맞지 않으면 nextId")]
        public List<DialogueBranch> branches = new List<DialogueBranch>();
        public List<DialogueChoice> choices = new List<DialogueChoice>();
        [Tooltip("보이지 않는 갈림길·전환 노드: 들어오면 onEnter만 반영하고 바로 다음으로 간다 (보이는 선택지가 있으면 멈춘다)")]
        public bool passThrough;
    }

    [Serializable]
    public class DialogueBranch
    {
        public Condition condition = new Condition();
        public string nextId;
    }

    [Serializable]
    public class DialogueChoice
    {
        [TextArea] public string text;
        [Tooltip("이 조건을 만족해야 선택지가 보인다 (예: 진실 가설일 때만)")]
        public Condition condition = new Condition();
        [Tooltip("증거 제시 선택지면 내야 하는 카드")]
        public string[] presentClueIds = new string[0];
        public GameEffect effect = new GameEffect();
        public string nextId;
    }
}
