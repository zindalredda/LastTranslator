using System.Collections.Generic;
using LastTranslator.Core;
using LastTranslator.Core.Glyphs;
using NUnit.Framework;

namespace LastTranslator.Tests
{
    /// <summary>
    /// 엔딩 조건표 "예시 플레이" 다섯 루트를 그대로 검증한다.
    /// Window → General → Test Runner → EditMode → Run All.
    /// 조건표를 바꾸면 이 테스트도 같이 고친다.
    /// </summary>
    public sealed class EndingResolverTests
    {
        static GameState Route(int res, int anchor, int trust, int distortion = 0, int refusal = 0,
                               int fatherBond = 0, bool heardThree = false, bool jianNamed = false) =>
            new GameState
            {
                Resonance = res, Anchor = anchor, Trust = trust,
                DistortionCount = distortion, RefusalCount = refusal,
                FatherBond = fatherBond, HeardThreeMeaning = heardThree, JianNamed = jianNamed,
            };

        [Test] public void Balanced_OpensTrueEnding()
        {
            var s = Route(res: 11, anchor: 16, trust: 3, fatherBond: 4, heardThree: true);
            Assert.AreEqual(15, s.Ego);
            Assert.AreEqual(ForcedResult.None, EndingResolver.CheckForced(s));
            Assert.IsTrue(EndingResolver.IsOpen(s, Ending.E));
        }

        [Test] public void MissedFather_LocksE_OpensA()
        {
            var s = Route(res: 8, anchor: 9, trust: 2, fatherBond: 2);
            Assert.AreEqual(11, s.Ego);
            Assert.IsFalse(EndingResolver.IsOpen(s, Ending.E));
            Assert.IsTrue(EndingResolver.IsOpen(s, Ending.A));
        }

        [Test] public void Immersion_WithoutJian_ForcedB()
        {
            var s = Route(res: 17, anchor: 7, trust: 1);
            Assert.AreEqual(0, s.Ego);
            Assert.AreEqual(ForcedResult.EndingB, EndingResolver.CheckForced(s));
        }

        [Test] public void Immersion_WithJian_RecoversTo6_OpensABC()
        {
            var s = Route(res: 17, anchor: 7, trust: 1, jianNamed: true);
            Assert.AreEqual(ForcedResult.JianRescue, EndingResolver.CheckForced(s));
            s.Anchor = EndingResolver.AnchorAfterRescue(s);
            Assert.AreEqual(6, s.Ego);
            CollectionAssert.AreEquivalent(new List<Ending> { Ending.A, Ending.B, Ending.C },
                                           EndingResolver.OpenEndings(s));
        }

        [Test] public void Political_OpensD_Collision()
        {
            var s = Route(res: 3, anchor: 10, trust: 14, distortion: 3);
            Assert.AreEqual(17, s.Ego);
            Assert.IsFalse(EndingResolver.IsOpen(s, Ending.A));
            Assert.IsTrue(EndingResolver.IsOpen(s, Ending.D));
            Assert.IsTrue(EndingResolver.IsDCollision(s));
        }

        [Test] public void Refusal_ForcedC()
        {
            var s = Route(res: 2, anchor: 9, trust: -4, refusal: 3);
            Assert.AreEqual(ForcedResult.EndingC, EndingResolver.CheckForced(s));
        }

        [Test] public void EgoBands_MatchTable()
        {
            Assert.AreEqual(EgoBand.Danger, Bands.Ego(5));
            Assert.AreEqual(EgoBand.Shaky, Bands.Ego(6));
            Assert.AreEqual(EgoBand.Shaky, Bands.Ego(12));
            Assert.AreEqual(EgoBand.Stable, Bands.Ego(13));
        }

        [Test] public void Harmony_IsOnlyUtteranceWithTwoPlaces()
        {
            var harmony = new Utterance
            {
                Cores = { CoreGlyph.Different, CoreGlyph.Gather },
                Places = { Place.Here, Place.Near },
            };
            Assert.IsTrue(harmony.IsHarmony);
            Assert.AreEqual("", harmony.Validate());

            var invalid = new Utterance { Cores = { CoreGlyph.Light }, Places = { Place.Here, Place.Near } };
            Assert.AreNotEqual("", invalid.Validate());
        }

        [Test] public void Chapter2FirstMessage_FormatsLikeBible()
        {
            var u = new Utterance
            {
                Cores = { CoreGlyph.End }, Places = { Place.All },
                Flow = Flow.Approach, Intensity = 4, Tone = Tone.Pain,
            };
            Assert.AreEqual("[끝남] + 자리: 모두 + 흐름: 다가옴 + 세기 4 + 결: 아픔", u.ToString());
        }
    }
}
