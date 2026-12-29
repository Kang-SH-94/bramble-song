// 역할: 괴물 31종의 울음소리(눈치챘을 때, 친해졌을 때 한 번). 종마다 그 동물다운 소리를 합성한다.
// 붙이는 곳: 없음 (엔진 없는 코드). SoundBank가 목록에 넣고, 놀이 쪽은 AudioService.PlaySfx(SoundKeys.MonsterCall(id))로 튼다.
// 소리 규칙: 날카로운 고음·갑자기 큰 소리를 피한다. 모두 짧고(1.5초 안, 녹음은 3초 안) 작게(최고 0.35) 둔다.
// 녹음이 있는 종(SoundSamples/calls/<종>.pcm)은 합성 대신 그 녹음을 쓴다: 들소의 합성 울음이 "울음소리처럼 안 들린다"는 소감 때문.
using System;
using System.Collections.Generic;

namespace BrambleSong.Logic.Sound
{
    public static class MonsterCallBook
    {
        /// <summary>울음소리가 있는 종. 새 종은 여기와 Draw에 함께 넣는다(없는 종은 SoundKeys.MonsterCall이 기본 소리를 준다).</summary>
        public static readonly string[] Species =
        {
            "mouse", "fox", "bird", "bear", "toad", "bat", "turtle", "deer", "wolf", "boar", "snake",
            "squirrel", "snail", "moth", "mole", "butterfly", "otter", "hedgehog", "newt", "carp", "owl",
            "sheep", "crab", "raccoon", "rabbit", "lizard", "wisp", "hawk", "panther", "croc", "songbird",
            // 흔적 우두머리 4종(12-18): 끝에만 더한다(앞 종의 씨앗이 바뀌지 않게)
            "flowerbadger", "mistheron", "mooncatfish", "crystalpangolin",
            // 별빛 숲 라비 13종(12-20): 끝에만 더한다
            "ladybug", "starcat", "kiwi", "chameleon", "sloth", "cometbird", "tapir",
            "rhino", "scorpion", "elk", "skymanta", "ursa", "galaxyturtle",
            // 돌개바람들소(12-22): 끝에만 더한다
            "bison",
            // 동물이 아닌 라비 6종(12-28): 끝에만 더한다
            "dandelion", "catkin", "mushtrio", "echoling", "geode", "konpeito",
            // 라디오 라비(12-29)
            "crackle",
        };

        public static IEnumerable<SoundEntry> Entries()
        {
            uint seed = 9100;
            foreach (var id in Species)
            {
                string species = id;
                uint s = seed++;
                yield return new SoundEntry
                {
                    Key = "monster.call." + species,
                    Category = SoundCategory.Sfx,
                    Render = () =>
                    {
                        var take = SampleLibrary.CallOf(species);
                        if (take != null) return Fx.Finish((float[])take.Clone(), 0f, 0.35f); // 메아리까지 다듬어 둔 녹음이라 울림을 더하지 않는다
                        var b = Fx.Buffer(1.6);
                        float reverb = Draw(species, b, s);
                        return Fx.Finish(b, reverb, 0.35f);
                    },
                };
            }
        }

        /// <summary>달래기 몸짓 울음 길이(초). 한 박(0.5초 안팎)마다 울어도 앞 울음과 겹치지 않게 울음 앞부분만 쓴다.</summary>
        /// 0.2초: 박 방식 3번 미리듣기에서 고른 길이(라비 울음이 한 박 안에서 끝나 박이 또렷하다).
        public const double GestureSeconds = 0.2;
        /// <summary>몸짓 울음 최고 음량. 달래기 부름의 주 소리라 보통 울음(0.35)보다 또렷하게, 그래도 작게.</summary>
        public const float GesturePeak = 0.55f;

