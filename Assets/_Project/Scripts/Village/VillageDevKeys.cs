// 역할: 개발용 키. 마을에서 F5를 누르면 멜 100과 재료 5가지를 10개씩 얻는다(짓기·레벨 올리기·악기 만들기 시험용).
//       F6은 엔딩 장면을 바로 본다(저장은 바꾸지 않는다. 라비 30종을 다 모으지 않고 엔딩 글을 확인하려고).
//       F10은 나래 이야기(별보다 크게)를 한 단계씩 넘긴다(여러 날·밤을 기다리지 않고 언덕·관객·무대 장면을 확인하려고).
//       F8은 편지 이야기(부치지 못한 편지)를 한 장면씩 넘긴다(자고 기다리는 날도 건너뛴다. 끝난 뒤 누르면 처음부터).
//       F7은 목장 합주를 바로 연다(확률·하루 한 번을 건너뛴다. 무작위 이벤트라 기다리지 않고 확인하려고).
// 붙이는 곳: VillageScreen이 에디터와 개발 빌드(Development Build)에서만 스스로 붙인다. 출시 빌드에는 들어가지 않는다.
// 개발용이라 키 변경(Input System 행동)에 넣지 않고 F5를 직접 읽는다.
#if UNITY_EDITOR || DEBUG // DEVELOPMENT_BUILD는 Unity 6.7에서 폐기(UAC0009). DEBUG는 에디터·개발 빌드에서만 켜진다
using BrambleSong.Logic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrambleSong.Village
{
    public sealed class VillageDevKeys : MonoBehaviour
    {
        [SerializeField, Tooltip("F5 한 번에 얻는 멜")] private int coins = 100;
        [SerializeField, Tooltip("F5 한 번에 얻는 재료(종류마다)")] private int materials = 10;

        /// <summary>얻은 뒤 화면 알림을 띄우는 곳(VillageScreen이 넣는다).</summary>
        public System.Action<string> Toast;
        /// <summary>F10으로 이야기가 바뀐 뒤 마을 그림을 다시 맞추는 곳(VillageScreen이 넣는다).</summary>
        public System.Action StoryChanged;
        /// <summary>F7: 목장 합주를 바로 연다(VillageScreen이 넣는다).</summary>
        public System.Action ForceJam;

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            var root = GameRoot.Instance;
            if (root == null || root.FocusPaused) return;
            if (k.f6Key.wasPressedThisFrame)
            {
                BrambleSong.Story.StoryDirector.ShowEndingPreview(root.Save);
                return;
            }
            if (k.f7Key.wasPressedThisFrame)
            {
                if (ForceJam != null) ForceJam();
                return;
            }
            if (k.f8Key.wasPressedThisFrame)
            {
                var step = UnsentLetterRules.StepForTest(root.Save);
                root.StoreSave();
                if (StoryChanged != null) StoryChanged();
                if (Toast != null) Toast(VillageText.Format("village.dev.letter", "[개발용] 편지 이야기 {0}/{1}단계", (int)step, (int)LetterStep.Blossom));
                return;
            }
            if (k.f9Key.wasPressedThisFrame)
            {
                // 폭풍매 퀘스트를 소문부터: 진행을 지우고 소소가 말할 레벨까지 올린다.
                StormQuestRules.RestartForTest(root.Save);
                root.StoreSave();
                if (Toast != null) Toast(VillageText.Get("village.dev.storm", "[개발용] 폭풍매 퀘스트를 처음부터: 우체부 소소에게 말을 걸어 보세요"));
                return;
            }
            if (k.f10Key.wasPressedThisFrame)
            {
                var stage = NaraeSongRules.StepForTest(root.Save);
                root.StoreSave();
                if (StoryChanged != null) StoryChanged();
                if (Toast != null) Toast(VillageText.Format("village.dev.narae", "[개발용] 나래 이야기 {0}/{1}단계", (int)stage, (int)NaraeStage.Done));
                return;
            }
            if (!k.f5Key.wasPressedThisFrame) return;
            root.Save.Coins += coins;
            for (int i = 0; i < CraftMaterials.Count; i++) root.Save.AddMaterial((CraftMaterial)i, materials);
            root.StoreSave();
            if (Toast != null) Toast(VillageText.Format("village.dev.gift", "[개발용] +{0}멜, 재료 +{1}", coins, materials));
        }
    }
}
#endif
