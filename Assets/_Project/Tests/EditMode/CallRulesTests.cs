// 역할: 숨은 라비 부르기(한 키 누르고 있기) 규칙 검사. 연타로 끝나지 않는지, 멈춤 신호에 떼면 안전한지,
//       모든 서식지 어디서 불어도 세 번에 나눠 오고 길 위에서 멈추지 않는지 본다.
// 붙이는 곳: 없음 (EditMode 테스트). 왜: 예전 부르기는 아무 키나 연타해도 나와서 놀이가 아니었다(12-25 소감).
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CallRulesTests
    {
        private const double Dt = 1 / 60.0;

        private static CallSession Session(int grade = 1, double sound = 1, bool bell = false, int seed = 7)
        {
            return new CallSession(CallRules.TemperOf(grade), CallRules.SongFor(Instrument.Flute, 1, ""), sound, bell, new bool[CallRules.Moves], new SeededRandom(seed));
        }

        /// <summary>멈추면 0.3초 뒤 떼고, 다시 편안해지면 부는 사람. 다 오는 데 걸린 시간(초)을 돌려준다.</summary>
        private static double PlayWell(CallSession s, out int moves, out int startles)
        {
            moves = startles = 0;
            double t = 0, react = 0;
            for (; t < 120 && !s.Arrived; t += Dt)
            {
                react = s.Looking ? react + Dt : 0;
                var cue = s.Step(Dt, react < 0.3);
                if (cue == CallCue.Moved) moves++;
                if (cue == CallCue.Startled) startles++;
            }
            return t;
        }

        [Test]
        public void ReleasingAtTheSignalAlwaysBringsItInThreeMoves()
        {
            for (int grade = 1; grade <= 6; grade++)
                for (int seed = 0; seed < 20; seed++)
                {
                    var s = Session(grade, 1, false, seed);
                    double t = PlayWell(s, out int moves, out int startles);
                    Assert.IsTrue(s.Arrived, "★" + grade);
                    Assert.AreEqual(CallRules.Moves, moves);
                    Assert.AreEqual(0, startles, "0.3초 안에 떼면 놀라지 않는다");
                    Assert.Less(t, 30, "너무 오래 걸리면 지루하다 ★" + grade);
                }
        }

        [Test]
        public void MashingNeverBringsIt()
        {
            var s = Session();
            for (int i = 0; i < 60 * 60; i++) s.Step(Dt, i % 12 < 9);
            Assert.IsFalse(s.Started, "짧게 연타하면 다가오지 않는다");
            Assert.IsFalse(s.Arrived);
        }

        [Test]
        public void HoldingThroughTheSignalStartlesItAndNeedsARelease()
        {
            var s = Session(6);
            bool startled = false;
            for (int i = 0; i < 60 * 60 && !startled; i++) startled = s.Step(Dt, true) == CallCue.Startled;
            Assert.IsTrue(startled);
            Assert.AreEqual(0, s.Stop, "처음 자리로 돌아간다");
            for (int i = 0; i < 60 * 20; i++) s.Step(Dt, true);
            Assert.IsFalse(s.Started, "손을 떼기 전에는 다시 듣지 않는다");
            s.Step(Dt, false);
            PlayWell(s, out _, out _);
            Assert.IsTrue(s.Arrived, "떼었다 다시 불면 또 온다");
        }

        /// <summary>느낌표가 뜬 뒤 계속 불면 몇 초 만에 놀라는지.</summary>
        private static double StartleAfter(CallSession s)
        {
            double held = 0;
            bool looking = false;
            for (int i = 0; i < 60 * 60; i++)
            {
                var cue = s.Step(Dt, true);
                if (cue == CallCue.Stopped) { looking = true; Assert.AreEqual(0, s.Alarm, 1e-9); continue; }
                if (!looking) continue;
                held += Dt;
                if (cue == CallCue.Startled) return held;
                Assert.Greater(s.Alarm, 0, "놀람 막대는 느낌표가 뜨자마자 찬다");
            }
            return double.MaxValue;
        }

        [Test]
        public void StartlesHalfASecondAfterTheMark()
        {
            // 0.5초를 봐준 뒤에야 놀람이 차서 실제로는 1.8초였다(사용자 지적 12-26: 텀이 훨씬 길어 엄청 쉬워).
            var bouncy = CallRules.SongsFor(Instrument.Flute, InstrumentVersionRules.Wood)[1];
            var night = CallRules.SongsFor(Instrument.Flute, InstrumentVersionRules.Wood)[2];
            CallSession Make(CallSong song, CallTrait trait, bool learning) { return new CallSession(CallRules.TemperOf(1), song, 1, false, new bool[CallRules.Moves], new SeededRandom(3), trait, learning); }
            Assert.AreEqual(0.5, StartleAfter(Make(bouncy, CallTrait.None, false)), 2 * Dt);
            Assert.AreEqual(CallRules.NightGraceSeconds, StartleAfter(Make(night, CallTrait.None, false)), 2 * Dt);
            Assert.AreEqual(CallTraitRules.SharpGrace, StartleAfter(Make(bouncy, CallTrait.Sharp, false)), 2 * Dt);
            Assert.AreEqual(CallRules.LearningGraceSeconds, StartleAfter(Make(bouncy, CallTrait.None, true)), 2 * Dt);
            Assert.GreaterOrEqual(CallTraitRules.SharpGrace, 0.35, "사람이 보고 떼는 시간보다 짧으면 안 된다");
        }

        [Test]
        public void PressingAgainWhileItLooksKeepsCounting()
        {
            var s = Session();
            while (!s.Looking) s.Step(Dt, true);
            bool startled = false;
            for (int i = 0; i < 60 * 4 && !startled; i++) startled = s.Step(Dt, i % 20 < 14) == CallCue.Startled;
            Assert.IsTrue(startled, "살피는 동안 짧게 끊어 불어도 결국 놀란다");
        }

        [Test]
        public void OrdinaryHandsRarelyLoseALabi()
        {
            // 손 빠르기를 가운데 0.35초, 흔들림 0.07초로 두고(보고 바로 떼는 사람) 두 번 놀라 놓치는 비율을 잰다.
            var hand = new SeededRandom(99);
            foreach (int grade in new[] { 1, 2 })
                foreach (var song in CallRules.SongsFor(Instrument.Flute, InstrumentVersionRules.Wood))
                {
                    int lost = 0, startles = 0;
                    const int Tries = 400;
                    for (int n = 0; n < Tries; n++)
                    {
                        var s = new CallSession(CallRules.TemperOf(grade), song, 1, false, new bool[CallRules.Moves], new SeededRandom(n));
                        int here = 0;
                        double look = 0, react = 0.35;
                        for (double t = 0; t < 120 && !s.Arrived && here < CallTraitRules.StartlesToFlee; t += Dt)
                        {
                            look = s.Looking ? look + Dt : 0;
                            var cue = s.Step(Dt, look < react && !s.MustRelease);
                            if (cue == CallCue.Stopped) react = 0.35 + 0.07 * Math.Sqrt(-2 * Math.Log(1 - hand.NextDouble())) * Math.Cos(2 * Math.PI * hand.NextDouble());
                            if (cue == CallCue.Startled) here++;
                        }
                        startles += here;
                        if (here >= CallTraitRules.StartlesToFlee) lost++;
                    }
                    TestContext.WriteLine($"★{grade} {song.Id}: 놀람 {startles / (double)Tries:0.00}번, 놓침 {100.0 * lost / Tries:0.0}%");
                    Assert.Less(lost, Tries * 0.05, song.Id + ": 보통 손이면 낮은 등급을 거의 놓치지 않는다");
                }
        }

        [Test]
        public void LikedSoundIsFasterButOthersStillWork()
        {
            double liked = PlayWell(Session(), out _, out _);
            var other = Session(1, CallRules.OtherSoundSpeed);
            Assert.Greater(PlayWell(other, out _, out _), liked);
            Assert.IsTrue(other.Arrived);
            foreach (var m in MonsterCatalog.All.Values)
            {
                Assert.IsTrue(CallRules.Hears(m, m.LikedInstrument, InstrumentVersionRules.Wood), m.Id + ": 공방을 올리기 전에도 만날 수 있어야 한다");
                Assert.AreEqual(1, CallRules.SoundSpeed(m, CallRules.LikedVersion(m)));
            }
        }

        [Test]
        public void EveryZoneGivesThreeMovesFromAnySpotAndNeverStopsOnTheRoad()
        {
            int routes = 0, crossing = 0, failed = 0, open = 0, bare = 0;
            foreach (HabitatId id in new[] { HabitatId.Glade, HabitatId.Spring, HabitatId.Swamp, HabitatId.Cave })
                for (int zone = 0; zone < 3; zone++)
                {
                    var spec = HabitatCatalog.Zone(id, zone);
                    var layout = HabitatLayout.Generate(spec);
                    var field = new CallField(spec, layout);
                    var random = new SeededRandom(11 + zone);
                    double far = AbilityRules.HearRange(CallRules.RangeFor(BuildingRules.MaxInstrumentGrade), true); // 다 다듬은 악기 + 동료 도움
                    for (int i = 0; i < spec.Spots.Length; i++)
                        for (int k = 0; k < 12; k++)
                        {
                            float x = spec.SpotShow[i].X + 0.5f + (float)((random.NextDouble() * 2 - 1) * far), y = spec.SpotShow[i].Y + 0.5f + (float)((random.NextDouble() * 2 - 1) * far);
                            int cx = (int)Math.Floor(x), cy = (int)Math.Floor(y);
                            if (!spec.Map.Walkable(cx, cy) || layout.IsBlocked(cx, cy)) continue;
                            float sx = spec.SpotShow[i].X + 0.5f, sy = spec.SpotShow[i].Y + 0.3f;
                            float d = CallField.Distance(sx, sy, x, y);
                            if (d > far || d < 1.5f) continue;
                            var r = CallRoutePlanner.Plan(field, spec.Spots[i], sx, sy, i, x, y);
                            routes++;
                            if (r == null) { failed++; continue; }
                            for (int s = 1; s <= CallRules.Moves; s++)
                                Assert.AreNotEqual(CallCover.Hideout, r.Stops[s].Cover);
                            for (int s = 1; s < CallRules.Moves; s++)
                                if (r.Stops[s].Cover == CallCover.Open) { if (id == HabitatId.Cave) bare++; else open++; break; }
                            bool cross = false;
                            foreach (var leg in r.Legs)
                            {
                                Assert.GreaterOrEqual(leg.Length, 2);
                                foreach (var p in leg) if (p.Ground == CallGround.Road) cross = true;
                            }
                            if (cross) crossing++;
                        }
                    if (id == HabitatId.Cave) TestContext.WriteLine($"동굴 {zone}: 버섯 {field.Mushrooms.Count}");
                }
            TestContext.WriteLine($"길 {routes}개, 건넘 {crossing}, 못 옴 {failed}, 숨을 곳 없이 멈춤 {open}, 동굴 맨바닥 {bare}");
            Assert.AreEqual(0, open, "흙길 위에서는 멈추지 않는다");
            Assert.Less(bare, routes / 50, "동굴에서 버섯 없이 멈추는 일은 드물어야 한다");
            Assert.Greater(routes, 300);
            Assert.Less(failed, routes / 50, "길이 없는 경우는 드물어야 한다");
        }

        [TestCase(Instrument.Flute)]
        [TestCase(Instrument.Harp)]
        public void WoodenTunesDifferTheWayTheirLineSays(Instrument instrument)
        {
            var songs = CallRules.SongsFor(instrument, InstrumentVersionRules.Wood);
            Assert.AreEqual(3, songs.Length);
            CallSong warm = songs[0], bouncy = songs[1], night = songs[2];
            Assert.IsTrue(warm.Speed < 1 && warm.Rest > 1, "천천히 오지만 덜 자주 멈춘다");
            Assert.IsTrue(bouncy.Speed > 1 && bouncy.Rest < 1, "빨리 오지만 자주 멈춘다");
            Assert.IsTrue(night.Speed == 1 && night.Rest == 1 && night.Grace > CallRules.GraceSeconds, "손을 뗄 시간만 길다");
            foreach (var s in songs)
            {
                Assert.IsNotNull(s.EffectKey, s.Id);
                Assert.IsTrue(System.Linq.Enumerable.Any(BrambleSong.Logic.Sound.SoundBank.Recordings(), r => r.Key == s.SoundKey), s.Id + ": 소리가 등록되지 않았다");
            }
            Assert.AreSame(warm, CallRules.SongFor(instrument, InstrumentVersionRules.Wood, "festival"), "옛 저장의 가락이 없으면 첫 가락");
            Assert.AreEqual("festival", CallRules.SongFor(instrument, InstrumentVersionRules.Electric, "flute_night").Id, "아직 가락이 없는 소리는 마을 축제");
        }

        [TestCase(Instrument.Flute)]
        [TestCase(Instrument.Harp)]
        public void EveryTuneCanStillBringEveryGrade(Instrument instrument)
        {
            foreach (var song in CallRules.SongsFor(instrument, InstrumentVersionRules.Wood))
                for (int grade = 1; grade <= 6; grade++)
                {
                    var s = new CallSession(CallRules.TemperOf(grade), song, 1, false, new bool[CallRules.Moves], new SeededRandom(grade));
                    double t = PlayWell(s, out _, out _);
                    Assert.IsTrue(s.Arrived, song.Id + " ★" + grade);
                    Assert.Less(t, 40, song.Id + " ★" + grade + ": 너무 오래 걸리면 지루하다");
                }
        }

        [Test]
        public void ToggleKeepsPlayingUntilPressedAgain()
        {
            // 꾹 누르기: 누르는 동안만
            Assert.IsTrue(CallHoldRules.Blowing(false, false, true, true, true));
            Assert.IsFalse(CallHoldRules.Blowing(false, true, false, false, true));
            // 켜고 끄기: 손을 떼도 이어지고, 다시 누르면 꺼진다
            bool on = CallHoldRules.Blowing(true, false, true, true, true);
            Assert.IsTrue(on);
            on = CallHoldRules.Blowing(true, on, false, true, true);
            Assert.IsTrue(on, "계속 누르고 있어도 깜빡이지 않는다");
            on = CallHoldRules.Blowing(true, on, false, false, true);
            Assert.IsTrue(on, "손을 떼도 이어진다");
            Assert.IsFalse(CallHoldRules.Blowing(true, on, true, true, true), "다시 누르면 꺼진다");
            Assert.IsFalse(CallHoldRules.Blowing(true, true, false, false, false), "응원할 때는 꺼진다");
            Assert.IsFalse(CallHoldRules.StaysOn(CallCue.Startled), "놀라 달아난 뒤 한 번만 눌러 다시 부를 수 있다");
            Assert.IsTrue(CallHoldRules.StaysOn(CallCue.Stopped), "멈춤 신호에는 직접 꺼야 한다");
        }

        [Test]
        public void InstrumentKeyCyclesInstrumentAndSoundTogether()
        {
            var save = new SaveData();
            save.OwnedInstruments.Clear();
            save.OwnedInstruments.Add(Instrument.Flute);
            Instrument next;
            Assert.IsFalse(InstrumentCycleRules.Next(save, Instrument.Flute, out next), "나무 피리뿐이면 바꿀 것이 없다");
            save.OwnedInstruments.Add(Instrument.Drum);
            Assert.IsTrue(InstrumentCycleRules.Next(save, Instrument.Flute, out next));
            Assert.AreEqual(Instrument.Drum, next);
            save.SetLevel(BuildingId.Workshop, 2);
            Assert.IsTrue(InstrumentCycleRules.Next(save, Instrument.Flute, out next));
            Assert.AreEqual(Instrument.Flute, next);
            Assert.AreEqual(InstrumentVersionRules.Electric, InstrumentVersionRules.Current(save, Instrument.Flute));
            Assert.IsTrue(InstrumentCycleRules.Next(save, Instrument.Flute, out next));
            Assert.AreEqual(Instrument.Drum, next);
        }
    }
}
