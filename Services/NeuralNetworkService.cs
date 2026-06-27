using HeartCareApp.Models;

namespace HeartCareApp.Services;

public static class NeuralNetworkService
{
    private static bool _isTrained = false;

    // 3 input: BPM, usia, aktivitas
    // 5 hidden neuron
    // 3 output: bradikardia, normal, takikardia
    private static readonly double[,] Wih =
    {
        { 0.12, -0.25, 0.18, 0.31, -0.14 },
        { -0.19, 0.22, 0.27, -0.11, 0.16 },
        { 0.21, 0.15, -0.17, 0.24, -0.20 }
    };

    private static readonly double[] Bh =
    {
        0.05, -0.03, 0.04, 0.02, -0.01
    };

    private static readonly double[,] Who =
    {
        { 0.20, -0.18, 0.11 },
        { -0.21, 0.19, 0.17 },
        { 0.13, 0.24, -0.22 },
        { -0.16, 0.14, 0.25 },
        { 0.18, -0.20, 0.21 }
    };

    private static readonly double[] Bo =
    {
        0.03, 0.02, -0.04
    };

    public static AnnResult Predict(int bpm, int age, string activity)
    {
        TrainIfNeeded();

        double[] input = NormalizeInput(bpm, age, activity);
        double[] hidden = CalculateHidden(input);
        double[] output = CalculateOutput(hidden);

        int maxIndex = GetMaxIndex(output);

        string status = maxIndex switch
        {
            0 => "Indikasi Bradikardia",
            1 => "Normal",
            2 => "Indikasi Takikardia",
            _ => "Tidak Diketahui"
        };

        double confidence = Math.Round(output[maxIndex] * 100, 2);

        return new AnnResult
        {
            Status = status,
            Confidence = confidence,
            BradycardiaScore = Math.Round(output[0], 3),
            NormalScore = Math.Round(output[1], 3),
            TachycardiaScore = Math.Round(output[2], 3)
        };
    }

    private static void TrainIfNeeded()
    {
        if (_isTrained)
            return;

        var trainingData = new List<(int Bpm, int Age, string Activity, int Target)>
        {
            (52, 20, "Istirahat", 0),
            (56, 35, "Istirahat", 0),
            (58, 60, "Istirahat", 0),

            (70, 20, "Istirahat", 1),
            (80, 25, "Istirahat", 1),
            (90, 40, "Istirahat", 1),
            (98, 55, "Istirahat", 1),

            (105, 20, "Istirahat", 2),
            (112, 35, "Istirahat", 2),
            (125, 45, "Istirahat", 2),
            (130, 60, "Istirahat", 2),

            (95, 20, "Aktivitas Ringan", 1),
            (105, 20, "Aktivitas Ringan", 2),
            (115, 30, "Aktivitas Ringan", 2)
        };

        double learningRate = 0.35;
        int epoch = 1000;

        for (int e = 0; e < epoch; e++)
        {
            foreach (var data in trainingData)
            {
                double[] input = NormalizeInput(data.Bpm, data.Age, data.Activity);
                double[] hidden = CalculateHidden(input);
                double[] output = CalculateOutput(hidden);

                double[] target = { 0, 0, 0 };
                target[data.Target] = 1;

                double[] outputError = new double[3];

                for (int k = 0; k < 3; k++)
                {
                    double error = target[k] - output[k];
                    outputError[k] = error * SigmoidDerivative(output[k]);
                }

                double[] hiddenError = new double[5];

                for (int j = 0; j < 5; j++)
                {
                    double error = 0;

                    for (int k = 0; k < 3; k++)
                    {
                        error += outputError[k] * Who[j, k];
                    }

                    hiddenError[j] = error * SigmoidDerivative(hidden[j]);
                }

                for (int j = 0; j < 5; j++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Who[j, k] += learningRate * outputError[k] * hidden[j];
                    }
                }

                for (int k = 0; k < 3; k++)
                {
                    Bo[k] += learningRate * outputError[k];
                }

                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        Wih[i, j] += learningRate * hiddenError[j] * input[i];
                    }
                }

                for (int j = 0; j < 5; j++)
                {
                    Bh[j] += learningRate * hiddenError[j];
                }
            }
        }

        _isTrained = true;
    }

    private static double[] NormalizeInput(int bpm, int age, string activity)
    {
        double bpmNorm = Math.Clamp((bpm - 50.0) / 80.0, 0, 1);
        double ageNorm = Math.Clamp((age - 10.0) / 70.0, 0, 1);
        double activityNorm = activity.Contains("Aktivitas", StringComparison.OrdinalIgnoreCase) ? 1.0 : 0.0;

        return new[] { bpmNorm, ageNorm, activityNorm };
    }

    private static double[] CalculateHidden(double[] input)
    {
        double[] hidden = new double[5];

        for (int j = 0; j < 5; j++)
        {
            double sum = Bh[j];

            for (int i = 0; i < 3; i++)
            {
                sum += input[i] * Wih[i, j];
            }

            hidden[j] = Sigmoid(sum);
        }

        return hidden;
    }

    private static double[] CalculateOutput(double[] hidden)
    {
        double[] output = new double[3];

        for (int k = 0; k < 3; k++)
        {
            double sum = Bo[k];

            for (int j = 0; j < 5; j++)
            {
                sum += hidden[j] * Who[j, k];
            }

            output[k] = Sigmoid(sum);
        }

        return output;
    }

    private static double Sigmoid(double x)
    {
        return 1.0 / (1.0 + Math.Exp(-x));
    }

    private static double SigmoidDerivative(double output)
    {
        return output * (1.0 - output);
    }

    private static int GetMaxIndex(double[] values)
    {
        int maxIndex = 0;
        double maxValue = values[0];

        for (int i = 1; i < values.Length; i++)
        {
            if (values[i] > maxValue)
            {
                maxValue = values[i];
                maxIndex = i;
            }
        }

        return maxIndex;
    }
}