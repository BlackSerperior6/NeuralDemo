namespace NeuralDemo.Core;

public sealed class LeechStepResult
{
    public required bool[] Excitatory { get; init; }

    public required bool[] Inhibitory { get; init; }

    public required double[] ExcitatoryPotential { get; init; }

    public required double[] InhibitionLevel { get; init; }

    public required double[] Contraction { get; init; }

    public required double Activity { get; init; }

    public required bool Seizure { get; init; }
}

public sealed class LeechNetwork
{
    public const int Segments = 4;
    public const int ActivityWindow = 20;
    public const double SeizureLevel = 0.5;

    private const double ExcitatoryDecay = 0.3;
    private const double ExcitatoryThreshold = 1.0;
    private const double SelfExcitation = 0.6;
    private const double ForwardExcitation = 1.0;
    private const double BackwardExcitation = 0.4;
    private const double InhibitoryDecay = 0.4;
    private const double InhibitoryThreshold = 0.5;
    private const double InhibitoryFromOwn = 0.8;
    private const double InhibitoryFromNeighbour = 0.3;
    private const double SynapseDecay = 0.7;
    private const double SelfInhibition = 1.2;
    private const double BackwardInhibition = 0.6;
    private const double SpontaneousDrive = 1.2;
    private const double StimulusDrive = 1.5;

    private readonly Random _random;
    private readonly double[] _excitatoryPotential = new double[Segments];
    private readonly double[] _inhibitoryPotential = new double[Segments];
    private readonly double[] _inhibitorySynapse = new double[Segments];
    private readonly double[] _contraction = new double[Segments];
    private readonly double[] _stimulus = new double[Segments];
    private bool[] _excitatory = new bool[Segments];
    private bool[] _inhibitory = new bool[Segments];
    private readonly Queue<int> _activityHistory = new();
    private int _activitySum;

    public LeechNetwork(int seed)
    {
        _random = new Random(seed);
    }

    public bool InhibitionEnabled { get; set; } = true;

    public double InhibitionStrength { get; set; } = 1.0;

    public double Noise { get; set; } = 0.3;

    public double SpontaneousProbability { get; set; } = 0.04;

    public long Ticks { get; private set; }

    public long SeizureTicks { get; private set; }

    public long Spasms { get; private set; }

    public void Stimulate(int segment)
    {
        if (segment >= 0 && segment < Segments)
        {
            _stimulus[segment] += StimulusDrive;
        }
    }

    public void StimulateAll()
    {
        for (int i = 0; i < Segments; i++)
        {
            _stimulus[i] += StimulusDrive;
        }
    }

    public LeechStepResult Step()
    {
        double inhibitionGain = InhibitionEnabled ? InhibitionStrength : 0;
        var newExcitatory = new bool[Segments];

        for (int i = 0; i < Segments; i++)
        {
            double input = _random.NextDouble() * Noise + _stimulus[i];
            if (_random.NextDouble() < SpontaneousProbability)
            {
                input += SpontaneousDrive;
            }
            input += SelfExcitation * Spike(_excitatory, i);
            input += ForwardExcitation * Spike(_excitatory, i - 1);
            input += BackwardExcitation * Spike(_excitatory, i + 1);
            input -= inhibitionGain * (SelfInhibition * Synapse(i) + BackwardInhibition * Synapse(i + 1));

            _excitatoryPotential[i] = Math.Max(0, ExcitatoryDecay * _excitatoryPotential[i] + input);
            if (_excitatoryPotential[i] >= ExcitatoryThreshold)
            {
                newExcitatory[i] = true;
                _excitatoryPotential[i] = 0;
                Spasms++;
            }
            _stimulus[i] = 0;
        }

        var newInhibitory = new bool[Segments];
        for (int i = 0; i < Segments; i++)
        {
            double input = InhibitoryFromOwn * Spike(newExcitatory, i)
                           + InhibitoryFromNeighbour * (Spike(newExcitatory, i - 1) + Spike(newExcitatory, i + 1));
            _inhibitoryPotential[i] = InhibitoryDecay * _inhibitoryPotential[i] + input;
            if (_inhibitoryPotential[i] >= InhibitoryThreshold)
            {
                newInhibitory[i] = true;
                _inhibitoryPotential[i] = 0;
            }
        }

        for (int i = 0; i < Segments; i++)
        {
            _inhibitorySynapse[i] = SynapseDecay * _inhibitorySynapse[i] + (newInhibitory[i] ? 1 : 0);
            _contraction[i] = newExcitatory[i] ? 1 : _contraction[i] * 0.75;
        }

        _excitatory = newExcitatory;
        _inhibitory = newInhibitory;

        int fired = newExcitatory.Count(x => x);
        _activityHistory.Enqueue(fired);
        _activitySum += fired;
        while (_activityHistory.Count > ActivityWindow)
        {
            _activitySum -= _activityHistory.Dequeue();
        }
        double activity = (double)_activitySum / (ActivityWindow * Segments);
        bool seizure = _activityHistory.Count >= ActivityWindow / 2 && activity > SeizureLevel;

        Ticks++;
        if (seizure)
        {
            SeizureTicks++;
        }

        return new LeechStepResult
        {
            Excitatory = (bool[])newExcitatory.Clone(),
            Inhibitory = (bool[])newInhibitory.Clone(),
            ExcitatoryPotential = (double[])_excitatoryPotential.Clone(),
            InhibitionLevel = _inhibitorySynapse.Select(s => s * inhibitionGain).ToArray(),
            Contraction = (double[])_contraction.Clone(),
            Activity = activity,
            Seizure = seizure
        };
    }

    public void ResetStatistics()
    {
        Ticks = 0;
        SeizureTicks = 0;
        Spasms = 0;
    }

    private static double Spike(bool[] spikes, int index) =>
        index >= 0 && index < Segments && spikes[index] ? 1 : 0;

    private double Synapse(int index) =>
        index >= 0 && index < Segments ? _inhibitorySynapse[index] : 0;
}
