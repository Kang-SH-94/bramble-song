// 역할: 지금 판 목동(남녀)의 그림 키 앞부분을 알려 준다. 목동을 그리는 곳은 "player"를 바로 쓰지 않고 ShepherdArt.Base를 쓴다.
// 붙이는 곳: 없음 (정적 도우미).
// 성능: 값을 들고 있지 않고 부를 때마다 저장 숫자 하나와 그림 표 하나를 본다(새 메모리 없음). 화면을 열 때 한 번씩만 부른다.
//   정적 필드가 없어 빠른 Play(도메인 다시 읽기 끔)에서 되돌릴 것도 없다.
using BrambleSong.Logic;

namespace BrambleSong
{
    public static class ShepherdArt
    {
        /// <summary>지금 판 목동 그림 키 앞부분("player" 또는 "player_f"). 저장이 없으면 남자.</summary>
        public static string Base
        {
            get
            {
                var root = GameRoot.Instance;
                int g = root != null && root.Save != null ? root.Save.ShepherdGender : 0;
                var gender = ShepherdLookRules.FromSave(g);
                // 여자 목동일 때만 그림 표를 본다(남자는 늘 지금 그림). 미리 적은 키로 보니 매 프레임 불러도 새 메모리가 없다.
                bool femaleArt = gender == ShepherdGender.Female && SpriteRegistry.Provider != null && SpriteRegistry.Provider(ShepherdLookRules.FemaleIdleKey) != null;
                return ShepherdLookRules.SpriteBase(gender, femaleArt);
            }
        }
    }
}
