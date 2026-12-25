using System;
using System.Collections.Generic;
using UnityEngine;

namespace DartsProCareer
{
    public enum GamePhase { Idle, Aiming, PowerCharging, ThrowReady, Throwing, Scoring, NextDart, OpponentTurn, Finished }
    public enum SessionKind { Career, Friendly, Training }

    [Serializable]
    public class PlayerAttributes
    {
        [Range(0,100)] public float accuracy = 38f;
        [Range(0,100)] public float stability = 38f;
        [Range(0,100)] public float control = 38f;
        [Range(0,100)] public float consistency = 36f;
        [Range(0,100)] public float focus = 36f;
        [Range(0,100)] public float powerControl = 36f;

        public float Get(string id)
        {
            switch (id)
            {
                case "accuracy": return accuracy;
                case "stability": return stability;
                case "control": return control;
                case "consistency": return consistency;
                case "focus": return focus;
                case "powerControl": return powerControl;
                default: return 0f;
            }
        }
        public bool Add(string id, float amount)
        {
            float before = Get(id);
            float after = Mathf.Clamp(before + amount, 0f, 100f);
            switch (id)
            {
                case "accuracy": accuracy = after; break;
                case "stability": stability = after; break;
                case "control": control = after; break;
                case "consistency": consistency = after; break;
                case "focus": focus = after; break;
                case "powerControl": powerControl = after; break;
                default: return false;
            }
            return after > before;
        }
        public PlayerAttributes Clone() => (PlayerAttributes)MemberwiseClone();
    }

    [Serializable]
    public class CareerStats
    {
        public int matches, wins, losses, legsWon, legsLost, darts, points;
        public int first9Darts, first9Points, visits, visits100, visits140, count180;
        public int highestCheckout, checkoutAttempts, checkoutHits, trainings, trainingPoints, bounceOuts;
        public int bestLegDarts = -1;
        public float Average => darts > 0 ? points * 3f / darts : 0f;
        public float First9Average => first9Darts > 0 ? first9Points * 3f / first9Darts : 0f;
        public float CheckoutPercent => checkoutAttempts > 0 ? 100f * checkoutHits / checkoutAttempts : 0f;
    }

    [Serializable]
    public class CareerProfile
    {
        public int version = 1;
        public int level = 1;
        public int xp;
        public int skillPoints = 2;
        public int credits = 260;
        public int divisionIndex;
        public int divisionPoints;
        public int season = 1;
        public PlayerAttributes attributes = new PlayerAttributes();
        public List<string> ownedDarts = new List<string> { "club-brass@22" };
        public string equippedDartKey = "club-brass@22";
        public List<string> ownedAccessories = new List<string> { "flight-standard", "shaft-nylon", "point-standard" };
        public string equippedFlight = "flight-standard";
        public string equippedShaft = "shaft-nylon";
        public string equippedPoint = "point-standard";
        public CareerStats stats = new CareerStats();
        public List<string> achievements = new List<string>();
        public List<string> titles = new List<string>();
        public List<string> history = new List<string>();
        public List<string> trainingCounts = new List<string>(); // "id:count"
        public List<string> trainingBest = new List<string>();   // "id:score"
        public string dailyDate = "";
        public bool dailyDone;
        public float fatigue;
        public float sensitivity = 1f;
        public bool sound = true;
        public bool cameraFollow = true;
        public int quality = 1; // 0 low, 1 auto/high, 2 ultra