        /// <summary>
        /// 달래기에서 라비가 몸짓할 때 내는 짧은 울음("monster.gesture.종"). 같은 울음을 앞부분만 잘라 끝을 부드럽게 줄인다.
        /// 몸짓마다 음 높이는 재생할 때 바꾼다(AudioService.ScheduleSfxPitched) — 종×몸짓 수만큼 파일을 만들지 않으려고(용량 규칙).
        /// </summary>
        public static IEnumerable<SoundEntry> GestureEntries()
        {
            uint seed = 9100; // 보통 울음과 같은 씨앗: 같은 울음의 앞부분
            foreach (var id in Species)
            {
                string species = id;
                uint s = seed++;
                yield return new SoundEntry
                {
                    Key = "monster.gesture." + species,
                    Category = SoundCategory.Sfx,
                    Render = () =>
                    {
                        var take = SampleLibrary.CallOf(species);
                        var full = take != null ? FromLoudPart(take) : Fx.Buffer(1.6);
                        float reverb = take != null ? 0.2f : Draw(species, full, s);
                        var b = Fx.Buffer(GestureSeconds + 0.25); // 뒤 0.25초는 울림 꼬리 자리
                        int cut = (int)(GestureSeconds * SoundMath.SampleRate);
                        int fade = SoundMath.SampleRate / 12;
                        for (int i = 0; i < cut && i < full.Length; i++)
                        {
                            float g = i < cut - fade ? 1f : (float)(cut - i) / fade;
                            b[i] = full[i] * g;
                        }
                        return Fx.Finish(b, reverb * 0.6f, GesturePeak);
                    },
                };
            }
        }

        /// <summary>
        /// 녹음에서 입이 벌어진 큰 소리 부분부터 잘라 낸다. 진짜 울음은 "음…" 하고 작게 시작해서,
        /// 앞 0.2초만 쓰는 몸짓 울음이 작고 둔하게 들리기 때문이다.
        /// </summary>
        private static float[] FromLoudPart(float[] take)
        {
            int win = (int)(GestureSeconds * SoundMath.SampleRate);
            int step = SoundMath.SampleRate / 50;
            int best = 0;
            double bestSum = -1;
            for (int from = 0; from + win <= take.Length; from += step)
            {
                double sum = 0;
                for (int i = 0; i < win; i++) sum += take[from + i] * take[from + i];
                if (sum > bestSum) { bestSum = sum; best = from; }
            }
            var part = new float[Math.Min(win, take.Length - best)];
            Array.Copy(take, best, part, 0, part.Length);
            int fadeIn = Math.Min(part.Length, SoundMath.SampleRate / 100); // 소리 가운데서 자르므로 앞을 10ms 부드럽게(딸깍 막기)
            for (int i = 0; i < fadeIn; i++) part[i] *= (float)i / fadeIn;
            return part;
        }

