using UnityEngine;

namespace DartsProCareer
{
    public static class DartboardDimensions
    {
        // Standard steel-tip board dimensions, metres.
        public const float BoardRadius = 0.2255f;       // 451 mm diameter
        public const float ScoringRadius = 0.170f;      // outside edge of doubles
        public const float DoubleInner = 0.162f;
        public const float DoubleOuter = 0.170f;
        public const float TrebleInner = 0.0994f;
        public const float TrebleOuter = 0.1074f;
        public const float OuterBullRadius = 0.0159f;   // 31.8 mm diameter
        public const float InnerBullRadius = 0.00635f;  // 12.7 mm diameter
        public const float BoardDepth = 0.038f;
        public const float BullHeight = 1.73f;
        public const float OcheDistance = 2.37f;
        public static readonly int[] Order = { 20,1,18,4,13,6,10,15,2,17,3,19,7,16,8,11,14,9,12,5 };
    }

    public static class DartboardScoring
    {
        public static DartScore ScoreAt(float x, float y)
        {
            float r = Mathf.Sqrt(x*x + y*y);
            if (r <= DartboardDimensions.InnerBullRadius)
                return Finish(new DartScore(50,1,"Bull",true,x,y), x, y);
            if (r <= DartboardDimensions.OuterBullRadius)
                return Finish(new DartScore(25,1,"25",false,x,y), x, y);
            if (r > DartboardDimensions.ScoringRadius)
                return Finish(new DartScore(0,1,"0",false,x,y), x, y);

            float degrees = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
            if (degrees < 0f) degrees += 360f;
            int index = Mathf.FloorToInt((degrees + 9f) / 18f) % 20;
            int baseValue = DartboardDimensions.Order[index];
            int multiplier = 1;
            if (r >= DartboardDimensions.DoubleInner && r <= DartboardDimensions.DoubleOuter) multiplier = 2;
            else if (r >= DartboardDimensions.TrebleInner && r <= DartboardDimensions.TrebleOuter) multiplier = 3;
            string prefix = multiplier == 3 ? "T" : multiplier == 2 ? "D" : "S";
            return Finish(new DartScore(baseValue, multiplier, prefix + baseValue, multiplier == 2, x, y), x, y);
        }

        static DartScore Finish(DartScore score, float x, float y)
        {
            score.wireDistance = WireDistance(x, y);
            return score;
        }

        public static float WireDistance(float x, float y)
        {
            float r = Mathf.Sqrt(x*x + y*y);
            float best = float.MaxValue;
            float[] rings = {
                DartboardDimensions.InnerBullRadius, DartboardDimensions.OuterBullRadius,
                DartboardDimensions.TrebleInner, DartboardDimensions.TrebleOuter,
                DartboardDimensions.DoubleInner, DartboardDimensions.DoubleOuter
            };
            foreach (float ring in rings) best = Mathf.Min(best, Mathf.Abs(r - ring));
            if (r > DartboardDimensions.OuterBullRadius && r <= DartboardDimensions.ScoringRadius)
            {
                float degrees = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
                if (degrees < 0f) degrees += 360f;
                float within = Mathf.Repeat(degrees + 9f, 18f);
                float toBoundaryDegrees = Mathf.Min(within, 18f - within);
                best = Mathf.Min(best, Mathf.Sin(toBoundaryDegrees * Mathf.Deg2Rad) * r);
            }
            return best;
        }

        public static Vector2 TargetCoords(string label)
        {
            if (label == "Bull") return Vector2.zero;
            if (label == "25") return new Vector2(0f, 0.011f);
            if (string.IsNullOrEmpty(label) || label.Length < 2) return new Vector2(0f, 0.1034f);
            char kind = label[0];
            if (!int.TryParse(label.Substring(1), out int baseValue)) return new Vector2(0f, 0.1034f);
            int index = System.Array.IndexOf(DartboardDimensions.Order, baseValue);
            if (index < 0) return new Vector2(0f, 0.1034f);
            float angle = index * 18f * Mathf.Deg2Rad;
            float radius = kind == 'D' ? 0.166f : kind == 'T' ? 0.1034f : 0.134f;
            return new Vector2(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);
        }

        public static string CheckoutSuggestion(int remaining, int dartsLeft)
        {
            if (remaining <= 1 || dartsLeft <= 0) return "";
            if (remaining == 50) return "Bull";
            if (remaining <= 40 && remaining % 2 == 0) return "D" + (remaining / 2);
            // Common, practical routes. The suggestion never changes the throw.
            if (!CheckoutRoutes.TryGetValue(remaining, out string route)) return "";
            int needed = route.Split(' ').Length;
            return needed <= dartsLeft ? route : "";
        }

