using System;
using Scars.Clues;
using UnityEngine;

namespace Scars.Data
{
    // 조사 대상 하나. 획득 단계(클릭)에서 기본 카드, 인터랙션 및 심층 검식(도구 → 조작 순서 → 판별)에서 업그레이드 카드
    [CreateAssetMenu(menuName = "Scars/Inspectable")]
    public class InspectableData : DataAsset
    {
        [Tooltip("획득 단계에서 받는 기본 카드(겉보기 해석). 비우면 기본 카드 없이 심층 검식만 (예: 숨겨진 장치)")]
        public string grantClueId;
        [Tooltip("기본 카드가 없는 대상의 이름·관찰 글 (예: 책상 서랍). 기본 카드가 있으면 카드 글을 쓴다")]
        public string title;
        [TextArea] public string observation;
        [Tooltip("카드 그림이 없을 때(기본 카드가 없는 대상) 관찰·정밀 감식 화면에 보일 그림. 비우면 빈 칸")]
        public Sprite image;
        [Tooltip("위 그림이 임시 그림이면 켠다. 그림 위에 '임시 이미지'가 작게 붙는다")]
        public bool imageIsTemporary;

        [Header("인터랙션 및 심층 검식 (업그레이드 카드를 비우면 없음)")]
        [Tooltip("필요한 도구 카드")]
        public string requiredItemId;
        [Tooltip("필요한 도구 대신 써도 되는 카드. 같은 실물의 다른 기록 상태 (예: 피아노 줄 기본 카드 대신 업그레이드 카드)")]
        public string[] alternativeItemIds = new string[0];
        [Tooltip("확대 화면에서 눌러야 하는 대상, 순서대로. 다른 대상을 눌러도 처음으로 돌아가지 않는다")]
        public string[] steps = new string[0];
        [Tooltip("판별 질문. 판별은 한 번: 심층 진실을 고르면 업그레이드 카드 획득, 겉보기 해석을 고르면 기본 카드 유지. 비우면 조작 순서를 마치는 즉시 업그레이드 카드 획득")]
        public QuizData judgment;
        [Tooltip("업그레이드 카드(심층 진실). 기본 카드를 가졌으면 그 자리에서 바뀌고, 기본 카드가 없으면 새로 획득")]
        public string upgradeClueId;
        [Tooltip("판별 답마다 다른 업그레이드 카드 (서로 배타, 예: 유언장 두 해석). 채우면 upgradeClueId 대신 쓴다. 표에 없는 답은 기본 카드 유지. judgment가 있어야 한다")]
        public JudgmentOutcome[] judgmentOutcomes = new JudgmentOutcome[0];

        [Header("반응 대사")]
        [Tooltip("판별 답·심층 검식 완료 뒤 띄울 대화 묶음 (예: dlg-p3-bottle)")]
        public string reactionDialogueId;
        [Tooltip("판별 없이 심층 검식을 마쳤을 때 시작할 대사 (예: 편지 본문과 공개·은닉 선택). 비우면 없음")]
        public string completeNodeId;

        [Header("정밀 감식 화면")]
        [Tooltip("확대 화면에서 할 일 안내 (예: 시약 카드를 약병 위로 끌어 놓기)")]
        [TextArea] public string instruction;
        [Tooltip("조작 순서 단계마다 버튼 글자 (steps와 같은 순서). 단계 id가 dial로 시작하면 다이얼 회전, drag로 시작하면 방 안쪽으로 끌어 당기기로 대신한다")]
        public string[] stepLabels = new string[0];
        [Tooltip("drag 단계에서 반대 방향(방 바깥쪽)으로 당겼을 때 나오는 경고. 다시 시도할 수 있다")]
        [TextArea] public string stepFailMessage;
        [Tooltip("업그레이드 카드를 얻은 뒤 원화 위에 겹쳐 보이는 감식 결과 (지문, 대조선 등). 비우면 없음")]
        public Sprite resultOverlay;

        // 업그레이드 카드가 하나라도 있다 (심층 검식 대상)
        public bool HasUpgrade => !string.IsNullOrEmpty(upgradeClueId) || HasJudgmentOutcomes;

        public bool HasJudgmentOutcomes
        {
            get
            {
                if (judgmentOutcomes == null) return false;
                foreach (var o in judgmentOutcomes)
                    if (o != null && !string.IsNullOrEmpty(o.answer) && !string.IsNullOrEmpty(o.clueId)) return true;
                return false;
            }
        }

        // 도구로 받는 카드인가 (requiredItemId 또는 alternativeItemIds)
        public bool AcceptsItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            if (itemId == requiredItemId) return true;
            return alternativeItemIds != null && Array.IndexOf(alternativeItemIds, itemId) >= 0;
        }

        // 이 대상의 업그레이드 카드인가 (upgradeClueId 또는 판별 결과 카드)
        public bool IsUpgradeClue(string clueId)
        {
            if (string.IsNullOrEmpty(clueId)) return false;
            if (clueId == upgradeClueId) return true;
            if (judgmentOutcomes != null)
                foreach (var o in judgmentOutcomes)
                    if (o != null && o.clueId == clueId) return true;
            return false;
        }

        // 가진 업그레이드 카드 id. 없으면 null
        public string HeldUpgradeClueId(ClueInventory clues)
        {
            if (clues == null) return null;
            if (clues.Has(upgradeClueId)) return upgradeClueId;
            if (judgmentOutcomes != null)
                foreach (var o in judgmentOutcomes)
                    if (o != null && clues.Has(o.clueId)) return o.clueId;
            return null;
        }

        // 판별 답에 따른 반응 대사. 없으면 null
        public string ReactionNodeFor(string answer)
        {
            if (string.IsNullOrEmpty(answer) || judgmentOutcomes == null) return null;
            foreach (var o in judgmentOutcomes)
                if (o != null && o.answer == answer && !string.IsNullOrEmpty(o.reactionNodeId)) return o.reactionNodeId;
            return null;
        }

        // 판별 답에 해당하는 결과 카드. 없으면 null
        public string OutcomeFor(string answer)
        {
            if (string.IsNullOrEmpty(answer) || judgmentOutcomes == null) return null;
            foreach (var o in judgmentOutcomes)
                if (o != null && o.answer == answer && !string.IsNullOrEmpty(o.clueId)) return o.clueId;
            return null;
        }
    }

    // 판별 답 하나 → 그 답을 골랐을 때 받는 카드 (비우면 기본 카드 유지)와 반응 대사
    [Serializable]
    public class JudgmentOutcome
    {
        public string answer;
        public string clueId;
        public string reactionNodeId;
    }
}
