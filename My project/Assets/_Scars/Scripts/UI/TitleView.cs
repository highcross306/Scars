using Scars.Core;
using UnityEngine;

namespace Scars.UI
{
    // 시작 장면 (Title 씬). 시작 화면은 보이지 않고, 누를 것 없이 바로 게임을 시작한다
    // Title 씬은 GameManager·AudioManager를 처음 만드는 자리라서 씬 자체는 남겨 두고 첫 씬으로 둔다
    // 화면은 처음부터 검게 두고(ScreenFader.CutToBlack), 첫 장소의 대사·배경이 나오면 밝아진다
    public class TitleView : MonoBehaviour
    {
        void Awake()
        {
            ScreenFader.CutToBlack();
            // 씬에 놓인 시작 화면(배경·플레이 버튼)은 보이지 않게 한다
            // 이 오브젝트가 Canvas 안에 있으므로 Canvas 오브젝트는 끄지 않고 그리기만 끈다 (끄면 Start가 돌지 않는다)
            foreach (var canvas in GetComponentsInParent<Canvas>(true)) canvas.enabled = false;
            foreach (Transform child in transform) child.gameObject.SetActive(false);
        }

        void Start()
        {
            if (GameManager.Instance != null) GameManager.Instance.NewGame();
        }

        // 씬의 플레이 버튼에 연결돼 있던 함수. 버튼은 보이지 않지만 연결이 깨지지 않도록 남긴다
        public void OnPlay()
        {
            if (GameManager.Instance != null) GameManager.Instance.NewGame();
        }
    }
}
