using System;
using System.Collections.Generic;
using Scars.Core;
using UnityEngine;

namespace Scars.Data
{
    // 인물 일지 한 명. 프로필 카드로 인벤토리에 지급되고, 가설의 행위자 카드와 연결된다
    [CreateAssetMenu(menuName = "Scars/Character Profile")]
    public class CharacterProfileData : DataAsset
    {
        public string displayName;
        public string role;
        [Tooltip("대화창 초상화. 비우면 이름만 나온다")]
        public Sprite portrait;
        [Tooltip("대화창 초상화 크기 배율. 그림마다 인물이 그려진 크기가 달라서, 머리 크기가 아서와 비슷해지도록 맞춘다 (1 = 아서)")]
        public float portraitScale = 1f;
        [Tooltip("대화창 초상화 위치 보정(px). 머리 위치가 아서와 비슷해지도록 맞춘다. 아랫부분은 대사 상자 뒤에 가려져야 한다")]
        public Vector2 portraitOffset;
        [Tooltip("얼굴 클로즈업 (인물 일지 목록의 작은 사진). 비우면 초상화를 쓴다")]
        public Sprite face;
        [TextArea] public string identity;
        [TextArea] public string impression;
        public List<ProfileMemo> memos = new List<ProfileMemo>();
    }

    // 조건이 비어 있으면 처음부터 보인다 (조사 중 갱신 여부는 미결이라 조건으로 열 수 있게만 둠)
    [Serializable]
    public class ProfileMemo
    {
        [TextArea] public string text;
        public Condition condition = new Condition();
    }
}
