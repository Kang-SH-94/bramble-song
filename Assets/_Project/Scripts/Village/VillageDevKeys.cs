// 역할: 개발용 키. 마을에서 F5를 누르면 냥 100과 재료 5가지를 10개씩 얻는다(짓기·레벨 올리기·악기 만들기 시험용).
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
        [SerializeField, Tooltip("F5 한 번에 얻는 냥")] private int coins = 100;
        [SerializeField, Tooltip("F5 한 번에 얻는 재료(종류마다)")] private int materials = 10;

        /// <summary>얻은 뒤 화면 알림을 띄우는 곳(VillageScreen이 넣는다).</summary>
        public System.Action<string> Toast;

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null || !k.f5Key.wasPressedThisFrame) return;
            var root = GameRoot.Instance;
            if (root == null || root.FocusPaused) return;
            root.Save.Coins += coins;
            for (int i = 0; i <= (int)CraftMaterial.Fang; i++) root.Save.AddMaterial((CraftMaterial)i, materials);
            root.StoreSave();
            if (Toast != null) Toast(VillageText.Format("village.dev.gift", "[개발용] +{0}냥, 재료 +{1}", coins, materials));
        }
    }
}
#endif
