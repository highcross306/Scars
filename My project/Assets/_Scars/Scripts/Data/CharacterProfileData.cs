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
        [SerializeField] string displayName;
        public string DisplayName { get => displayName; internal set => displayName = value; }
        [SerializeField] string role;
        public string Role { get => role; internal set => role = value; }
        [Tooltip("대화창 초상화. 비우면 이름만 나온다")]
        [SerializeField] Sprite portrait;
        public Sprite Portrait { get => portrait; internal set => portrait = value; }
        [Tooltip("대화창 초상화 크기 배율. 그림마다 인물이 그려진 크기가 달라서, 머리 크기가 아서와 비슷해지도록 맞춘다 (1 = 아서)")]
        [SerializeField] float portraitScale = 1f;
        public float PortraitScale { get => portraitScale; internal set => portraitScale = value; }
        [Tooltip("대화창 초상화 위치 보정(px). 머리 위치가 아서와 비슷해지도록 맞춘다. 아랫부분은 대사 상자 뒤에 가려져야 한다")]
        [SerializeField] Vector2 portraitOffset;
        public Vector2 PortraitOffset { get => portraitOffset; internal set => portraitOffset = value; }
        [Tooltip("얼굴 클로즈업 (인물 일지 목록의 작은 사진). 비우면 초상화를 쓴다")]
        [SerializeField] Sprite face;
        public Sprite Face { get => face; internal set => face = value; }
        [SerializeField] [TextArea] string identity;
        public string Identity { get => identity; internal set => identity = value; }
        [SerializeField] [TextArea] string impression;
        public string Impression { get => impression; internal set => impression = value; }
        [SerializeField] List<ProfileMemo> memos = new List<ProfileMemo>();
        public IReadOnlyList<ProfileMemo> Memos { get => memos; internal set => memos = DataCopy.ToList(value); }
    }

    // 조건이 비어 있으면 처음부터 보인다 (조사 중 갱신 여부는 미결이라 조건으로 열 수 있게만 둠)
    [Serializable]
    public class ProfileMemo
    {
        [SerializeField] [TextArea] string text;
        public string Text { get => text; internal set => text = value; }
        [SerializeField] Condition condition = new Condition();
        public Condition Condition { get => condition; internal set => condition = value; }
    }
}
