// 역할: 늪 작은 섬 그림 묶음(islet_atlas)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/outing-prep/islet.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class IsletAtlasTable
    {
        public const int AtlasWidth = 640, AtlasHeight = 392;
        public const string Prefix = "outing.islet.";

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry(Prefix + "ground0", 0, 200, 256, 192),
            new NewArtAtlasTable.Entry(Prefix + "ground1", 258, 200, 256, 192),
            new NewArtAtlasTable.Entry(Prefix + "ground2", 0, 6, 256, 192),
            new NewArtAtlasTable.Entry(Prefix + "bridge_v", 258, 57, 64, 141),
            new NewArtAtlasTable.Entry(Prefix + "bridge_h", 324, 134, 141, 64),
            new NewArtAtlasTable.Entry(Prefix + "post", 467, 171, 14, 27),
            new NewArtAtlasTable.Entry(Prefix + "box", 483, 172, 34, 26),
            new NewArtAtlasTable.Entry(Prefix + "boxopen", 519, 168, 34, 30),
            new NewArtAtlasTable.Entry(Prefix + "reed", 555, 160, 30, 38),
            new NewArtAtlasTable.Entry(Prefix + "moss", 587, 174, 32, 24),
        };
    }
}
