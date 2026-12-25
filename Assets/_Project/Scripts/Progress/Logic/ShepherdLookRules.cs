// 역할: 목동 남녀(ShepherdGender)에 맞는 그림 키 앞부분을 고른다. 엔진 없는 규칙이라 자동 검사로 돈다.
// 붙이는 곳: 없음 (ShepherdArt가 부른다).
// 왜: 새로 시작할 때 남녀를 고르고(12-21 사용자), 목동을 그리는 모든 곳이 한 키를 쓰게 하려고.
//   여자 목동 그림이 아직 없으면 지금 그림("player")을 임시로 쓴다. 그림이 들어오면 키만 맞추면 저절로 바뀐다.
using System;

namespace BrambleSong.Logic
{
    /// <summary>저장 숫자로 쓰므로 끝에만 더하고 숫자를 직접 적는다 (작업 규칙 9번). 옛 저장은 0 = 남자.</summary>
    public enum ShepherdGender
    {
        Male = 0,
        Female = 1,
    }

    public static class ShepherdLookRules
    {
        /// <summary>남자 목동 그림 키 앞부분 (지금 있는 목동 그림).</summary>
        public const string MaleBase = "player";
        /// <summary>여자 목동 그림 키 앞부분. 그림이 들어오면 이 키로 넣는다(player_f.idle.0 …).</summary>
        public const string FemaleBase = "player_f";
        /// <summary>여자 목동 그림이 들어왔는지 볼 첫 대기 그림 키(문자열을 합치지 않으려고 미리 적는다).</summary>
        public const string FemaleIdleKey = FemaleBase + ".idle.0";

        /// <summary>저장 숫자를 성별로. 모르는 숫자는 남자로 본다(옛 저장·깨진 값).</summary>
        public static ShepherdGender FromSave(int value)
        {
            return value == (int)ShepherdGender.Female ? ShepherdGender.Female : ShepherdGender.Male;
        }

        /// <summary>
        /// 그릴 키 앞부분. 여자 목동인데 그 그림(대기 0번)이 아직 없으면 남자 그림으로 대신한다.
        /// hasIdle: 키 앞부분을 받아 ".idle.0" 그림이 있는지 알려 주는 함수(게임에서는 SpriteRegistry.HasFrame).
        /// </summary>
        public static string SpriteBase(ShepherdGender gender, Func<string, bool> hasIdle)
        {
            return SpriteBase(gender, hasIdle != null && hasIdle(FemaleBase));
        }

        /// <summary>같은 규칙, 여자 그림이 있는지를 미리 알 때(대리자를 만들지 않으려고 게임에서는 이쪽을 쓴다).</summary>
        public static string SpriteBase(ShepherdGender gender, bool femaleArtExists)
        {
            return gender == ShepherdGender.Female && femaleArtExists ? FemaleBase : MaleBase;
        }
    }
}
