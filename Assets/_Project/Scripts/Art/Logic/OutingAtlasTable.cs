// 역할: 나들이 도구 그림 묶음(outing_kit)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 이 파일은 그림 도구(art-authoring/outing-prep/fin.py)가 만든다: 손으로 고치지 않는다.
namespace BrambleSong.Logic
{
    public static class OutingAtlasTable
    {
        public const int AtlasWidth = 128, AtlasHeight = 64;
        public const string Prefix = "outing.";

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry(Prefix + "bridge", 0, 0, 44, 51),
            new NewArtAtlasTable.Entry(Prefix + "ladder", 46, 0, 26, 64),
            new NewArtAtlasTable.Entry(Prefix + "echostone", 74, 0, 30, 22),
        };
    }
}