        static readonly System.Collections.Generic.Dictionary<int,string> CheckoutRoutes =
            new System.Collections.Generic.Dictionary<int,string> {
                {170,"T20 T20 Bull"},{167,"T20 T19 Bull"},{164,"T20 T18 Bull"},{161,"T20 T17 Bull"},
                {160,"T20 T20 D20"},{158,"T20 T20 D19"},{157,"T20 T19 D20"},{156,"T20 T20 D18"},
                {155,"T20 T19 D19"},{154,"T20 T18 D20"},{153,"T20 T19 D18"},{152,"T20 T20 D16"},
                {151,"T20 T17 D20"},{150,"T20 T18 D18"},{149,"T20 T19 D16"},{148,"T20 T16 D20"},
                {147,"T20 T17 D18"},{146,"T20 T18 D16"},{145,"T20 T15 D20"},{144,"T20 T20 D12"},
                {143,"T20 T17 D16"},{142,"T20 T14 D20"},{141,"T20 T15 D18"},{140,"T20 T20 D10"},
                {139,"T20 T13 D20"},{138,"T20 T18 D12"},{137,"T20 T15 D16"},{136,"T20 T20 D8"},
                {135,"T20 T15 D15"},{134,"T20 T14 D16"},{133,"T20 T19 D8"},{132,"T20 T16 D12"},
                {131,"T20 T13 D16"},{130,"T20 T20 D5"},{129,"T19 T16 D12"},{128,"T18 T14 D16"},
                {127,"T20 T17 D8"},{126,"T19 T19 D6"},{125,"T20 T15 D10"},{124,"T20 T16 D8"},
                {123,"T19 T16 D9"},{122,"T18 T20 D4"},{121,"T20 T15 D8"},{120,"T20 S20 D20"},
                {119,"T19 T12 D13"},{118,"T20 S18 D20"},{117,"T20 S17 D20"},{116,"T20 S16 D20"},
                {115,"T20 S15 D20"},{114,"T20 S14 D20"},{113,"T20 S13 D20"},{112,"T20 S12 D20"},
                {111,"T20 S11 D20"},{110,"T20 S10 D20"},{109,"T20 S9 D20"},{108,"T20 S8 D20"},
                {107,"T19 S18 D16"},{106,"T20 S6 D20"},{105,"T20 S5 D20"},{104,"T18 S18 D16"},
                {103,"T20 S3 D20"},{102,"T20 S10 D16"},{101,"T17 S18 D16"},{100,"T20 D20"},
                {99,"T19 S10 D16"},{98,"T20 D19"},{97,"T19 D20"},{96,"T20 D18"},{95,"T19 D19"},
                {94,"T18 D20"},{93,"T19 D18"},{92,"T20 D16"},{91,"T17 D20"},{90,"T18 D18"},
                {89,"T19 D16"},{88,"T16 D20"},{87,"T17 D18"},{86,"T18 D16"},{85,"T15 D20"},
                {84,"T20 D12"},{83,"T17 D16"},{82,"T14 D20"},{81,"T15 D18"},{80,"T20 D10"},
                {79,"T13 D20"},{78,"T18 D12"},{77,"T15 D16"},{76,"T20 D8"},{75,"T17 D12"},
                {74,"T14 D16"},{73,"T19 D8"},{72,"T16 D12"},{71,"T13 D16"},{70,"T18 D8"},
                {69,"T15 D12"},{68,"T20 D4"},{67,"T17 D8"},{66,"T10 D18"},{65,"T15 D10"},
                {64,"T16 D8"},{63,"T13 D12"},{62,"T10 D16"},{61,"T15 D8"},{60,"S20 D20"},
                {59,"S19 D20"},{58,"S18 D20"},{57,"S17 D20"},{56,"S16 D20"},{55,"S15 D20"},
                {54,"S14 D20"},{53,"S13 D20"},{52,"S12 D20"},{51,"S11 D20"},{50,"Bull"},
                {49,"S9 D20"},{48,"S8 D20"},{47,"S7 D20"},{46,"S6 D20"},{45,"S5 D20"},
                {44,"S4 D20"},{43,"S3 D20"},{42,"S10 D16"},{41,"S9 D16"}
            };
    }
}
