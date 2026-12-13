// 역할: 달래기 전 "악기 알아보기" 단계. 악기를 하나씩 들려주며 괴물이 좋아하는 악기를 찾는다.
// 붙이는 곳: 없음 (엔진 없는 규칙 코드).
using System.Collections.Generic;

namespace BrambleSong.Logic
{
    public enum ProbeResult
    {
        NotOwned = 0,        // 아직 없는 악기
        Liked = 1,           // 좋아한다: 모습이 드러나고 달래기를 시작할 수 있다
        NoReaction = 2,      // 반응 없음: 경계가 조금 오른다
        NoOwnedInstrumentFits = 3, // 가진 악기를 다 써 봤는데 반응이 없다: 다른 악기가 필요하다
    }

    public sealed class InstrumentProbe
    {
        private readonly MonsterSpec spec;
        private readonly HashSet<Instrument> tried = new HashSet<Instrument>();

        /// <summary>찾은 악기. 아직 못 찾았으면 null.</summary>
        public Instrument? Found { get; private set; }

        /// <param name="alreadyKnown">도감에 이미 적혀 있으면 처음부터 찾은 상태로 시작한다.</param>
        public InstrumentProbe(MonsterSpec spec, bool alreadyKnown)
        {
            this.spec = spec;
            if (alreadyKnown) Found = spec.LikedInstrument;
        }

        public bool WasTried(Instrument instrument)
        {
            return tried.Contains(instrument);
        }

        /// <param name="owned">플레이어가 가진 악기들.</param>
        public ProbeResult Try(Instrument instrument, ICollection<Instrument> owned)
        {
            if (!owned.Contains(instrument)) return ProbeResult.NotOwned;
            tried.Add(instrument);
            if (instrument == spec.LikedInstrument)
            {
                Found = instrument;
                return ProbeResult.Liked;
            }
            foreach (var o in owned)
            {
                if (!tried.Contains(o)) return ProbeResult.NoReaction;
            }
            return ProbeResult.NoOwnedInstrumentFits;
        }
    }
}
