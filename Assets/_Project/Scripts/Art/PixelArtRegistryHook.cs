// 역할: 게임 시작 때 공용 그림 창구(SpriteRegistry)에 픽셀 그림 표(PixelArtLibrary)를 꽂는다.
// 붙이는 곳: 없음 (게임이 시작되면 Unity가 저절로 부른다).
using UnityEngine;

namespace BrambleSong.Art
{
    public static class PixelArtRegistryHook
    {
        // 씬이 뜨기 전에 꽂아야 첫 화면부터 임시 그림 대신 진짜 그림이 나온다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SpriteRegistry.Provider = PixelArtLibrary.Find;
        }
    }
}