        /// <summary>종의 울음을 b에 그린다. 반환: 울림 양.</summary>
        private static float Draw(string id, float[] b, uint seed)
        {
            switch (id)
            {
                // ---- 작은 짐승: 짧고 높은 찍찍·끽끽 ----
                case "mouse": Squeaks(b, 1900, 3, 0.07, 0.09); return 0.15f;
                case "squirrel": Squeaks(b, 1600, 5, 0.04, 0.055); return 0.15f;
                case "otter": Squeaks(b, 1300, 4, 0.06, 0.08); Fx.Tone(b, 0.36, 0.18, 1100, 1500, 0.4f, 10); return 0.2f;
                case "raccoon": Chitter(b, 1100, 7, 0.045, seed); return 0.15f;
                case "rabbit": Fx.Tone(b, 0, 0.1, 1500, 1800, 0.35f, 25); Thump(b, 0.2, seed); Thump(b, 0.32, seed + 1); return 0.15f;
                case "hedgehog": Sniffs(b, 3, seed); Squeaks(b, 1400, 2, 0.05, 0.3); return 0.12f;
                case "mole": Sniffs(b, 4, seed); return 0.1f;
                case "bat": Squeaks(b, 2400, 6, 0.03, 0.045); return 0.25f;

                // ---- 새: 미끄러지는 짹짹, 부엉, 매의 긴 외침 ----
                case "bird": Chirps(b, 2600, 3500, 3, 0.11); return 0.25f;
                case "owl":
                    Fx.Tone(b, 0, 0.32, 370, 330, 0.7f, 3, 0.04);
                    Fx.Tone(b, 0.45, 0.5, 400, 340, 0.6f, 2.5, 0.06);
                    return 0.4f;
                case "hawk":
                    Fx.Tone(b, 0, 0.6, 2000, 1500, 0.55f, 3, 0.03);
                    Fx.Noise(b, 0, 0.55, 2200, 1700, 4, 0.2f, 0.03, seed);
                    return 0.35f;
                case "songbird":
                    // 전설의 새: 피리 같은 짧은 가락(솔 미 라 솔 높은 도).
                    Fx.Note(b, 0.00, Voice.Flute, 79, 0.14, 0.7f, seed);
                    Fx.Note(b, 0.14, Voice.Flute, 76, 0.14, 0.6f, seed + 1);
                    Fx.Note(b, 0.28, Voice.Flute, 81, 0.12, 0.6f, seed + 2);
                    Fx.Note(b, 0.40, Voice.Flute, 79, 0.12, 0.6f, seed + 3);
                    Fx.Note(b, 0.52, Voice.Flute, 84, 0.4, 0.7f, seed + 4);
                    return 0.45f;

                // ---- 개과·고양이과: 캥, 하울, 그르렁 ----
                case "fox":
                    Fx.Tone(b, 0, 0.14, 700, 1100, 0.6f, 12, 0.01);
                    Fx.Noise(b, 0, 0.12, 1200, 900, 3, 0.15f, 0.01, seed);
                    Fx.Tone(b, 0.22, 0.12, 750, 1050, 0.45f, 14, 0.01);
                    return 0.2f;
                case "wolf":
                    // 낮게 시작해 올라갔다 내려오는 긴 울음.
                    Fx.Tone(b, 0, 1.3, 380, 560, 0.5f, 0.8, 0.15);
                    Fx.Tone(b, 0.7, 0.6, 560, 360, 0.35f, 2, 0.05);
                    return 0.5f;
                case "panther": Growl(b, 85, 0.9, seed); return 0.25f;

                // ---- 큰 짐승: 낮은 끙 ----
                // 흔적 우두머리: 보통 라비보다 낮고 길게, 그래도 작게(귀 피로 규칙).
                case "flowerbadger": Grunt(b, 125, 0.3, seed); Grunt(b, 105, 0.45, seed + 1, 0.38); return 0.25f;
                case "mooncatfish":
                    // 진흙 속 거품이 올라오며 낮게 웅웅.
                    Grunt(b, 85, 0.6, seed, 0, 0.45f);
                    Fx.Noise(b, 0.15, 0.4, 500, 350, 1.5, 0.12f, 0.03, seed + 2);
                    return 0.35f;
                case "mistheron":
                    // 왜가리: 거칠고 짧은 "크왁"이 안개에 퍼진다.
                    Fx.Tone(b, 0, 0.3, 520, 380, 0.5f, 6, 0.02);
                    Fx.Noise(b, 0, 0.3, 1200, 800, 2, 0.12f, 0.02, seed);
                    return 0.5f;
                case "crystalpangolin":
                    // 수정 비늘이 부딪는 맑은 소리 + 낮은 숨.
                    Fx.Note(b, 0, Voice.MusicBox, 84, 0.35, 0.4f, seed);
                    Fx.Note(b, 0.12, Voice.MusicBox, 91, 0.35, 0.3f, seed + 1);
                    Grunt(b, 140, 0.3, seed + 2, 0.25, 0.3f);
                    return 0.5f;
                // 별빛 숲 라비(12-20): 대부분 오르골·종 같은 맑은 별 소리를 살짝 섞는다(작게, 높은 음은 짧게).
                case "ladybug":
                    Fx.Noise(b, 0, 0.25, 600, 450, 1, 0.3f, 0.02, seed, 0.5f, true);
                    Fx.Note(b, 0.1, Voice.MusicBox, 91, 0.25, 0.3f, seed + 1);
                    return 0.2f;
                case "starcat":
                    // 작은 야옹(올라갔다 내려옴) + 별 방울 하나.
                    Fx.Tone(b, 0, 0.32, 620, 760, 0.5f, 5, 0.04);
                    Fx.Tone(b, 0.18, 0.2, 760, 560, 0.35f, 5, 0.03);
                    Fx.Note(b, 0.3, Voice.MusicBox, 88, 0.25, 0.25f, seed);
                    return 0.3f;
                case "kiwi": Fx.Tone(b, 0, 0.35, 1400, 1900, 0.4f, 4, 0.03); Fx.Tone(b, 0.45, 0.3, 1450, 1850, 0.3f, 4, 0.03); return 0.25f;
                case "chameleon": Clicks(b, 3, 2000, seed); Fx.Tone(b, 0.25, 0.25, 300, 900, 0.3f, 2, 0.02); return 0.2f;
                case "sloth": Grunt(b, 160, 0.7, seed, 0, 0.35f); return 0.3f;
                case "cometbird":
                    // 긴 꼬리처럼 끌리며 내려오는 피리 소리.
                    Fx.Note(b, 0.00, Voice.Flute, 84, 0.12, 0.5f, seed);
                    Fx.Tone(b, 0.12, 0.7, 1800, 1100, 0.3f, 3, 0.1);
                    return 0.4f;
                case "tapir":
                    // 꿈 거품이 퐁퐁 + 낮은 콧소리.
                    Grunt(b, 130, 0.35, seed, 0, 0.4f);
                    Bubbles(b, 700, 3, seed + 1);
                    return 0.3f;
                case "bison":
                    // 낮게 울리는 "음머어" 뒤로 바람이 휘돌아 나간다.
                    Grunt(b, 105, 0.75, seed, 0, 0.6f);
                    Fx.Tone(b, 0.1, 0.6, 210, 165, 0.25f, 2.5, 0.08);
                    Fx.Noise(b, 0.35, 0.8, 500, 1100, 1.5, 0.22f, 0.25, seed + 1);
                    return 0.35f;
                case "rhino": Grunt(b, 90, 0.5, seed); Fx.Noise(b, 0.3, 0.4, 300, 200, 1, 0.25f, 0.05, seed + 3); return 0.25f;
                case "scorpion": Clicks(b, 5, 2200, seed); Fx.Noise(b, 0.25, 0.3, 3500, 3000, 1.2, 0.25f, 0.04, seed + 5); return 0.15f;
                case "elk":
                    // 큰사슴: 낮게 우는 소리 위로 별빛 종소리.
                    Fx.Tone(b, 0, 0.8, 500, 380, 0.5f, 2, 0.08);
                    Fx.Note(b, 0.2, Voice.Bell, 79, 0.8, 0.3f, seed);
                    return 0.45f;
                case "skymanta":
                    // 하늘을 스치는 바람 + 아주 낮은 노래.
                    Fx.Noise(b, 0, 1.0, 500, 400, 0.8, 0.2f, 0.25, seed);
                    Fx.Tone(b, 0.1, 0.9, 260, 330, 0.35f, 1.5, 0.2);
                    return 0.4f;
                case "ursa": Grunt(b, 100, 0.45, seed); Fx.Note(b, 0.4, Voice.MusicBox, 79, 0.4, 0.25f, seed + 1); return 0.3f;
                case "galaxyturtle":
                    Grunt(b, 120, 0.6, seed, 0, 0.45f);
                    Fx.Note(b, 0.3, Voice.Bell, 72, 0.9, 0.25f, seed + 1);
                    return 0.35f;
                case "bear": Grunt(b, 110, 0.35, seed); Grunt(b, 95, 0.4, seed + 1, 0.45); return 0.2f;
                case "boar": Grunt(b, 140, 0.18, seed); Grunt(b, 130, 0.18, seed + 1, 0.22); Grunt(b, 120, 0.25, seed + 2, 0.44); return 0.15f;
                case "turtle": Grunt(b, 150, 0.5, seed, 0, 0.5f); return 0.3f;
                case "deer":
                    // 사슴: 맑고 높은 부름이 내려온다.
                    Fx.Tone(b, 0, 0.55, 900, 600, 0.55f, 3, 0.04);
                    Fx.Tone(b, 0, 0.55, 1800, 1200, 0.12f, 4, 0.04);
                    return 0.45f;
                case "sheep":
                    // 매-에: 진동하는 음 여러 조각.
                    for (int i = 0; i < 6; i++) Fx.Tone(b, i * 0.07, 0.08, 430, 410, 0.45f, 8, 0.01);
                    Fx.Noise(b, 0, 0.42, 900, 800, 2, 0.08f, 0.02, seed);
                    return 0.25f;

                // ---- 물가: 개굴, 꼬르륵 ----
                case "toad": Croak(b, 170, 3, seed); return 0.2f;
                case "newt": Croak(b, 380, 2, seed); return 0.15f;
                case "carp": Bubbles(b, 450, 5, seed); return 0.3f;
                case "snail": Bubbles(b, 800, 3, seed); return 0.35f;
                case "croc": Growl(b, 65, 0.8, seed); Fx.Noise(b, 0.75, 0.4, 3000, 2500, 1, 0.12f, 0.05, seed + 7); return 0.2f;

                // ---- 쉬익, 딸깍 ----
                case "snake": Fx.Noise(b, 0, 0.7, 4200, 3800, 1.2, 0.5f, 0.08, seed); return 0.1f;
                case "lizard": Clicks(b, 4, 2500, seed); Fx.Noise(b, 0.3, 0.3, 4000, 3600, 1.2, 0.3f, 0.04, seed + 3); return 0.15f;
                case "crab": Clicks(b, 7, 1800, seed); return 0.15f;

                // ---- 날개·빛: 파닥, 반짝 ----
                case "moth": Fx.Noise(b, 0, 0.5, 400, 300, 1, 0.5f, 0.02, seed, 0.5f, true); return 0.2f;
                case "butterfly":
                    Fx.Note(b, 0, Voice.MusicBox, 88, 0.3, 0.5f, seed);
                    Fx.Note(b, 0.09, Voice.MusicBox, 91, 0.3, 0.4f, seed + 1);
                    return 0.4f;
                case "wisp":
                    // 늪에서 "퐁" 하고 떠오르는 물방울(12-26 사용자가 고름). 예전 높은 종소리는 테이밍 내내 귀가 아팠다.
                    // 앞 0.2초(첫 두 방울)는 테이밍 몸짓 울음으로도 쓴다.
                    Fx.Tone(b, 0, 0.13, 260, 560, 0.5f, 14, 0.006);
                    Fx.Tone(b, 0.09, 0.11, 390, 700, 0.22f, 18, 0.006);
                    Fx.Tone(b, 0.34, 0.14, 230, 480, 0.4f, 14, 0.006);
                    Fx.Tone(b, 0.52, 0.12, 330, 620, 0.25f, 16, 0.006);
                    return 0.35f;
                // ---- 동물이 아닌 라비(12-28): 짐승 소리 대신 그 물건다운 소리 ----
                case "dandelion":
                    // 숨소리가 섞인 여린 휘파람: 홀씨를 "후" 부는 소리.
                    Fx.Tone(b, 0, 0.34, 980, 1240, 0.38f, 4, 0.03);
                    Fx.Noise(b, 0, 0.45, 1500, 1100, 1.2, 0.22f, 0.04, seed);
                    return 0.3f;
                case "catkin":
                    // 폭신하고 짧은 "퐁" 두 번.
                    Fx.Tone(b, 0, 0.14, 420, 640, 0.5f, 13, 0.006);
                    Fx.Tone(b, 0.2, 0.16, 480, 760, 0.38f, 13, 0.006);
                    return 0.25f;
                case "mushtrio":
                    // 높이가 다른 세 목소리가 차례로 들어와 화음이 된다(도 미 솔).
                    Fx.Note(b, 0.00, Voice.Flute, 67, 0.7, 0.4f, seed);
                    Fx.Note(b, 0.16, Voice.Flute, 71, 0.55, 0.36f, seed + 1);
                    Fx.Note(b, 0.32, Voice.Flute, 74, 0.45, 0.36f, seed + 2);
                    return 0.35f;
                case "echoling":
                    // 두 음을 부르고, 조금 뒤 같은 두 음이 작게 되돌아온다.
                    for (int i = 0; i < 3; i++)
                    {
                        float far = i == 0 ? 0.5f : i == 1 ? 0.24f : 0.11f;
                        Fx.Tone(b, i * 0.36, 0.12, 640, 700, far, 9, 0.012);
                        Fx.Tone(b, i * 0.36 + 0.13, 0.16, 860, 900, far, 8, 0.012);
                    }
                    return 0.5f;
                case "geode":
                    // 돌 안에서 울리는 유리 종: 낮은 톡 다음에 맑은 울림.
                    Fx.Tone(b, 0, 0.06, 240, 190, 0.4f, 30, 0.002);
                    Fx.Note(b, 0.03, Voice.Bell, 76, 0.7, 0.35f, seed);
                    Fx.Note(b, 0.24, Voice.Bell, 79, 0.7, 0.22f, seed + 1);
                    return 0.45f;
                case "konpeito":
                    // 또르르 구르는 오르골: 점점 촘촘하게 내려온다.
                    Fx.Note(b, 0.00, Voice.MusicBox, 86, 0.2, 0.4f, seed);
                    Fx.Note(b, 0.13, Voice.MusicBox, 83, 0.2, 0.36f, seed + 1);
                    Fx.Note(b, 0.24, Voice.MusicBox, 81, 0.2, 0.32f, seed + 2);
                    Fx.Note(b, 0.33, Voice.MusicBox, 79, 0.3, 0.32f, seed + 3);
                    return 0.35f;
                case "crackle":
                    // 라디오 맞추는 소리: 지직거리는 잡음 사이로 주파수가 미끄러지다가 작은 신호 음악 두 음이 잡힌다.
                    Fx.Noise(b, 0, 0.12, 1700, 1300, 0.8, 0.2f, 0.01, seed);
                    Fx.Noise(b, 0.16, 0.16, 1300, 1900, 0.8, 0.16f, 0.01, seed + 1);
                    Fx.Tone(b, 0.06, 0.26, 420, 780, 0.2f, 5, 0.03);
                    Fx.Note(b, 0.36, Voice.MusicBox, 77, 0.25, 0.36f, seed + 2);
                    Fx.Note(b, 0.5, Voice.MusicBox, 81, 0.4, 0.36f, seed + 3);
                    return 0.35f;
                default: Squeaks(b, 1500, 2, 0.08, 0.1); return 0.2f;
            }
        }

