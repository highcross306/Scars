using UnityEngine;

namespace Scars.Data
{
    public enum ClueKind { Clue, Item }

    // 사건 일지에 들어가는 카드. 업그레이드된 카드도 별도 카드로 만든다
    [CreateAssetMenu(menuName = "Scars/Clue Card")]
    public class ClueCardData : DataAsset
    {
        [SerializeField] ClueKind kind;
        public ClueKind Kind { get => kind; internal set => kind = value; }
        [SerializeField] string title;
        public string Title { get => title; internal set => title = value; }
        [SerializeField] [TextArea] string description;
        public string Description { get => description; internal set => description = value; }
        [Tooltip("사건 수첩·단서 상세에 보이는 원화. 비우면 글자만")]
        [SerializeField] Sprite image;
        public Sprite Image { get => image; internal set => image = value; }
        [Tooltip("그림이 아직 임시 그림이면 켠다. 그림 위에 '임시 이미지'가 작게 붙는다")]
        [SerializeField] bool imageIsTemporary;
        public bool ImageIsTemporary { get => imageIsTemporary; internal set => imageIsTemporary = value; }
    }
}
