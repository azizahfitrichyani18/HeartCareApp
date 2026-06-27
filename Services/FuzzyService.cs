using HeartCareApp.Models;

namespace HeartCareApp.Services;

public static class FuzzyService
{
    public static FuzzyResult Evaluate(int bpm, int age, string activity)
    {
        activity = activity?.Trim().ToLower() ?? "istirahat";

        double bpmLow = TrapezoidDown(bpm, 55, 65);
        double bpmNormal = Triangle(bpm, 55, 80, 105);
        double bpmHigh = TrapezoidUp(bpm, 95, 110);

        double ageAdult = Triangle(age, 17, 35, 55);
        double ageElderly = TrapezoidUp(age, 55, 65);

        double activityRest = activity.Contains("istirahat") ? 1.0 : 0.0;
        double activityLight = activity.Contains("aktivitas") ? 1.0 : 0.0;

        // Rule base fuzzy
        double aman = Max(
            bpmNormal,
            Min(bpmNormal, activityRest),
            Min(bpmNormal, activityLight)
        );

        double waspada = Max(
            Min(bpmLow, ageAdult),
            Min(bpmHigh, activityLight),
            Min(bpmHigh, ageAdult),
            Min(bpmLow, activityRest)
        );

        double perluPerhatian = Max(
            Min(bpmHigh, activityRest),
            Min(bpmHigh, ageElderly),
            Min(bpmLow, ageElderly)
        );

        // Defuzzification sederhana dengan weighted average
        double amanValue = 25;
        double waspadaValue = 60;
        double perhatianValue = 90;

        double totalMembership = aman + waspada + perluPerhatian;

        double score;

        if (totalMembership == 0)
        {
            score = bpm switch
            {
                < 60 => 60,
                <= 100 => 25,
                _ => 90
            };
        }
        else
        {
            score = ((aman * amanValue) +
                     (waspada * waspadaValue) +
                     (perluPerhatian * perhatianValue)) / totalMembership;
        }

        string status;
        string explanation;

        if (score < 45)
        {
            status = "Aman";
            explanation = "Nilai BPM berada pada kondisi yang relatif stabil berdasarkan hasil fuzzy.";
        }
        else if (score < 75)
        {
            status = "Waspada";
            explanation = "Nilai BPM berada pada kondisi yang perlu diperhatikan, terutama jika pengguna sedang dalam kondisi istirahat.";
        }
        else
        {
            status = "Perlu Perhatian";
            explanation = "Nilai BPM menunjukkan kondisi yang perlu diperhatikan dan sebaiknya dilakukan pengukuran ulang dalam keadaan tenang.";
        }

        return new FuzzyResult
        {
            Status = status,
            Score = Math.Round(score, 2),
            LowMembership = Math.Round(bpmLow, 2),
            NormalMembership = Math.Round(bpmNormal, 2),
            HighMembership = Math.Round(bpmHigh, 2),
            Explanation = explanation
        };
    }

    private static double Triangle(double x, double a, double b, double c)
    {
        if (x <= a || x >= c)
            return 0;

        if (x == b)
            return 1;

        if (x > a && x < b)
            return (x - a) / (b - a);

        return (c - x) / (c - b);
    }

    private static double TrapezoidDown(double x, double fullUntil, double zeroAt)
    {
        if (x <= fullUntil)
            return 1;

        if (x >= zeroAt)
            return 0;

        return (zeroAt - x) / (zeroAt - fullUntil);
    }

    private static double TrapezoidUp(double x, double startAt, double fullAt)
    {
        if (x <= startAt)
            return 0;

        if (x >= fullAt)
            return 1;

        return (x - startAt) / (fullAt - startAt);
    }

    private static double Min(params double[] values)
    {
        return values.Min();
    }

    private static double Max(params double[] values)
    {
        return values.Max();
    }
}