        private static void Squeaks(float[] b, double hz, int count, double length, double gap)
        {
            for (int i = 0; i < count; i++)
            {
                double h = hz * (1 + 0.06 * (i % 2));
                Fx.Tone(b, i * gap, length, h, h * 1.25, 0.5f, 18, 0.005);
            }
        }

        private static void Chirps(float[] b, double fromHz, double toHz, int count, double gap)
        {
            for (int i = 0; i < count; i++) Fx.Tone(b, i * gap, 0.08, fromHz, toHz * (1 - i * 0.04), 0.5f, 20, 0.004);
        }

        private static void Chitter(float[] b, double hz, int count, double gap, uint seed)
        {
            for (int i = 0; i < count; i++)
            {
                Fx.Tone(b, i * gap, 0.035, hz * (1 + 0.1 * (i % 3)), hz, 0.45f, 40, 0.003);
                Fx.Noise(b, i * gap, 0.02, hz * 2, hz * 2, 3, 0.1f, 0.002, seed + (uint)i);
            }
        }

        private static void Sniffs(float[] b, int count, uint seed)
        {
            for (int i = 0; i < count; i++) Fx.Noise(b, i * 0.09, 0.06, 2500, 1800, 1.5, 0.45f, 0.01, seed + (uint)i);
        }

