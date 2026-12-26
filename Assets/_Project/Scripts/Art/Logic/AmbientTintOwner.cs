// 역할: 화면 전체 빛 색(LowResView.AmbientTint)을 지금 누가 정하는지 기억한다. 맨 나중에 들어온 화면만 색을 쓰고 지울 수 있다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드). AmbientLightController가 쓴다.
// 왜: Unity는 지운 화면의 OnDestroy를 그 프레임 끝에 부른다. 마을에서 마을로 바로 바뀌면(이어하기) 새 마을이 저녁 빛을 넣은 뒤에
// 옛 마을이 "원래 밝기"로 되돌려, 저녁인데 대낮처럼 밝다가 지도를 열고 닫으면 갑자기 어두워졌다(사용자 지적).
namespace BrambleSong.Logic
{
    public sealed class AmbientTintOwner
    {
        private object owner;

        /// <summary>이제부터 이 화면이 빛을 정한다(앞 화면은 그 순간부터 색을 못 쓴다).</summary>
        public void Claim(object who) { owner = who; }

        public bool Owns(object who) { return who != null && ReferenceEquals(owner, who); }

        /// <summary>화면이 사라질 때 부른다. 아직 이 화면이 주인이었으면 true(원래 밝기로 되돌려도 된다).</summary>
        public bool Release(object who)
        {
            if (!Owns(who)) return false;
            owner = null;
            return true;
        }

        public void Clear() { owner = null; }
    }
}
