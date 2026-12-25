using NUnit.Framework;
using UnityEngine;

namespace DartsProCareer.Tests
{
    public class ScoringAndCareerTests
    {
        [Test]
        public void SectorOrderMatchesSteelTipBoard()
        {
            CollectionAssert.AreEqual(
                new[] { 20,1,18,4,13,6,10,15,2,17,3,19,7,16,8,11,14,9,12,5 },
                DartboardDimensions.Order);
        }

        [Test]
        public void ScoringUsesRealBoardPosition()
        {
            Assert.AreEqual("T20", DartboardScoring.ScoreAt(0f, 0.1034f).label);
            Assert.AreEqual(60, DartboardScoring.ScoreAt(0f, 0.1034f).value);
            Assert.AreEqual("Bull", DartboardScoring.ScoreAt(0f, 0f).label);
            Assert.AreEqual(25, DartboardScoring.ScoreAt(0f, 0.012f).value);
            // Sector 1 is clockwise (to the player's right) of 20, sector 5
            // to the left: scoring must not be mirrored.
            Vector2 one = DartboardScoring.TargetCoords("S1");
            Vector2 five = DartboardScoring.TargetCoords("S5");
            Assert.Greater(one.x, 0f);
            Assert.Less(five.x, 0f);
            Assert.AreEqual("S1", DartboardScoring.ScoreAt(one.x, one.y).label);
            Assert.AreEqual("S5", DartboardScoring.ScoreAt(five.x, five.y).label);
            Assert.AreEqual(0, DartboardScoring.ScoreAt(0f, 0.30f).value);
        }

        [Test]
        public void CheckoutRoutesAreValid()
        {
            Assert.AreEqual("T20 T20 Bull", DartboardScoring.CheckoutSuggestion(170, 3));
            Assert.AreEqual("D16", DartboardScoring.CheckoutSuggestion(32, 1));
            Assert.AreEqual("", DartboardScoring.CheckoutSuggestion(169, 3));
            Assert.AreEqual("", DartboardScoring.CheckoutSuggestion(170, 2));
        }

        [Test]
        public void BustCancelsWholeVisit()
        {
            var profile = new CareerProfile(); profile.Normalize();
            var session = CareerLogic.NewCareerMatch(profile);
            session.playerScore = 40; session.visitStartScore = 40;
            var outcome = CareerLogic.ApplyDart(profile, session, true,
                DartboardScoring.ScoreAt(0f, 0.1034f)); // T20 = 60 > 40
            Assert.IsTrue(outcome.bust);
            Assert.AreEqual(40, session.playerScore);
            Assert.IsFalse(session.playerTurn);
        }

        [Test]
        public void DoubleOutCheckoutEndsLeg()
        {
            var profile = new CareerProfile(); profile.Normalize();
            var session = CareerLogic.NewCareerMatch(profile);
            session.playerScore = 32; session.visitStartScore = 32;
            Vector2 d16 = DartboardScoring.TargetCoords("D16");
            var outcome = CareerLogic.ApplyDart(profile, session, true,
                DartboardScoring.ScoreAt(d16.x, d16.y));
            Assert.IsTrue(outcome.checkout);
            Assert.AreEqual(1, session.playerLegs);
        }

        [Test]
        public void NormalizeRepairsCorruptProfile()
        {
            var profile = new CareerProfile
            {
                level = -5, credits = -100, quality = 99,
                equippedDartKey = "target-littler-prodigy@24",
                equippedFlight = "does-not-exist"
            };
            profile.attributes.accuracy = float.NaN;
            profile.Normalize();
            Assert.AreEqual(1, profile.level);
            Assert.AreEqual(0, profile.credits);
            Assert.AreEqual(2, profile.quality);
            Assert.AreEqual("club-brass@22", profile.equippedDartKey);
            Assert.AreEqual("flight-standard", profile.equippedFlight);
            Assert.IsFalse(float.IsNaN(profile.attributes.accuracy));
        }

        [Test]
        public void FinishSessionRequiresFinishedSession()
        {
            var profile = new CareerProfile(); profile.Normalize();
            var session = CareerLogic.NewCareerMatch(profile);
            var notes = CareerLogic.FinishSession(profile, session);
            Assert.AreEqual(0, notes.Count);
            Assert.AreEqual(0, profile.stats.matches);
        }
    }
}