        private static void Thump(float[] b, double start, uint seed)
        {
            Fx.Tone(b, start, 0.12, 120, 70, 0.6f, 30);
            Fx.Noise(b, start, 0.04, 400, 300, 1, 0.2f, 0.002, seed, 0f, true);
        }

        private static void Grunt(float[] b, double hz, double length, uint seed, double start = 0, float gain = 0.7f)
        {
            // 낮은 음 + 목에서 긁히는 낮은 소음.
            Fx.Tone(b, start, length, hz * 1.15, hz, gain, 4, 0.02);
            Fx.Tone(b, start, length, hz * 2.3, hz * 2, gain * 0.35f, 6, 0.02);
            Fx.Noise(b, start, length, 500, 350, 2, gain * 0.5f, 0.02, seed, 0.3f, true);
        }

        private static void Growl(float[] b, double hz, double length, uint seed)
        {
            // 그르렁: 낮은 음을 짧게 끊어 떨리게 한다.
            int pulses = (int)(length / 0.045);
            for (int i = 0; i < pulses; i++)
                Fx.Tone(b, i * 0.045, 0.05, hz * (1 + 0.03 * Math.Sin(i)), hz, 0.55f * (1 - (float)i / pulses * 0.5f), 20, 0.004);
            Fx.Noise(b, 0, length, 300, 220, 2, 0.35f, 0.05, seed, 0.4f, true);
        }

