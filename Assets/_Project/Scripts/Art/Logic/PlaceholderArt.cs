// 역할: 아직 임시 그림(자리 채움)을 쓰는 라비 목록. 수채 그림으로 바꿔 끼우면 여기서 지운다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). 테스트 PlaceholderArtTests가 목록이 실제 종인지 지킨다.
// 왜: 사용자 12-18 "임시 그림은 퀄리티를 더 낮게, 교체 가능하게". 임시 그림은 비슷한 라비 실루엣을 3색으로 칠한 것이라
//     어떤 종이 아직 임시인지 한곳에서 보이게 둔다. 만드는 도구: art-authoring/boss-temp/placeholder.py(저장소 밖).
// 바꿔 끼우는 법: 수채 초상 층(RabiPortraits/<id>/*.bytes)과 게임 그림(Art/Source/Monsters/<id>.txt)을 덮어쓰고 이 목록에서 id를 지운다.
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace BrambleSong.Logic
{
    public static class PlaceholderArt
    {
        /// <summary>임시 그림을 쓰는 종 id(흔적 우두머리 4종, 12-18).</summary>
        [NoAutoStaticsCleanup] // 바뀌지 않는 표라 빠른 Play(도메인 다시 읽기 끔)에서 남아도 된다
        public static readonly HashSet<string> Ids = new HashSet<string> { "flowerbadger", "mistheron", "mooncatfish", "crystalpangolin" };

        public static bool IsPlaceholder(string speciesId) { return speciesId != null && Ids.Contains(speciesId); }
    }
}
