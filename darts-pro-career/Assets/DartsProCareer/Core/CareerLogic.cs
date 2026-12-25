using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DartsProCareer
{
    public static class SaveSystem
    {
        static string PathFile => Path.Combine(Application.persistentDataPath, "darts-pro-career.json");
        static string BackupFile => PathFile + ".bak";

        static CareerProfile TryLoad(string path)
        {
            if (!File.Exists(path)) return null;
            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;
            var profile = JsonUtility.FromJson<CareerProfile>(json);
            if (profile == null) return null;
            profile.Normalize();
            return profile;
        }

        public static CareerProfile Load()
        {
            // Main save first, then the last known-good backup, so a crash or
            // a truncated write never wipes a career.
            foreach (string path in new[] { PathFile, BackupFile })
            {
                try
                {
                    var profile = TryLoad(path);
                    if (profile != null) return profile;
                }
                catch (Exception e) { Debug.LogWarning("Save load failed (" + path + "): " + e.Message); }
            }
            var fresh = new CareerProfile(); fresh.Normalize(); return fresh;
        }

        public static void Save(CareerProfile profile)
        {
            if (profile == null) return;
            try
            {
                profile.Normalize();
                Directory.CreateDirectory(Application.persistentDataPath);
                string tmp = PathFile + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(profile, true));
                if (File.Exists(PathFile))
                {
                    // Atomic replace keeps the previous save as .bak.
                    try { File.Replace(tmp, PathFile, BackupFile); return; }
                    catch (Exception) { /* fall through to the portable path */ }
                    File.Copy(PathFile, BackupFile, true);
                    File.Delete(PathFile);
                }
                File.Move(tmp, PathFile);
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }

        public static void Delete()
        {
            foreach (string path in new[] { PathFile, BackupFile, PathFile + ".tmp" })
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }
    }

    public struct DartOutcome
    {
        public string message;
        public bool visitEnded, legEnded, matchEnded, bust, checkout;
        public int checkoutValue;
    }

    public static class CareerLogic
    {
        public static int XpForLevel(int level) => Mathf.RoundToInt(120f * Mathf.Pow(Mathf.Max(1, level), 1.28f));

        public static List<string> AddXp(CareerProfile profile, int amount)
        {
            var notes = new List<string>();
            profile.xp += Mathf.Max(0, amount);
            while (profile.xp >= XpForLevel(profile.level))
            {
                profile.xp -= XpForLevel(profile.level);
                profile.level++;
                profile.skillPoints += 2;
                notes.Add("Nowy poziom " + profile.level + " (+2 pkt rozwoju)");
                Unlock(profile, "level10", profile.level >= 10, notes);
            }
            return notes;
        }

        public static void Unlock(CareerProfile profile, string id, bool condition, List<string> notes)
        {
            if (!condition || profile.achievements.Contains(id)) return;
            profile.achievements.Add(id);
            notes?.Add("Osiągnięcie: " + AchievementName(id));
        }
        public static string AchievementName(string id)
        {
            switch (id)
            {
                case "first-win": return "Pierwsza wygrana";
                case "first-180": return "Pierwsze 180";
                case "checkout100": return "Finish 100+";
                case "avg70": return "Średnia 70+";
                case "division3": return "Liga Wojewódzka";
                case "pro-tour": return "Pro Tour";
                case "world-title": return "Mistrz świata";
                case "collector": return "Kolekcjoner";
                case "training-master": return "Mistrz treningu";
                case "level10": return "Poziom 10";
                default: return id;
            }
        }

        public static MatchSession NewCareerMatch(CareerProfile profile, bool friendly = false, int startScore = 501, bool tournament = false)
        {
            var division = Catalog.Divisions[profile.divisionIndex];
            var rng = new System.Random(profile.season * 1000 + profile.stats.matches * 37 + profile.divisionIndex * 101);
            string opponent = division.opponents[rng.Next(division.opponents.Length)];
            return new MatchSession {
                kind = friendly ? SessionKind.Friendly : SessionKind.Career,
                mode = friendly ? "friendly" : "career",
                title = division.name,
                opponentName = opponent,
                venue = division.venue,
                opponentAverage = division.opponentAverage,
                opponentCheckout = division.checkoutPercent,
                legsToWin = tournament ? 3 : friendly ? 3 : division.legsToWin,
                startScore = startScore,
                setsToWin = tournament ? 2 : 1,
                reward = friendly ? Mathf.RoundToInt(division.reward * 0.45f) : division.reward,
                xpReward = friendly ? Mathf.RoundToInt(division.xp * 0.5f) : division.xp,
                promotionPoints = friendly ? 0 : division.promotionPoints,
                playerScore = startScore, opponentScore = startScore,
                playerTurn = true, legStarterPlayer = true, visitStartScore = startScore,
                lastMessage = "Twój rzut. Celuj analogiem, ustaw moc i rzuć."
            };
        }

        public static MatchSession NewTraining(CareerProfile profile, string trainingId, bool daily = false)
        {
            var def = Catalog.TrainingById(trainingId);
            return new MatchSession {
                kind = SessionKind.Training,
                mode = daily ? "daily" : def.id,
                title = daily ? "Wyzwanie dnia" : def.name,
                opponentName = def.name,
                venue = "Centrum treningowe",
                legsToWin = 0,
                reward = daily ? 60 : def.reward,
                xpReward = daily ? 55 : def.xp,
                playerScore = def.id == "checkout121" ? 121 : 0,
                opponentScore = 0,
                maxDarts = def.darts,
                playerTurn = true,
                visitStartScore = def.id == "checkout121" ? 121 : 0,
                lastMessage = def.description
            };
        }

        public static string TrainingTarget(MatchSession session)
        {
            string id = session.mode == "daily" ? "grouping" : session.mode;
            switch (id)
            {
                case "doubles":
                case "focus":
                    string[] doubles = { "D20","D16","D10","D8","D12","D18" };
                    return doubles[Mathf.Clamp(session.targetIndex, 0, doubles.Length - 1)];
                case "clock":
                    return "S" + Mathf.Clamp(session.targetIndex + 1, 1, 12);
                case "bull": return "Bull";
                case "checkout121":
                    string route = DartboardScoring.CheckoutSuggestion(session.playerScore, Mathf.Max(1, 3 - session.visitValues.Count));
                    return string.IsNullOrEmpty(route) ? "T20" : route.Split(' ')[0];
                default: return "T20";
            }
        }

        public static DartOutcome ApplyDart(CareerProfile profile, MatchSession session, bool isPlayer, DartScore score)
        {
            if (session == null || session.finished)
                return new DartOutcome { message = "", visitEnded = true };
            return session.kind == SessionKind.Training
                ? ApplyTrainingDart(profile, session, score)
                : ApplyMatchDart(profile, session, isPlayer, score);
        }

        static DartOutcome ApplyMatchDart(CareerProfile profile, MatchSession session, bool isPlayer, DartScore score)
        {
            var outcome = new DartOutcome();
            int remaining = isPlayer ? session.playerScore : session.opponentScore;
            int after = remaining - score.value;
            bool bust = after < 0 || after == 1 || (after == 0 && !score.isDouble);
            bool checkout = after == 0 && score.isDouble;

            if (isPlayer)
            {
                profile.stats.darts++; session.playerDarts++; session.playerLegDarts++;
                if (session.playerLegDarts <= 9) { profile.stats.first9Darts++; if (!bust) profile.stats.first9Points += score.value; }
                // One checkout attempt per visit, not per dart.
                if (session.visitValues.Count == 0 && remaining <= 170 &&
                    DartboardScoring.CheckoutSuggestion(remaining, 3) != "")
                    profile.stats.checkoutAttempts++;
                if (score.bounce) profile.stats.bounceOuts++;
            }
            else { session.opponentDarts++; session.opponentLegDarts++; }

            session.visitLabels.Add(bust ? "BUST" : score.label);
            session.visitValues.Add(bust ? 0 : score.value);

            if (bust)
            {
                // Whole visit is cancelled, as in real 501 double-out.
                int visitBefore = session.VisitTotal - (bust ? 0 : score.value);
                int restored = session.visitStartScore;
                if (isPlayer)
                {
                    session.playerScore = restored;
                    session.playerPoints -= visitBefore;
                    profile.stats.points -= visitBefore;
                    // First-9 points from this cancelled visit must not count.
                    int visitDartsBefore = session.visitValues.Count - 1;
                    if (session.playerLegDarts - visitDartsBefore <= 9)
                        profile.stats.first9Points = Mathf.Max(0, profile.stats.first9Points - visitBefore);
                    RecordVisitStats(profile, session);
                }
                else { session.opponentScore = restored; session.opponentPoints -= visitBefore; }
                outcome.bust = true; outcome.visitEnded = true;
                outcome.message = "Bust. Cała wizyta anulowana.";
                EndVisit(session, isPlayer);
                return outcome;
            }

            if (isPlayer) { session.playerScore = after; session.playerPoints += score.value; profile.stats.points += score.value; }
            else { session.opponentScore = after; session.opponentPoints += score.value; }

            if (checkout)
            {
                outcome.checkout = true; outcome.legEnded = true; outcome.visitEnded = true;
                outcome.checkoutValue = remaining;
                int legDarts = isPlayer ? session.playerLegDarts : 0;
                if (isPlayer) RecordVisitStats(profile, session);
                if (isPlayer)
                {
                    session.playerLegs++; profile.stats.legsWon++; profile.stats.checkoutHits++;
                    profile.stats.highestCheckout = Mathf.Max(profile.stats.highestCheckout, remaining);
                    if (legDarts > 0 && (profile.stats.bestLegDarts < 0 || legDarts < profile.stats.bestLegDarts))
                        profile.stats.bestLegDarts = legDarts;
                }
                else { session.opponentLegs++; profile.stats.legsLost++; }
                outcome.message = (isPlayer ? "Checkout " : "Rywal kończy lega: ") + remaining + ".";
                if ((isPlayer ? session.playerLegs : session.opponentLegs) >= session.legsToWin)
                {
                    if (isPlayer) session.playerSets++; else session.opponentSets++;
                    if ((isPlayer ? session.playerSets : session.opponentSets) >= session.setsToWin)
                    {
                        session.finished = true; session.playerWon = isPlayer; outcome.matchEnded = true;
                    }
                    else
                    {
                        session.playerLegs = 0; session.opponentLegs = 0;
                        outcome.message += " Set " + session.playerSets + ":" + session.opponentSets + ".";
                        ResetLeg(session);
                    }
                }
                else ResetLeg(session);
                return outcome;
            }

            outcome.message = score.label + " · zostało " + after + ".";
            if (session.visitValues.Count >= 3)
            {
                outcome.visitEnded = true;
                int total = session.VisitTotal;
                if (isPlayer)
                {
                    RecordVisitStats(profile, session);
                    outcome.message = "Wizyta " + total + ".";
                }
                EndVisit(session, isPlayer);
            }
            return outcome;
        }

        static void RecordVisitStats(CareerProfile profile, MatchSession session)
        {
            int total = session.VisitTotal;
            profile.stats.visits++;
            if (total >= 100) profile.stats.visits100++;
            if (total >= 140) profile.stats.visits140++;
            if (total == 180) profile.stats.count180++;
        }

        static void EndVisit(MatchSession session, bool wasPlayer)
        {
            session.visitLabels.Clear(); session.visitValues.Clear();
            session.playerTurn = !wasPlayer;
            session.visitStartScore = session.playerTurn ? session.playerScore : session.opponentScore;
        }

        static void ResetLeg(MatchSession session)
        {
            session.playerScore = session.startScore; session.opponentScore = session.startScore;
            session.playerLegDarts = 0; session.opponentLegDarts = 0;
            session.legStarterPlayer = !session.legStarterPlayer;
            session.playerTurn = session.legStarterPlayer;
            session.visitLabels.Clear(); session.visitValues.Clear();
            session.visitStartScore = session.startScore;
        }

        static DartOutcome ApplyTrainingDart(CareerProfile profile, MatchSession session, DartScore score)
        {
            var outcome = new DartOutcome();
            string id = session.mode == "daily" ? "grouping" : session.mode;
            string target = TrainingTarget(session);
            session.dartsThrown++; session.playerDarts++;
            session.visitLabels.Add(score.label); session.visitValues.Add(score.value);
            if (score.bounce) profile.stats.bounceOuts++;

            bool hit = false;
            int gained = score.value;
            switch (id)
            {
                case "grouping":
                case "stability":
                case "power":
                    hit = score.label == "T20";
                    gained = score.value + (hit ? 20 : 0);
                    break;
                case "doubles":
                case "focus":
                    hit = score.label == target;
                    gained = hit ? 50 : score.value / 2;
                    if (hit) session.targetIndex++;
                    break;
                case "bull":
                    hit = score.value >= 25;
                    gained = score.value;
                    break;
                case "clock":
                    hit = score.baseValue == session.targetIndex + 1 && score.multiplier == 1;
                    gained = hit ? 30 : 0;
                    if (hit) session.targetIndex++;
                    break;
                case "checkout121":
                    int after = session.playerScore - score.value;
                    bool bust = after < 0 || after == 1 || (after == 0 && !score.isDouble);
                    if (bust)
                    {
                        // Bust cancels the whole visit (double-out rules):
                        // revert this visit's training points and end it.
                        int visitGained = 0;
                        for (int i = 0; i < session.visitValues.Count - 1; i++)
                            visitGained += session.visitValues[i];
                        session.trainingScore = Mathf.Max(0, session.trainingScore - visitGained);
                        session.playerScore = session.visitStartScore;
                        gained = 0; outcome.bust = true; outcome.visitEnded = true;
                        outcome.message = "Bust. Wizyta anulowana, wracasz do " + session.playerScore + ".";
                    }
                    else
                    {
                        session.playerScore = after; gained = score.value;
                        hit = after == 0;
                        if (hit) { gained += 121; outcome.checkout = true; }
                    }
                    break;
                default:
                    hit = score.value >= 60;
                    break;
            }
            if (hit) session.trainingHits++;
            session.trainingScore += gained;
            if (string.IsNullOrEmpty(outcome.message))
                outcome.message = score.label + " · trening " + session.trainingScore + " pkt.";

            bool targetDone = (id == "doubles" || id == "focus") && session.targetIndex >= 6
                           || id == "clock" && session.targetIndex >= 12
                           || id == "checkout121" && session.playerScore == 0;
            if (session.dartsThrown >= session.maxDarts || targetDone)
            {
                session.finished = true; session.playerWon = true;
                outcome.matchEnded = true; outcome.visitEnded = true;
            }
            else if (session.visitValues.Count >= 3 || outcome.bust)
            {
                outcome.visitEnded = true;
                session.visitLabels.Clear(); session.visitValues.Clear();
                session.visitStartScore = session.playerScore;
            }
            return outcome;
        }

        public static List<string> FinishSession(CareerProfile profile, MatchSession session)
        {
            var notes = new List<string>();
            if (session == null || !session.finished || session.rewardsGranted) return notes;
            session.rewardsGranted = true;
            if (session.kind == SessionKind.Training)
            {
                string id = session.mode == "daily" ? "grouping" : session.mode;
                var def = Catalog.TrainingById(id);
                float ratio = TrainingRatio(session);
                int credits = Mathf.RoundToInt(session.reward * (0.45f + ratio * 0.85f));
                int xp = Mathf.RoundToInt(session.xpReward * (0.55f + ratio * 0.75f));
                profile.credits += credits;
                profile.stats.trainings++;
                profile.stats.trainingPoints += session.trainingScore;
                int count = profile.TrainingCount(id) + 1;
                profile.SetTrainingCount(id, count);
                if (session.trainingScore > profile.TrainingBest(id)) profile.SetTrainingBest(id, session.trainingScore);
                notes.Add("+" + credits + " kredytów, +" + xp + " XP");
                if (count % 3 == 0 && profile.attributes.Add(def.attributeId, 1f))
                    notes.Add("Trening podnosi atrybut: " + AttributeName(def.attributeId) + " +1");
                if (session.mode == "daily") { profile.dailyDone = true; profile.dailyDate = DateTime.Now.ToString("yyyy-MM-dd"); }
                notes.AddRange(AddXp(profile, xp));
                Unlock(profile, "training-master", profile.stats.trainings >= 10, notes);
                profile.history.Insert(0, def.name + ": " + session.trainingScore + " pkt");
            }
            else
            {
                profile.stats.matches++;
                bool won = session.playerWon;
                if (won) profile.stats.wins++; else profile.stats.losses++;
                int credits = won ? session.reward : Mathf.RoundToInt(session.reward * 0.32f);
                int xp = won ? session.xpReward : Mathf.RoundToInt(session.xpReward * 0.45f);
                profile.credits += credits;
                notes.Add((won ? "Wygrana" : "Porażka") + " " + session.playerLegs + ":" + session.opponentLegs +
                          " · +" + credits + " kredytów, +" + xp + " XP");
                float matchAverage = session.playerDarts > 0 ? session.playerPoints * 3f / session.playerDarts : 0f;
                Unlock(profile, "first-win", won && session.kind == SessionKind.Career, notes);
                Unlock(profile, "first-180", profile.stats.count180 > 0, notes);
                Unlock(profile, "checkout100", profile.stats.highestCheckout >= 100, notes);
                Unlock(profile, "avg70", matchAverage >= 70f, notes);
                Unlock(profile, "collector", profile.ownedDarts.Count >= 6, notes);

                if (session.kind == SessionKind.Career)
                {
                    if (won)
                    {
                        profile.divisionPoints += session.promotionPoints;
                        var division = Catalog.Divisions[profile.divisionIndex];
                        if (profile.divisionIndex >= Catalog.Divisions.Count - 1)
                        {
                            string title = "Mistrz świata · sezon " + profile.season;
                            if (!profile.titles.Contains(title)) profile.titles.Add(title);
                            Unlock(profile, "world-title", true, notes);
                            notes.Add("Tytuł mistrza świata. Zaczynasz nowy sezon.");
                            profile.season++; profile.divisionIndex = 0; profile.divisionPoints = 0;
                        }
                        else if (profile.divisionPoints >= division.promotionPoints * 2)
                        {
                            profile.divisionIndex++; profile.divisionPoints = 0;
                            notes.Add("Awans: " + Catalog.Divisions[profile.divisionIndex].name);
                            Unlock(profile, "division3", profile.divisionIndex >= 2, notes);
                            Unlock(profile, "pro-tour", profile.divisionIndex >= 5, notes);
                        }
                        else notes.Add("Punkty awansu: " + profile.divisionPoints + "/" + (division.promotionPoints * 2));
                    }
                    else profile.divisionPoints = Mathf.Max(0, profile.divisionPoints - 2);
                }
                notes.AddRange(AddXp(profile, xp));
                profile.history.Insert(0, session.title + " vs " + session.opponentName + " " +
                    session.playerLegs + ":" + session.opponentLegs + (won ? " (W)" : " (P)"));
            }
            while (profile.history.Count > 30) profile.history.RemoveAt(profile.history.Count - 1);
            SaveSystem.Save(profile);
            return notes;
        }

        static float TrainingRatio(MatchSession session)
        {
            if (session.maxDarts <= 0) return 0.5f;
            float byHits = session.trainingHits / (float)Mathf.Max(1, session.dartsThrown);
            float byScore = session.trainingScore / (session.maxDarts * 55f);
            return Mathf.Clamp01(Mathf.Max(byHits, byScore));
        }

        public static string AttributeName(string id)
        {
            switch (id)
            {
                case "accuracy": return "Celność";
                case "stability": return "Stabilność";
                case "control": return "Kontrola";
                case "consistency": return "Powtarzalność";
                case "focus": return "Koncentracja";
                case "powerControl": return "Kontrola mocy";
                default: return id;
            }
        }

        // AI chooses a real target and throws with Gaussian dispersion derived
        // from its three-dart average. Points are never drawn directly.
        public static Vector2 AiTarget(MatchSession session, System.Random rng, out float sigma)
        {
            int remaining = session.opponentScore;
            int dartsLeft = 3 - session.visitValues.Count;
            string route = DartboardScoring.CheckoutSuggestion(remaining, dartsLeft);
            string label = !string.IsNullOrEmpty(route) ? route.Split(' ')[0] : "T20";
            if (remaining > 170 && rng.NextDouble() < 0.12) label = "T19";
            float avg = Mathf.Clamp(session.opponentAverage, 25f, 110f);
            // Approx: sigma 22 mm at avg 38, 7 mm at avg 97.
            sigma = Mathf.Lerp(0.023f, 0.0068f, Mathf.InverseLerp(35f, 100f, avg));
            if (!string.IsNullOrEmpty(route))
                sigma *= Mathf.Lerp(1.18f, 0.82f, Mathf.Clamp01(session.opponentCheckout / 70f));
            Vector2 center = DartboardScoring.TargetCoords(label);
            return center + new Vector2(Gaussian(rng) * sigma, Gaussian(rng) * sigma);
        }
        public static float Gaussian(System.Random rng)
        {
            double u1 = 1.0 - rng.NextDouble(), u2 = 1.0 - rng.NextDouble();
            return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
        }
    }
}
