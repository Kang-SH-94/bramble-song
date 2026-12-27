// 역할: 마중 자리 그림 묶음(welcome_spot)의 칸 표. 그림 키 → 아틀라스 안 자리(왼쪽 아래 기준 픽셀). 엔진 없는 규칙 코드.
// 붙이는 곳: 없음. NewArtSprites가 읽는다. 그림은 도구(art-authoring/welcome-spot/fin.py)가 만든다.
namespace BrambleSong.Logic
{
    public static class WelcomeAtlasTable
    {
        public const int AtlasWidth = 132, AtlasHeight = 52;
        public const string Prefix = "welcome.", Mat = "welcome.mat", Set = "welcome.set";

        /// <summary>돗자리와 같은 칸에 그대로 겹쳐 그리는 차림(도움말 카드 그림).</summary>
        public const string SetOnMat = "welcome.set.card";

        /// <summary>
        /// 차림(그루터기, 열매 그릇, 방석, 팻말) 그림에서 땅에 닿는 줄의 높이(픽셀). 그 아래 빈 칸은 잘라 내고 이만큼 올려 놓는다.
        /// 왜: 앞뒤 순서는 그림의 발밑 높이로 정한다. 빈 칸까지 넣으면 그루터기 앞에 선 목동이 뒤에 그려진다.
        /// </summary>
        public const int SetFoot = 11;

        public static readonly NewArtAtlasTable.Entry[] Entries =
        {
            new NewArtAtlasTable.Entry(Mat, 0, 0, 66, 52),
            new NewArtAtlasTable.Entry(SetOnMat, 66, 0, 66, 52),
            new NewArtAtlasTable.Entry(Set, 66, SetFoot, 66, 52 - SetFoot),
        };
    }
}