        public int TrainingCount(string id)
        {
            foreach (var s in trainingCounts) { if (string.IsNullOrEmpty(s)) continue; var p = s.Split(':'); if (p.Length == 2 && p[0] == id && int.TryParse(p[1], out int v)) return v; }
            return 0;
        }
        public void SetTrainingCount(string id, int value) => SetPair(trainingCounts, id, value);
        public int TrainingBest(string id)
        {
            foreach (var s in trainingBest) { if (string.IsNullOrEmpty(s)) continue; var p = s.Split(':'); if (p.Length == 2 && p[0] == id && int.TryParse(p[1], out int v)) return v; }
            return -1;
        }
        public void SetTrainingBest(string id, int value) => SetPair(trainingBest, id, value);
        static void SetPair(List<string> list, string id, int value)
        {
            for (int i = 0; i < list.Count; i++) if (!string.IsNullOrEmpty(list[i]) && list[i].StartsWith(id + ":")) { list[i] = id + ":" + value; return; }
            list.Add(id + ":" + value);
        }
        public void Normalize()
        {
            if (attributes == null) attributes = new PlayerAttributes();
            if (stats == null) stats = new CareerStats();
            if (ownedDarts == null || ownedDarts.Count == 0) ownedDarts = new List<string> { "club-brass@22" };
            if (ownedAccessories == null) ownedAccessories = new List<string>();
            if (achievements == null) achievements = new List<string>();
            if (titles == null) titles = new List<string>();
            if (history == null) history = new List<string>();
            if (trainingCounts == null) trainingCounts = new List<string>();
            if (trainingBest == null) trainingBest = new List<string>();
            level = Mathf.Clamp(level, 1, 999);
            xp = Mathf.Max(0, xp);
            skillPoints = Mathf.Max(0, skillPoints);
            credits = Mathf.Max(0, credits);
            season = Mathf.Max(1, season);
            divisionPoints = Mathf.Max(0, divisionPoints);
            divisionIndex = Mathf.Clamp(divisionIndex, 0, Catalog.Divisions.Count - 1);
            quality = Mathf.Clamp(quality, 0, 2);
            sensitivity = Mathf.Clamp(sensitivity <= 0 ? 1f : sensitivity, 0.45f, 1.8f);
            fatigue = Mathf.Clamp01(fatigue);
            float Safe(float v, float fallback) =>
                float.IsNaN(v) || float.IsInfinity(v) ? fallback : v;
            attributes.accuracy = Safe(attributes.accuracy, 38f);
            attributes.stability = Safe(attributes.stability, 38f);
            attributes.control = Safe(attributes.control, 38f);
            attributes.consistency = Safe(attributes.consistency, 36f);
            attributes.focus = Safe(attributes.focus, 36f);
            attributes.powerControl = Safe(attributes.powerControl, 36f);
            sensitivity = Safe(sensitivity, 1f);
            fatigue = Safe(fatigue, 0f);
            attributes.accuracy = Mathf.Clamp(attributes.accuracy, 0f, 100f);
            attributes.stability = Mathf.Clamp(attributes.stability, 0f, 100f);
            attributes.control = Mathf.Clamp(attributes.control, 0f, 100f);
            attributes.consistency = Mathf.Clamp(attributes.consistency, 0f, 100f);
            attributes.focus = Mathf.Clamp(attributes.focus, 0f, 100f);
            attributes.powerControl = Mathf.Clamp(attributes.powerControl, 0f, 100f);
            // Equipped gear must exist and be owned; otherwise fall back to
            // the starter set instead of granting unowned premium darts.
            if (string.IsNullOrEmpty(equippedDartKey) || !ownedDarts.Contains(equippedDartKey))
                equippedDartKey = ownedDarts[0];
            foreach (string starter in new[] { "flight-standard", "shaft-nylon", "point-standard" })
                if (!ownedAccessories.Contains(starter)) ownedAccessories.Add(starter);
            if (!ownedAccessories.Contains(equippedFlight)) equippedFlight = "flight-standard";
            if (!ownedAccessories.Contains(equippedShaft)) equippedShaft = "shaft-nylon";
            if (!ownedAccessories.Contains(equippedPoint)) equippedPoint = "point-standard";
            if (dailyDate == null) dailyDate = "";
        }
    }

    [Serializable]
    public class DartItem
    {
        public string id, brand, model, shape, balance, description;
        public int price, tungsten, grip;
        public float[] weights;
        public float lengthMm, diameterMm;
        public string barrelColor, accentColor, flightColor;
        public DartItem(string id,string brand,string model,int price,float[] weights,int tungsten,string shape,int grip,string balance,
            float lengthMm,float diameterMm,string barrelColor,string accentColor,string flightColor,string description)
        {
            this.id=id;this.brand=brand;this.model=model;this.price=price;this.weights=weights;this.tungsten=tungsten;
            this.shape=shape;this.grip=grip;this.balance=balance;this.lengthMm=lengthMm;this.diameterMm=diameterMm;
            this.barrelColor=barrelColor;this.accentColor=accentColor;this.flightColor=flightColor;this.description=description;
        }
        public string Key(float weight) => id + "@" + weight.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    }