        private static void Croak(float[] b, double hz, int count, uint seed)
        {
            for (int i = 0; i < count; i++)
            {
                double t = i * 0.22;
                // 개굴: 낮은 음을 빠르게 두드려 울대가 떨리는 소리.
                for (int k = 0; k < 6; k++) Fx.Tone(b, t + k * 0.022, 0.03, hz, hz * 0.95, 0.5f, 30, 0.002);
                Fx.Noise(b, t, 0.13, hz * 3, hz * 2.5, 3, 0.12f, 0.005, seed + (uint)i);
            }
        }

        private static void Clicks(float[] b, int count, double hz, uint seed)
        {
            // 딸깍: 아주 짧은 높은 두드림을 고르지 않은 간격으로.
            var rng = new NoiseRng(seed);
            double t = 0;
            for (int i = 0; i < count; i++)
            {
                Fx.Tone(b, t, 0.02, hz * 1.4, hz, 0.4f, 120, 0.001);
                Fx.Noise(b, t, 0.015, hz * 2, hz * 2, 4, 0.25f, 0.001, seed + (uint)i);
                t += 0.05 + rng.Next01() * 0.05;
            }
        }

        private static void Bubbles(float[] b, double hz, int count, uint seed)
        {
            var rng = new NoiseRng(seed);
            for (int i = 0; i < count; i++)
            {
                double h = hz * (0.8 + rng.Next01() * 0.5);
                Fx.Tone(b, i * 0.09 + rng.Next01() * 0.03, 0.06, h, h * 1.8, 0.45f, 35, 0.003);
            }
        }
    }
}
