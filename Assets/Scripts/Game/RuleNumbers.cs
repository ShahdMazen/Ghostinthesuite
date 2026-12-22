using UnityEngine;

namespace Ghost
{
    
    public static class RuleNumbers
    {
        public const float CountdownStart = 600f;
        public const int StartingChances = 3;
        public const int StartingDistractions = 3;
        public const float AlarmSeconds = 20f;
        public const float PreviewDetectionDecay = 5f;

        public const int TimePoint = 1;
        public const int ChancePoint = 200;
        public const int ToolPoint = 50;
        public const int ClearBonus = 500;

        public static string RankFor(int score)
        {
            if (score >= 1400) return "S";
            if (score >= 1100) return "A";
            if (score >= 800) return "B";
            return "C";
        }

        public static string RankLine(string rank)
        {
            switch (rank)
            {
                case "S": return "Unseen.";
                case "A": return "Clean.";
                case "B": return "They almost had you.";
                default: return "You got out. Barely.";
            }
        }
    }

    public readonly struct MissionScore
    {
        public readonly int Seconds;
        public readonly int Chances;
        public readonly int Tools;
        public readonly int TimePoints;
        public readonly int ChancePoints;
        public readonly int ToolPoints;
        public readonly int Bonus;
        public readonly int Total;
        public readonly string Rank;

        public MissionScore(float secondsRemaining, int chances, int tools)
        {
            Seconds = Mathf.Max(0, Mathf.FloorToInt(secondsRemaining));
            Chances = Mathf.Max(0, chances);
            Tools = Mathf.Max(0, tools);
            TimePoints = Seconds * RuleNumbers.TimePoint;
            ChancePoints = Chances * RuleNumbers.ChancePoint;
            ToolPoints = Tools * RuleNumbers.ToolPoint;
            Bonus = RuleNumbers.ClearBonus;
            Total = TimePoints + ChancePoints + ToolPoints + Bonus;
            Rank = RuleNumbers.RankFor(Total);
        }
    }

    public static class ScoreRules
    {
        public static MissionScore Evaluate(float secondsRemaining, int chances, int tools)
        {
            return new MissionScore(secondsRemaining, chances, tools);
        }

        public static void Verify()
        {
            Expect(120f, 2, 1, 1070, "B");
            Expect(310f, 3, 2, 1510, "S");
            Expect(20f, 1, 0, 720, "C");
            Expect(399f, 3, 0, 399 + 600 + 500, "S");
            Expect(0f, 0, 0, 500, "C");

            if (RuleNumbers.RankFor(1400) != "S") throw new System.Exception("1400 should be S");
            if (RuleNumbers.RankFor(1399) != "A") throw new System.Exception("1399 should be A");
            if (RuleNumbers.RankFor(1100) != "A") throw new System.Exception("1100 should be A");
            if (RuleNumbers.RankFor(1099) != "B") throw new System.Exception("1099 should be B");
            if (RuleNumbers.RankFor(800) != "B") throw new System.Exception("800 should be B");
            if (RuleNumbers.RankFor(799) != "C") throw new System.Exception("799 should be C");
        }

        static void Expect(float seconds, int chances, int tools, int total, string rank)
        {
            MissionScore score = Evaluate(seconds, chances, tools);
            if (score.Total != total || score.Rank != rank)
            {
                throw new System.Exception(
                    "Score mismatch for " + seconds + "s / " + chances + " chances / " + tools +
                    " tools. Got " + score.Total + " " + score.Rank +
                    ", expected " + total + " " + rank);
            }
        }
    }
}
