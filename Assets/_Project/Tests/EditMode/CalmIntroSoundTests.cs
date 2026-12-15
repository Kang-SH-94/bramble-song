// 역할: 준비 박 소리 고르기(GestureRules.UsesChordIntro) 테스트. 붙이는 곳: 없음(EditMode 테스트).
using BrambleSong.Logic;
using NUnit.Framework;

namespace BrambleSong.Tests
{
    public class CalmIntroSoundTests
    {
        [Test]
        public void Gesture_mode_without_backing_counts_in_without_long_chords()
        {
            // 버그: 반주를 끈 몸짓 방식인데도 준비 박을 곡 첫 화음(길게 울림)으로 세어, 연습에 들어갈 때 거슬리고 오래 남았다.
            if (!GestureRules.BackingEnabled) Assert.IsFalse(GestureRules.UsesChordIntro(CalmStyle.GestureAnswer));
            else Assert.IsTrue(GestureRules.UsesChordIntro(CalmStyle.GestureAnswer));
        }

        [Test]
        public void Lanes_mode_keeps_chord_intro()
        {
            Assert.IsTrue(GestureRules.UsesChordIntro(CalmStyle.Lanes));
        }
    }
}
