namespace NeuralDemo.Core;

public enum WingState
{
    Closed,
    Open,
    Folded
}

public sealed class ButterflyStepResult
{
    public required WingState Expected { get; init; }

    public required WingState RawDecision { get; init; }

    public required WingState State { get; init; }

    public required IReadOnlyList<NeuronLayerSnapshot> Layers { get; init; }

    public required double[] MuscleDrive { get; init; }

    public required int NeuronErrors { get; init; }

    public required bool SelfCorrected { get; init; }

    public required bool ErrorMasked { get; init; }
}

public sealed class ButterflyNetwork
{
    public const double HotThreshold = 36.0;
    public const double MuscleDecay = 0.6;
    public const int ReactionTicks = 2;

    private readonly Random _random;
    private readonly double[] _muscle = new double[3];
    private WingState? _previousExpected;
    private bool _knockedOff;
    private int _ticksSinceChange;

    public ButterflyNetwork(int replicas, bool selfCorrection, int seed)
    {
        Replicas = Math.Max(1, replicas);
        SelfCorrection = selfCorrection;
        _random = new Random(seed);
    }

    public int Replicas { get; }

    public bool SelfCorrection { get; }

    public double ErrorProbability { get; set; } = 0.1;

    public WingState State { get; private set; } = WingState.Closed;

    public ButterflyStepResult? LastResult { get; private set; }

    public long Ticks { get; private set; }

    public long WrongTicks { get; private set; }

    public long TotalNeuronErrors { get; private set; }

    public long MaskedNeuronErrors { get; private set; }

    public long SelfCorrections { get; private set; }

    public long ReactionDelayTicks { get; private set; }

    public double Accuracy => Ticks == 0 ? 1 : 1 - (double)WrongTicks / Ticks;

    public static WingState ExpectedState(double temperature, bool sun)
    {
        if (temperature > HotThreshold)
        {
            return WingState.Folded;
        }
        return sun ? WingState.Open : WingState.Closed;
    }

    public ButterflyStepResult Step(double temperature, bool sun)
    {
        int n = Replicas;
        double share = 1.0 / n;

        var hot = RunLayer("Жара (T>36)", new ThresholdNeuron(HotThreshold, new[] { 1.0 }), new[] { temperature });
        var light = RunLayer("Солнце", new ThresholdNeuron(0.5, new[] { 1.0 }), new[] { sun ? 1.0 : 0.0 });

        var cold = RunLayer("Холод", new ThresholdNeuron(-0.5, Repeat(-share, n)), ToInputs(hot.Outputs));

        var coldAndSunInputs = Concat(ToInputs(cold.Outputs), ToInputs(light.Outputs));
        var closed = RunLayer("Мотор: закрыть", new ThresholdNeuron(0.5, Concat(Repeat(share, n), Repeat(-share, n))), coldAndSunInputs);
        var open = RunLayer("Мотор: раскрыть", new ThresholdNeuron(1.5, Concat(Repeat(share, n), Repeat(share, n))), coldAndSunInputs);
        var folded = RunLayer("Мотор: сложить", new ThresholdNeuron(0.5, Repeat(share, n)), ToInputs(hot.Outputs));

        var layers = new[] { hot, light, cold, closed, open, folded };
        int errors = layers.Sum(l => l.ErrorCount);

        double[] drive = { closed.Fraction, open.Fraction, folded.Fraction };
        WingState raw = ArgMax(drive, State);

        if (SelfCorrection)
        {
            for (int i = 0; i < _muscle.Length; i++)
            {
                _muscle[i] = MuscleDecay * _muscle[i] + drive[i];
            }
            State = ArgMax(_muscle, State);
        }
        else
        {
            State = raw;
        }

        var expected = ExpectedState(temperature, sun);
        bool environmentChanged = _previousExpected != expected;
        bool wasRight = LastResult != null && LastResult.State == LastResult.Expected;
        if (environmentChanged)
        {
            _knockedOff = false;
            _ticksSinceChange = 0;
        }
        else
        {
            _ticksSinceChange++;
            if (wasRight && State != expected)
            {
                _knockedOff = true;
            }
        }
        bool selfCorrected = _knockedOff && State == expected;
        if (selfCorrected)
        {
            _knockedOff = false;
        }
        bool masked = errors > 0 && State == expected;

        Ticks++;
        TotalNeuronErrors += errors;
        if (State != expected)
        {
            if (_ticksSinceChange < ReactionTicks)
            {
                ReactionDelayTicks++;
            }
            else
            {
                WrongTicks++;
            }
        }
        if (masked)
        {
            MaskedNeuronErrors += errors;
        }
        if (selfCorrected)
        {
            SelfCorrections++;
        }

        _previousExpected = expected;
        LastResult = new ButterflyStepResult
        {
            Expected = expected,
            RawDecision = raw,
            State = State,
            Layers = layers,
            MuscleDrive = SelfCorrection ? (double[])_muscle.Clone() : drive,
            NeuronErrors = errors,
            SelfCorrected = selfCorrected,
            ErrorMasked = masked
        };
        return LastResult;
    }

    public void ResetStatistics()
    {
        Ticks = 0;
        WrongTicks = 0;
        TotalNeuronErrors = 0;
        MaskedNeuronErrors = 0;
        SelfCorrections = 0;
        ReactionDelayTicks = 0;
    }

    private NeuronLayerSnapshot RunLayer(string name, ThresholdNeuron prototype, double[] inputs)
    {
        var outputs = new bool[Replicas];
        var errors = new bool[Replicas];
        for (int i = 0; i < Replicas; i++)
        {
            bool value = prototype.Fire(inputs);
            if (_random.NextDouble() < ErrorProbability)
            {
                value = !value;
                errors[i] = true;
            }
            outputs[i] = value;
        }
        return new NeuronLayerSnapshot(name, outputs, errors);
    }

    private static WingState ArgMax(double[] values, WingState fallback)
    {
        int best = -1;
        double bestValue = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (values[i] > bestValue + 1e-9)
            {
                bestValue = values[i];
                best = i;
            }
        }
        return best < 0 ? fallback : (WingState)best;
    }

    private static double[] Repeat(double value, int count) => Enumerable.Repeat(value, count).ToArray();

    private static double[] ToInputs(bool[] outputs) => outputs.Select(o => o ? 1.0 : 0.0).ToArray();

    private static double[] Concat(double[] a, double[] b) => a.Concat(b).ToArray();
}
