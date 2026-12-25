// 역할: 창 그림 부품(나무 액자, 펼친 책, 두루마리, 종이, 단추 등)의 파일 이름과 자르는 자리(9조각) 표. 엔진 없는 코드라 자동 검사가 숫자를 확인한다.
// 붙이는 곳: 없음 (UiParts가 그릴 때 읽는다).
// 왜 한곳의 표인가: 경계 값이 0이거나 그림보다 크면 테두리가 판 전체로 늘어나 흐린 띠가 된다(작업 규칙 2번 9-slice). 표와 실제 그림 크기를 테스트가 견준다.
namespace BrambleSong.Logic
{
    /// <summary>창 그림 부품. 저장하지 않지만 표와 순서가 같아야 해서 숫자를 직접 적는다.</summary>
    public enum UiPart
    {
        Frame = 0, PageLeft = 1, PageRight = 2, Scroll = 3, Note = 4, NoteOn = 5,
        Button = 6, ButtonHover = 7, ButtonDown = 8, ButtonOn = 9, ButtonLock = 10, ButtonGo = 11,
        Banner = 12, TabGreen = 13, TabBlue = 14, Slot = 15, Key = 16,
        // 아래는 늘리지 않고 비율대로 그리는 그림
        Crest = 17, Vine = 18, Bookmark = 19, Seal = 20, Done = 21, Feather = 22, Bell = 23, Fragment = 24, Flute = 25, Letter = 26,
        ArtStorm = 27, ArtStar = 28, ArtNarae = 29, ArtLetter = 30,
    }

    /// <summary>네 변의 두께(위, 오른쪽, 아래, 왼쪽).</summary>
    public struct UiEdges
    {
        public float Top, Right, Bottom, Left;
        public UiEdges(float t, float r, float b, float l) { Top = t; Right = r; Bottom = b; Left = l; }
        public bool IsZero { get { return Top <= 0 && Right <= 0 && Bottom <= 0 && Left <= 0; } }
    }

    public struct UiPartInfo
    {
        public string File;
        /// <summary>그림에서 자르는 자리(그림 픽셀). 모두 0이면 늘리지 않는 그림.</summary>
        public UiEdges Cut;
        /// <summary>화면에 그리는 두께(논리 픽셀). 모서리는 이 크기 그대로고 가운데만 늘어난다.</summary>
        public UiEdges Draw;
        public UiPartInfo(string file, UiEdges cut, UiEdges draw) { File = file; Cut = cut; Draw = draw; }
    }

    public static class UiPartTable
    {
        public const string Folder = "UiParts/";

        private static UiPartInfo Slice(string file, UiEdges cut, float drawPerPixel)
        {
            return new UiPartInfo(file, cut, new UiEdges(cut.Top * drawPerPixel, cut.Right * drawPerPixel, cut.Bottom * drawPerPixel, cut.Left * drawPerPixel));
        }

        private static UiPartInfo Slice(string file, UiEdges cut, UiEdges draw) { return new UiPartInfo(file, cut, draw); }
        private static UiPartInfo Whole(string file) { return new UiPartInfo(file, default(UiEdges), default(UiEdges)); }

        private static readonly UiEdges ButtonCut = new UiEdges(34, 66, 34, 66), ButtonDraw = new UiEdges(16, 31, 16, 31);

        // UiPart 숫자 순서와 같다.
        private static readonly UiPartInfo[] parts =
        {
            Slice("frame", new UiEdges(215, 239, 222, 239), 0.35f),
            Slice("page_left", new UiEdges(60, 130, 60, 70), 0.5f),
            Slice("page_right", new UiEdges(60, 70, 60, 130), 0.5f),
            Slice("scroll", new UiEdges(50, 36, 44, 36), 0.8f),
            Slice("note", new UiEdges(20, 20, 20, 20), new UiEdges(10, 10, 10, 10)),
            Slice("note_on", new UiEdges(20, 20, 20, 20), new UiEdges(10, 10, 10, 10)),
            Slice("btn", ButtonCut, ButtonDraw), Slice("btn_hover", ButtonCut, ButtonDraw), Slice("btn_down", ButtonCut, ButtonDraw),
            Slice("btn_on", ButtonCut, ButtonDraw), Slice("btn_lock", ButtonCut, ButtonDraw), Slice("btn_go", ButtonCut, ButtonDraw),
            Slice("banner", new UiEdges(82, 150, 82, 150), new UiEdges(24, 43, 24, 43)),
            Slice("tab_green", new UiEdges(31, 31, 31, 31), new UiEdges(10, 10, 10, 10)),
            Slice("tab_blue", new UiEdges(31, 31, 31, 31), new UiEdges(10, 10, 10, 10)),
            Slice("slot", new UiEdges(52, 52, 52, 52), new UiEdges(9, 9, 9, 9)),
            Slice("key", new UiEdges(24, 24, 24, 24), new UiEdges(6, 6, 6, 6)),
            Whole("crest"), Whole("vine"), Whole("bookmark"), Whole("seal"), Whole("done"),
            Whole("feather"), Whole("bell"), Whole("fragment"), Whole("flute"), Whole("letter"),
            Whole("art_storm"), Whole("art_star"), Whole("art_narae"), Whole("art_letter"),
        };

        public static int Count { get { return parts.Length; } }
        public static UiPartInfo Get(UiPart part) { return parts[(int)part]; }

        /// <summary>
        /// 칸(w×h)이 모서리 두 개보다 작을 때 모서리를 줄이는 배율(1 이하). 위아래·양옆을 같은 배율로 줄여 모양이 눌리지 않는다.
        /// draw는 화면 픽셀 두께.
        /// </summary>
        public static float Shrink(UiEdges draw, float w, float h)
        {
            float k = 1f;
            float tall = draw.Top + draw.Bottom, wide = draw.Left + draw.Right;
            if (tall > 0 && h < tall) k = h / tall;
            if (wide > 0 && w < wide * k) k = w / wide;
            return k < 0 ? 0 : k;
        }

        /// <summary>
        /// 나무 액자가 창 밖으로 나가는 폭(논리 픽셀). 액자 테는 창 글을 가리지 않게 창 바깥쪽에 두르되,
        /// 화면 끝에 붙은 큰 창은 남은 틈만큼만 두른다(액자가 화면 밖으로 잘리지 않게).
        /// </summary>
        public static float FrameOutset(float x, float y, float right, float bottom, float screenW, float screenH, float want)
        {
            float room = x;
            if (y < room) room = y;
            if (screenW - right < room) room = screenW - right;
            if (screenH - bottom < room) room = screenH - bottom;
            if (room > want) return want;
            return room < 0 ? 0 : room;
        }
    }
}
