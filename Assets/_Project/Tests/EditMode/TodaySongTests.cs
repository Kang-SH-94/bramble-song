// 역할: "오늘의 노래" 테스트. 하루 한 곡·온종일 효과·보상, 부르기 놀이 두 가지(누구나 따라갈 수 있는지), 바람 나뭇잎 방향, 노래 오르골.
using System;
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class TodaySongTests
    {
        private const double Frame = 1 / 60.0;

        private static SaveData WithSongs()
        {
            var save = new SaveData { Day = 5, Coins = 0 };
            foreach (var id in SongRules.All) save.KnownSongs.Add((int)id);
            return save;
        }

        [Test]
        public void OneSongADayAndTheEffectLastsUntilTheNextDay()
        {
            var save = WithSongs();
            Assert.IsNull(TodaySongRules.Current(save));
            Assert.AreEqual(TodaySongRules.SingCoins, TodaySongRules.Sing(save, SongId.Wind, false));
            Assert.IsTrue(TodaySongRules.Is(save, SongId.Wind));
            Assert.AreEqual(0, TodaySongRules.Sing(save, SongId.Moon, true), "같은 날 다른 노래로 못 바꾼다");
            Assert.IsTrue(TodaySongRules.Is(save, SongId.Wind));
            Assert.AreEqual(TodaySongRules.SingCoins, save.Coins, "멜은 한 번만");
            save.Day++;
            Assert.IsNull(TodaySongRules.Current(save), "다음 날에는 다시 고른다");
            Assert.AreEqual(TodaySongRules.SingCoins + TodaySongRules.GreatCoins, TodaySongRules.Sing(save, SongId.Moon, true));
        }

        [Test]
        public void SongWithoutScoreCannotBeSungAndOldSaveHasNoSong()
        {
            var save = new SaveData { Day = 1 };
            Assert.IsNull(TodaySongRules.Current(save), "옛 저장(새 칸이 0)은 부른 노래가 없다");
            Assert.IsFalse(TodaySongRules.Available(save));
            Assert.AreEqual(0, TodaySongRules.Sing(save, SongId.Wind, true));
            Assert.AreEqual(0, save.TodaySongDay);
        }

        [Test]
        public void PlentyAddsOnlySometimesAndDrawsNoRandomWithoutTheSong()
        {
            var save = WithSongs();
            var a = new SeededRandom(9);
            var b = new SeededRandom(9);
            TodaySongRules.PlentyExtra(save, a);
            Assert.AreEqual(b.NextDouble(), a.NextDouble(), 1e-12, "노래가 없으면 난수를 쓰지 않는다");
            TodaySongRules.Sing(save, SongId.Plenty, false);
            int extra = 0;
            for (int i = 0; i < 2000; i++) extra += TodaySongRules.PlentyExtra(save, a);
            Assert.AreEqual(TodaySongRules.PlentyChance, extra / 2000.0, 0.05);
        }

        [Test]
        public void EchoCallsOncePerDay()
        {
            var save = WithSongs();
            TodaySongRules.Sing(save, SongId.Echo, false);
            Assert.IsTrue(TodaySongRules.EchoReady(save));
            TodaySongRules.MarkEcho(save);
            Assert.IsFalse(TodaySongRules.EchoReady(save));
        }

        [Test]
        public void OrgelIsBoughtOnceAndKept()
        {
            var save = WithSongs();
            save.Coins = GearShopRules.SongOrgelPrice * 2;
            save.ShepherdExp = 99999;
            Assert.IsFalse(TodaySongRules.HasOrgel(save));
            Assert.AreEqual(BuyResult.Bought, GearShopRules.Buy(save, ShopItem.SongOrgel));
            Assert.IsTrue(TodaySongRules.HasOrgel(save));
            Assert.AreEqual(GearShopRules.SongOrgelPrice, save.Coins);
            save.Day += 30;
            Assert.IsTrue(TodaySongRules.HasOrgel(save));
            Assert.AreEqual(BuyResult.AlreadyOwned, GearShopRules.Buy(save, ShopItem.SongOrgel));
        }

        [Test]
        public void SongTablesFitTheirBeats()
        {
            foreach (var id in SongRules.All)
            {
                var s = SingBook.Of(id);
                double seconds = s.Beats * s.SecondsPerBeat;
                Assert.That(seconds, Is.InRange(9, 14), id + " 길이(초)");
                Assert.GreaterOrEqual(s.Chords.Length * 4, s.Beats - 2, id + " 화음 마디 수");
                Assert.AreEqual(s.Style == SingStyle.Breath, s.Breaths.Length > 0, id + " 숨 자리");
                for (int i = 1; i < s.Breaths.Length; i++)
                    Assert.GreaterOrEqual((s.Breaths[i].At - s.Breaths[i - 1].End) * s.SecondsPerBeat, 0.4, id + " 숨 쉴 틈이 너무 짧다");
            }
        }

        [Test]
        public void PitchPathMovesOneLaneAtATime()
        {
            // 두 칸을 이어 옮기는 곳이 너무 어려웠다(사용자 지적 12-26).
            foreach (var id in SongRules.All)
            {
                var s = SingBook.Of(id);
                if (s.Style != SingStyle.Pitch) continue;
                var lanes = SingPitchGame.BuildLanes(s);
                bool moves = false;
                for (int i = 1; i < lanes.Length; i++)
                {
                    Assert.LessOrEqual(Math.Abs(lanes[i] - lanes[i - 1]), 1, id + " " + i + "번 자리");
                    moves |= lanes[i] != lanes[i - 1];
                }
                Assert.IsTrue(moves, id + " 길이 평평하다");
            }
        }

        [Test]
        public void SlowHandsStillSingWell([Values(0.0, 0.2)] double delay)
        {
            foreach (var id in SongRules.All)
            {
                var game = Play(id, delay, false);
                Assert.IsTrue(game.Great, id + " 반응이 " + delay + "초 늦은 사람: " + game.Score.ToString("0.00"));
            }
        }

        [Test]
        public void DemoSingsWellAndDoingNothingDoesNot()
        {
            foreach (var id in SongRules.All)
            {
                Assert.Greater(Play(id, 0, true).Score, 0.9, id + " 시범");
                Assert.IsFalse(Idle(id).Great, id + " 가만히 있기");
            }
        }

        [Test]
        public void LeavingThePathSingsAnotherNoteInsteadOfSilence()
        {
            var s = SingBook.Of(SongId.Wind);
            var game = new SingPitchGame(s);
            int away = game.Y >= SingPitchGame.LaneCount / 2 ? -1 : 1;
            for (double t = 0; t < 1.2; t += Frame)
            {
                if (t < Frame) game.Press(away);
                game.Update(t / s.SecondsPerBeat, Frame, false);
            }
            Assert.IsTrue(game.OffMelody);
            Assert.AreEqual(away, Math.Sign(game.OffSteps));
        }

        [Test]
        public void VoiceGlidesWhileHeldAndStopsWhereReleased()
        {
            // 한 칸씩 움직이면 끊겨서 맞추기 어렵다는 지적(12-26): 누르는 동안 이어서 움직이고 떼면 칸 사이라도 멈춘다.
            var g = new SingPitchGame(SingBook.Of(SongId.Wind));
            double before = g.Y;
            g.Press(1);
            for (int i = 0; i < 40; i++)
            {
                g.Update(-3, Frame, false);
                Assert.Greater(g.Y, before, "누르는 동안 매 프레임 움직인다");
                Assert.Less(g.Y - before, 0.06, "한 프레임에 뛰지 않는다");
                before = g.Y;
            }
            g.Release(1);
            for (int i = 0; i < 30; i++) g.Update(-3, Frame, false);
            Assert.Less(g.Y - before, 0.15, "떼면 바로 멈춘다");
            double rest = g.Y;
            for (int i = 0; i < 60; i++) g.Update(-3, Frame, false);
            Assert.AreEqual(rest, g.Y, 0.001, "멈춘 자리에서 저절로 움직이지 않는다");
        }

        [Test]
        public void ReleasingOneOfTwoKeysKeepsTheOtherMoving()
        {
            var g = new SingPitchGame(SingBook.Of(SongId.Wind));
            g.Press(1);
            g.Press(-1);
            Assert.AreEqual(-1, g.Held, "나중에 누른 쪽");
            g.Release(-1);
            Assert.AreEqual(1, g.Held);
            g.Release(1);
            Assert.AreEqual(0, g.Held);
        }

        [Test]
        public void VoiceTurnsBackWithoutJumpingInPitch()
        {
            // 길을 벗어났다 돌아올 때 음이 계단처럼 바뀌지 않아야 한다. 가락과 바꿔 부르는 순간에도 거의 같은 음이다.
            foreach (var id in new[] { SongId.Wind, SongId.Echo })
            {
                var s = SingBook.Of(id);
                var g = new SingPitchGame(s);
                double last = 0;
                bool left = false, back = false;
                for (double t = 0; !g.Done(t / s.SecondsPerBeat); t += Frame)
                {
                    double beat = t / s.SecondsPerBeat, gap = g.HeightAt(beat) - g.Y;
                    int want = t < 1.2 ? (g.Y > 2 ? -1 : 1) : Math.Abs(gap) > 0.2 ? Math.Sign(gap) : 0;
                    if (want != g.Held) { g.ReleaseAll(); if (want != 0) g.Press(want); }
                    g.Update(beat, Frame, false);
                    left |= g.OffMelody;
                    back |= left && !g.OffMelody;
                    Assert.Less(Math.Abs(g.OffSteps - last), 0.6, id + " " + t.ToString("0.00") + "초");
                    last = g.OffSteps;
                }
                Assert.IsTrue(left && back, id + " 벗어났다가 가락으로 돌아온다");
            }
        }

        [Test]
        public void SlidingPitchPassesThroughTheScale()
        {
            Assert.AreEqual(76, SingBook.SlideInScale(72, 2), 1e-9);
            Assert.AreEqual(73, SingBook.SlideInScale(72, 0.5), 1e-9);
            Assert.AreEqual(70, SingBook.SlideInScale(72, -1.5), 1e-9);
        }

        [Test]
        public void ScaleShiftStaysInTheScale()
        {
            Assert.AreEqual(76, SingBook.ShiftInScale(72, 2));
            Assert.AreEqual(69, SingBook.ShiftInScale(72, -2));
            Assert.AreEqual(84, SingBook.ShiftInScale(72, 7));
            Assert.AreEqual(60, SingBook.ShiftInScale(72, -7));
            Assert.AreEqual(72, SingBook.ShiftInScale(71, 1));
        }

        [Test]
        public void ReleaseAllLetsGoOfKeys()
        {
            var pitch = new SingPitchGame(SingBook.Of(SongId.Wind));
            pitch.Press(1);
            pitch.ReleaseAll();
            Assert.AreEqual(0, pitch.Held);
            var breath = new SingBreathGame(SingBook.Of(SongId.Moon));
            breath.SetHold(true);
            breath.ReleaseAll();
            Assert.IsFalse(breath.Holding);
        }

        [Test]
        public void LeavesFlyTowardTheLabiInEveryDirectionAndStopNearby()
        {
            // 대각선이 안 보여 애매하다는 지적(12-26): 여덟 방향 모두 잎이 모인 쪽이 라비 쪽이어야 한다.
            for (int k = 0; k < 8; k++)
            {
                double a = k * Math.PI / 4;
                float dx = (float)Math.Cos(a) * 12, dy = (float)Math.Sin(a) * 12, sx = 0, sy = 0;
                for (int i = 0; i < WindLeafRules.Count; i++)
                {
                    float x, y, angle, alpha;
                    WindLeafRules.Leaf(i, 3.3f, dx, dy, 0f, out x, out y, out angle, out alpha);
                    Assert.LessOrEqual(Math.Sqrt(x * x + y * y), WindLeafRules.Far + 0.6, "잎은 목동 곁에만");
                    sx += x;
                    sy += y;
                }
                double diff = Math.Atan2(sy, sx) - a;
                diff = Math.Atan2(Math.Sin(diff), Math.Cos(diff));
                Assert.Less(Math.Abs(diff), 0.2, k + "번 방향");
            }
            float nx, ny, nAngle, nAlpha;
            WindLeafRules.Leaf(2, 1, 1.5f, 1.5f, 0f, out nx, out ny, out nAngle, out nAlpha);
            Assert.AreEqual(0f, nAlpha, "가까우면 멈춘다");
        }

        [Test]
        public void WindHidesTheNameOfALabiNeverMet()
        {
            var save = new SaveData();
            Assert.AreEqual(WindTell.Quiet, WindLeafRules.TellOf(save, null));
            Assert.AreEqual(WindTell.NewLabi, WindLeafRules.TellOf(save, "fox"));
            save.Dex.Add(new DexEntry { SpeciesId = "fox", Caught = false });
            Assert.AreEqual(WindTell.NewLabi, WindLeafRules.TellOf(save, "fox"), "보기만 한 라비");
            save.Dex[0].Caught = true;
            Assert.AreEqual(WindTell.KnownLabi, WindLeafRules.TellOf(save, "fox"));
        }

        // 화면에 보이는 길·칸을 보고 delay초 늦게 따라 누르는 사람.
        private static SingGame Play(SongId id, double delay, bool auto)
        {
            var s = SingBook.Of(id);
            double lag = delay / s.SecondsPerBeat;
            if (s.Style == SingStyle.Pitch)
            {
                var g = new SingPitchGame(s);
                for (double t = -1; !g.Done(t / s.SecondsPerBeat); t += Frame)
                {
                    double beat = t / s.SecondsPerBeat;
                    if (!auto)
                    {
                        // 길이 목소리보다 위에 보이면 위로, 아래에 보이면 아래로 누르고 닿으면 뗀다(보고 누르는 사람)
                        double gap = g.HeightAt(Math.Max(0, beat - lag)) - g.Y;
                        if (g.Held == 0 ? Math.Abs(gap) > 0.3 : gap * g.Held < 0.05)
                        {
                            int d = g.Held == 0 ? Math.Sign(gap) : 0;
                            g.ReleaseAll();
                            if (d != 0) g.Press(d);
                        }
                    }
                    g.Update(beat, Frame, auto);
                }
                return g;
            }
            var b = new SingBreathGame(s);
            for (double t = -1; !b.Done(t / s.SecondsPerBeat); t += Frame)
            {
                double beat = t / s.SecondsPerBeat;
                if (!auto) b.SetHold(b.PhraseAt(beat - lag) >= 0);
                b.Update(beat, Frame, auto);
            }
            return b;
        }

        private static SingGame Idle(SongId id)
        {
            var s = SingBook.Of(id);
            var p = s.Style == SingStyle.Pitch ? new SingPitchGame(s) : null;
            var b = p == null ? new SingBreathGame(s) : null;
            for (double t = 0; t < s.Beats * s.SecondsPerBeat; t += Frame)
            {
                if (p != null) p.Update(t / s.SecondsPerBeat, Frame, false);
                else b.Update(t / s.SecondsPerBeat, Frame, false);
            }
            return p != null ? (SingGame)p : b;
        }
    }
}
