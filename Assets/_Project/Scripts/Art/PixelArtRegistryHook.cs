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
            // 목동 그림은 옷장 색이 있으면 칠한 그림을 먼저 준다(OutfitSprites). 없으면 그림 표.
            SpriteRegistry.Provider = FindWithOutfit;
        }

        private static Sprite FindWithOutfit(string key)
        {
            // 새 화풍(숲속 빈터·새 목동)이 있으면 먼저 준다(NewArtRules 스위치로 끈다). 새 목동의 옷장 색은 NewArtSprites가 입힌다(OutfitTintSprites). OutfitSprites는 옛 픽셀 목동용.
            return NewArtSprites.Find(key) ?? OutfitSprites.Find(key) ?? PixelArtLibrary.Find(key);
        }
    }
}
