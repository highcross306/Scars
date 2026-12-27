using System;
using Scars.Clues;
using UnityEngine;

namespace Scars.Data
{
    // 같은 조작을 두 방식으로 만든다 (사운드 R2 가이드: 일괄형과 분리형 중 하나만 연결)
    // Split = 플레이어가 입력마다 직접 움직인다 (서랍 세 번 당기기, 줄 직접 끌고 놓기)
    // Batch = 한 번 누르면 자동으로 진행되는 연출 (서랍 3단 자동 이동, 줄 자동 당김)
    public enum StepStyle { Split, Batch }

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
        [Tooltip("켜면 도구 반응 직후(판별 전)에 감식 결과 그림을 보인다 (예: 시약을 뿌리면 지문이 드러남)")]
        public bool overlayBeforeJudgment;
        [Tooltip("켜면 조작 순서를 먼저 하고 도구 카드를 나중에 쓴다 (예: 유리 조각을 들고 → 시약, 바닥을 쓸고 → 줄 카드 대조)")]
        public bool itemAfterSteps;

        [Header("조작 방식·소리 (사운드 R2 가이드, id는 Audio/SoundIds)")]
        [Tooltip("조작 순서 단계마다 마칠 때 나는 소리 (steps와 같은 순서). 비우면 없음")]
        public string[] stepSoundIds = new string[0];
        [Tooltip("끌기·다이얼 단계를 잡기 시작할 때 나는 소리 (steps와 같은 순서). 예: 다이얼 돌림, 줄 긁힘, 솔질")]
        public string[] stepStartSoundIds = new string[0];
        [Tooltip("일괄형·분리형을 고를 수 있는 단계 id (예: drawer-open, drag-inward). 비우면 없음")]
        public string styledStepId;
        [Tooltip("styledStepId 단계의 방식. Split = 직접 조작, Batch = 한 번 누르면 자동 연출")]
        public StepStyle stepStyle;
        [Tooltip("일괄형: 한 번 누르면 나는 연출 소리와 연출 길이(초)")]
        public string batchSoundId;
        public float batchSeconds = 1f;
        [Tooltip("일괄형 버튼 글자 (비우면 단계 글자)")]
        public string batchLabel;
        [Tooltip("분리형 버튼 단계: 누를 때마다 나는 소리. 이 수만큼 눌러야 단계가 끝난다 (예: 서랍 1·2·3단). 끌기 단계는 비운다")]
        public string[] splitSoundIds = new string[0];
        [Tooltip("도구 카드가 맞았을 때 (예: 시약 분사)")]
        public string itemSoundId;
        [Tooltip("overlayBeforeJudgment로 결과 그림이 처음 드러날 때 (예: 지문)")]
        public string revealSoundId;
        [Tooltip("진행과 상관없는 확인 동작 버튼 (예: 피아노 줄 튕기기). 비우면 없음")]
        public string extraActionLabel;
        public string extraActionSoundId;
        [TextArea] public string extraActionMessage;
        [Tooltip("관찰·정밀 감식 화면이 열린 동안 더하는 근접 환경음 (예: 벽난로)")]
        public string nearAmbienceId;

        // 카드를 하나도 주지 않는 관찰 전용 대상 (예: 벽난로). 발견 수에 넣지 않는다
        public bool IsObservationOnly => string.IsNullOrEmpty(grantClueId) && !HasUpgrade;

        // 조작 단계 i를 마칠 때 나는 소리. 없으면 null
        public string StepSoundId(int i) { return At(stepSoundIds, i); }

        // 조작 단계 i를 잡기 시작할 때 나는 소리. 없으면 null
        public string StepStartSoundId(int i) { return At(stepStartSoundIds, i); }

        // 이 단계가 일괄형으로 진행된다
        public bool IsBatchStep(string stepId)
        {
            return stepStyle == StepStyle.Batch && !string.IsNullOrEmpty(styledStepId) && stepId == styledStepId;
        }

        // 이 단계가 여러 번 눌러 진행하는 분리형 버튼이면 누를 횟수, 아니면 1
        public int SplitPresses(string stepId)
        {
            if (stepStyle != StepStyle.Split || string.IsNullOrEmpty(styledStepId) || stepId != styledStepId) return 1;
            return splitSoundIds != null && splitSoundIds.Length > 1 ? splitSoundIds.Length : 1;
        }

        static string At(string[] list, int i)
        {
            return list != null && i >= 0 && i < list.Length && !string.IsNullOrEmpty(list[i]) ? list[i] : null;
        }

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
