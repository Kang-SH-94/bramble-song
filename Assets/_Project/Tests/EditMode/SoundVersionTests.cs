// 역할: 소리 목록(키)이 바뀌면 SoundBank.Version도 올렸는지 검사한다.
// 붙이는 곳: 없음 (EditMode 테스트). 버그: 몸짓 울음 소리를 새로 넣고 Version을 안 올려 Unity가 소리 파일을 안 만들었고,
// 라비 부름이 무음이었다. 키를 더하거나 빼면 아래 표에 새 Version과 지문을 한 줄 더한다.
using System.Collections.Generic;
using BrambleSong.Logic.Sound;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class SoundVersionTests
    {
        /// <summary>Version → 그 버전의 키 지문. 키가 바뀌었는데 Version이 그대로면 지문이 달라 실패한다.</summary>
        private static readonly Dictionary<int, uint> KnownFingerprints = new Dictionary<int, uint>
        {
            { 13, 0xd5801d84u },
            { 14, 0xf353de13u },
            { 15, 0x88bfa944u },
            { 16, 0x88bfa944u },
            { 17, 0x88bfa944u },
            { 18, 0x5d38d48du },
            { 19, 0xc175769au },
            { 20, 0x021cd443u },
            { 21, 0x5374d03du },
            { 22, 0xf4f7ac9du },
            { 23, 0xf4f7ac9du },
            { 24, 0x11de2690u },
            { 25, 0x0e688fd6u }, // 북 전자·신시 버전 음(전자 드럼·신스 드럼), 하프 신시 = 뜯는 신스
            { 26, 0xcb2f9a96u }, // 흔적 우두머리 4종 울음(꽃갈기오소리·물안개왜가리·달수염메기·수정비늘천산갑)
            { 27, 0xa6669727u }, // 별빛 숲 라비 13종 울음(12-20)
            { 28, 0x1c7b39aeu }, // 마을 노래·바람·메아리 완성곡 갈래, 폭풍 추격 늘림(12-22)
            { 29, 0x285b5c13u }, // 신나는 곡 넷(새벽 질주·네온 반딧불·하늘 끝까지·풍요)과 기타·드럼·신스 음색(12-22)
            { 30, 0x34a3a4a8u }, // 새벽 질주 = 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-22)
            { 31, 0x8947687bu }, // 마을 축제 = 녹음 연주곡 한 파일, 마을 배경음악 셋 → 녹음 되풀이 한 곡(12-22)
            { 32, 0xac9ad7cbu }, // 폭풍 소리 셋(비바람·천둥·날갯짓, 12-22)
            { 33, 0x95138eb6u }, // 돌개바람들소 울음·몸짓·테이밍 곡(12-22)
            { 34, 0x95138eb6u }, // 들소 울음을 실제 소 녹음으로(키는 그대로, 12-22)
            { 35, 0xb75ce44eu }, // 폭풍 추격 = 노래가 있는 녹음 네 곡(한·일·중·영), 옛 연주곡 갈래 뺌(12-22)
            { 36, 0xdfc4bc87u }, // 비 오는 찻집 = 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-22)
            { 37, 0x5c23c38du }, // 장터 그루브 → 벨벳 셔플, 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-22)
            { 38, 0xb328a8abu }, // 새 곡 "별보다 크게"(노래가 있는 녹음 곡, 12-22)
            { 39, 0xb328a8abu }, // "별보다 크게" 녹음을 박에 맞게 다시 만듦(키는 그대로, 12-22)
            { 40, 0xc01270d4u }, // 새 곡 "부치지 못한 편지"(노래가 있는 녹음 곡, 12-23)
            { 41, 0xc01270d4u }, // "부치지 못한 편지" 녹음을 더 높은 음질로(키는 그대로, 12-24)
            { 42, 0xb4177bc8u }, // 나무 피리 부름 가락 셋(12-25)
            { 43, 0xa13c871au }, // 나무 피리 메들리(12-25), 밤 가락 되풀이 자리 고침
            { 44, 0x79e193deu }, // 새벽별(12-25)
            { 45, 0x25513acdu }, // 첫 무대 = 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-25)
            { 46, 0x963497ecu }, // 도토리 숨바꼭질 = 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-25)
            { 47, 0xbb326f65u }, // 돌림노래 = 노래가 있는 녹음 곡(갈래 다섯 대신 한 파일, 12-25)
            { 48, 0x43e75579u }, // 나무 하프 부름 가락 셋 + 나무 하프 메들리(12-25)
            { 49, 0x43e75579u }, // 나무 하프 부름 가락 셋을 사용자가 고른 자리로 다시 자름(키는 그대로, 12-25)
            { 50, 0x43e75579u }, // 공연 노트 맞힘 소리를 더 크게(키는 그대로, 12-26)
            { 51, 0x43e75579u }, // 늪불 정령 울음을 높은 종소리에서 물방울로(키는 그대로, 12-26)
            { 52, 0xc9d56270u }, // 새벽 질주 타격음 큰북·작은북(12-26)
            { 53, 0x81b89d2au }, // 오늘의 노래: 하프 반주·노랫소리·둘째 목소리(12-26)
        };

        [Test]
        public void KeyListChangeBumpsVersion()
        {
            uint now = SoundBank.KeysFingerprint();
            uint known;
            Assert.IsTrue(KnownFingerprints.TryGetValue(SoundBank.Version, out known),
                "SoundBank.Version " + SoundBank.Version + "의 지문이 표에 없다. 표에 { " + SoundBank.Version + ", 0x" + now.ToString("x8") + "u } 를 더한다.");
            Assert.AreEqual(known, now, "소리 키가 바뀌었는데 SoundBank.Version을 올리지 않았다(Unity가 소리를 다시 안 만든다). 지금 지문 0x" + now.ToString("x8"));
        }
    }
}
