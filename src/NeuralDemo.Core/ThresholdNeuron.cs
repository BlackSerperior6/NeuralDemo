namespace NeuralDemo.Core;

public sealed class ThresholdNeuron
{
    public ThresholdNeuron(double threshold, double[] weights)
    {
        Threshold = threshold;
        Weights = weights;
    }

    public double Threshold { get; }

    public double[] Weights { get; }

    public double Sum(double[] inputs)
    {
        double sum = 0;
        for (int i = 0; i < Weights.Length; i++)
        {
            sum += Weights[i] * inputs[i];
        }
        return sum;
    }

    public bool Fire(double[] inputs) => Sum(inputs) > Threshold;
}

public sealed class NeuronLayerSnapshot
{
    public NeuronLayerSnapshot(string name, bool[] outputs, bool[] errors)
    {
        Name = name;
        Outputs = outputs;
        Errors = errors;
    }

    public string Name { get; }

    public bool[] Outputs { get; }

    public bool[] Errors { get; }

    public double Fraction
    {
        get
        {
            int count = 0;
            foreach (bool output in Outputs)
            {
                if (output)
                {
                    count++;
                }
            }
            return Outputs.Length == 0 ? 0 : (double)count / Outputs.Length;
        }
    }

    public int ErrorCount
    {
        get
        {
            int count = 0;
            foreach (bool error in Errors)
            {
                if (error)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