    [Serializable]
    public class AccessoryItem
    {
        public string id, type, brand, name, description, color, shape;
        public int price; public float stability, control, lengthMm;
        public AccessoryItem(string id,string type,string brand,string name,int price,string description,float stability,float control,string color,string shape,float lengthMm)
        { this.id=id;this.type=type;this.brand=brand;this.name=name;this.price=price;this.description=description;
          this.stability=stability;this.control=control;this.color=color;this.shape=shape;this.lengthMm=lengthMm; }
    }

    [Serializable]
    public class Division
    {
        public string name, venue; public float opponentAverage, checkoutPercent;
        public int legsToWin, reward, xp, promotionPoints; public string[] opponents;
        public Division(string name,string venue,float avg,float checkout,int legs,int reward,int xp,int points,string[] opponents)
        { this.name=name;this.venue=venue;opponentAverage=avg;checkoutPercent=checkout;legsToWin=legs;
          this.reward=reward;this.xp=xp;promotionPoints=points;this.opponents=opponents; }
    }

    [Serializable]
    public class TrainingDefinition
    {
        public string id, name, description, attributeId; public int darts, reward, xp;
        public TrainingDefinition(string id,string name,string description,int darts,int reward,int xp,string attributeId)
        { this.id=id;this.name=name;this.description=description;this.darts=darts;this.reward=reward;this.xp=xp;this.attributeId=attributeId; }
    }

    [Serializable]
    public class MatchSession
    {
        public SessionKind kind;
        public string mode = "career"; // career, friendly, daily, training id
        public string title = "";
        public string opponentName = "";
        public string venue = "";
        public float opponentAverage;
        public float opponentCheckout;
        public int legsToWin = 2;
        public int startScore = 501;
        public int setsToWin = 1;
        public int playerSets, opponentSets;
        public int reward, xpReward, promotionPoints;
        public int playerScore = 501, opponentScore = 501;
        public int playerLegs, opponentLegs;
        public bool playerTurn = true;
        public bool legStarterPlayer = true;
        public int visitStartScore = 501;
        public List<string> visitLabels = new List<string>();
        public List<int> visitValues = new List<int>();
        public int playerDarts, playerPoints, opponentDarts, opponentPoints;
        public int playerLegDarts, opponentLegDarts;
        public int dartsThrown, maxDarts, trainingScore, trainingHits, targetIndex;
        public bool finished, playerWon, rewardsGranted;
        public string lastMessage = "";
        public int VisitTotal { get { int s=0; foreach (var v in visitValues) s+=v; return s; } }
    }

    public struct DartScore
    {
        public int baseValue, multiplier, value;
        public string label;
        public bool isDouble, bounce;
        public float x, y, radius, wireDistance;
        public DartScore(int b,int m,string label,bool dbl,float x,float y)
        { baseValue=b;multiplier=m;value=b*m;this.label=label;isDouble=dbl;bounce=false;this.x=x;this.y=y;
          radius=Mathf.Sqrt(x*x+y*y);wireDistance=0f; }
    }

    [CreateAssetMenu(menuName="Darts Pro Career/Balance Config", fileName="BalanceConfig")]
    public class BalanceConfig : ScriptableObject
    {
        [Header("Aim sway (metres at board)")]
        public float baseSwayAmplitude = 0.0175f;
        public float minimumSwayAmplitude = 0.0016f;
        [Header("Fatigue")]
        public float fatigueRate = 0.018f;
        public float recoveryRate = 0.035f;
        public float maximumFatigue = 1f;
        public float fatigueSwayMultiplier = 1.15f;
        public float fatigueAccuracyPenalty = 0.65f;
        [Header("Power")]
        public float minimumSpeed = 5.7f;
        public float maximumSpeed = 8.4f;
        public float idealPower = 0.68f;
        [Header("Physics")]
        public float gravity = 9.81f;
        public float dragCoefficient = 0.011f;
        public static BalanceConfig Defaults()
        {
            var c = CreateInstance<BalanceConfig>();
            c.name = "Runtime Balance Defaults";
            return c;
        }
    }
}
