namespace NeuralDemo.Core;

public enum TurnDirection
{
    None,
    Left,
    Right
}

public sealed class HeadStepResult
{
    public required double LeftEar { get; init; }

    public required double RightEar { get; init; }

    public required double LeftDifference { get; init; }

    public required double RightDifference { get; init; }

    public required double LeftMotor { get; init; }

    public required double RightMotor { get; init; }

    public required double Suppression { get; init; }

    public required TurnDirection Turn { get; init; }

    public required double HeadAngle { get; init; }

    public required bool SqueakActive { get; init; }
}

public sealed class HeadNetwork
{
    public const double MotorDecay = 0.8;
    public const double MotorGain = 0.12;
    public const double MotorSensitivity = 8.0;
    public const double MutualInhibition = 0.3;
    public const double StartThreshold = 0.45;
    public const double StopThreshold = 0.2;
    public const double MaxTurnSpeed = 7.0;
    public const double DirectGain = 25.0;
    public const double BackgroundDecay = 0.9;
    public const double OnsetThreshold = 0.25;
    public const double OnsetGain = 3.0;
    public const double SuppressionDecay = 0.75;

    private readonly Random _random;
    private double _leftMotor;
    private double _rightMotor;
    private double _leftBackground;
    private double _rightBackground;
    private double _suppression;
    private TurnDirection _turn = TurnDirection.None;
    private TurnDirection _lastNonZeroTurn = TurnDirection.None;
    private int _squeakTicksLeft;
    private double _squeakAngle;
    private double _squeakVolume;

    public HeadNetwork(int seed)
    {
        _random = new Random(seed);
    }

    public double HeadAngle { get; set; }

    public double SourceAngle { get; set; } = 60;

    public double Volume { get; set; } = 0.6;

    public double Noise { get; set; } = 0.08;

    public double DeadZone { get; set; } = 0.04;

    public bool AntiJitter { get; set; } = true;

    public long Ticks { get; private set; }

    public long DirectionChanges { get; private set; }

    public long SqueakReactions { get; private set; }

    public double TotalRotation { get; private set; }

    public bool SqueakActive => _squeakTicksLeft > 0;

    public double SqueakAngle => _squeakAngle;

    public void Squeak(double worldAngle, double volume, int durationTicks)
    {
        _squeakAngle = Normalize(worldAngle);
        _squeakVolume = volume;
        _squeakTicksLeft = Math.Max(1, durationTicks);
    }

    public HeadStepResult Step()
    {
        bool squeak = _squeakTicksLeft > 0;
        var (left, right) = Hear(SourceAngle, Volume);
        if (squeak)
        {
            var (sl, sr) = Hear(_squeakAngle, _squeakVolume);
            left += sl;
            right += sr;
            _squeakTicksLeft--;
        }
        left = Math.Max(0, left + (_random.NextDouble() * 2 - 1) * Noise);
        right = Math.Max(0, right + (_random.NextDouble() * 2 - 1) * Noise);

        double onset = Math.Max(left - _leftBackground, right - _rightBackground) - OnsetThreshold;
        _leftBackground = BackgroundDecay * _leftBackground + (1 - BackgroundDecay) * left;
        _rightBackground = BackgroundDecay * _rightBackground + (1 - BackgroundDecay) * right;
        _suppression = SuppressionDecay * _suppression + OnsetGain * Math.Max(0, onset);

        double deadZone = AntiJitter ? DeadZone : 0;
        double rightDiff = Math.Max(0, right - left - deadZone);
        double leftDiff = Math.Max(0, left - right - deadZone);

        double delta;
        if (AntiJitter)
        {
            double gate = 1 - Math.Min(1, _suppression);
            double leftInhibition = _turn == TurnDirection.Right ? MutualInhibition : 0;
            double rightInhibition = _turn == TurnDirection.Left ? MutualInhibition : 0;
            _rightMotor = Math.Max(0, MotorDecay * _rightMotor + gate * MotorGain * Math.Tanh(MotorSensitivity * rightDiff) - rightInhibition);
            _leftMotor = Math.Max(0, MotorDecay * _leftMotor + gate * MotorGain * Math.Tanh(MotorSensitivity * leftDiff) - leftInhibition);

            bool rightOn = _turn == TurnDirection.Right ? _rightMotor > StopThreshold : _rightMotor > StartThreshold;
            bool leftOn = _turn == TurnDirection.Left ? _leftMotor > StopThreshold : _leftMotor > StartThreshold;
            if (rightOn && leftOn)
            {
                rightOn = _rightMotor >= _leftMotor;
                leftOn = !rightOn;
            }

            var newTurn = rightOn ? TurnDirection.Right : leftOn ? TurnDirection.Left : TurnDirection.None;
            if (squeak && newTurn != TurnDirection.None && _turn == TurnDirection.None)
            {
                SqueakReactions++;
            }
            _turn = newTurn;
            delta = _turn switch
            {
                TurnDirection.Right => MaxTurnSpeed * Math.Min(1, _rightMotor / 0.6) * Math.Min(1, 5 * rightDiff),
                TurnDirection.Left => -MaxTurnSpeed * Math.Min(1, _leftMotor / 0.6) * Math.Min(1, 5 * leftDiff),
                _ => 0
            };
        }
        else
        {
            _rightMotor = rightDiff;
            _leftMotor = leftDiff;
            delta = Math.Clamp(DirectGain * (rightDiff - leftDiff), -3 * MaxTurnSpeed, 3 * MaxTurnSpeed);
            var newTurn = Math.Abs(delta) < 1e-9 ? TurnDirection.None : delta > 0 ? TurnDirection.Right : TurnDirection.Left;
            if (squeak && newTurn != TurnDirection.None)
            {
                SqueakReactions++;
            }
            _turn = newTurn;
        }

        if (_turn != TurnDirection.None)
        {
            if (_lastNonZeroTurn != TurnDirection.None && _lastNonZeroTurn != _turn)
            {
                DirectionChanges++;
            }
            _lastNonZeroTurn = _turn;
        }

        HeadAngle = Normalize(HeadAngle + delta);
        TotalRotation += Math.Abs(delta);
        Ticks++;

        return new HeadStepResult
        {
            LeftEar = left,
            RightEar = right,
            LeftDifference = leftDiff,
            RightDifference = rightDiff,
            LeftMotor = _leftMotor,
            RightMotor = _rightMotor,
            Suppression = AntiJitter ? Math.Min(1, _suppression) : 0,
            Turn = _turn,
            HeadAngle = HeadAngle,
            SqueakActive = squeak
        };
    }

    public void ResetStatistics()
    {
        Ticks = 0;
        DirectionChanges = 0;
        SqueakReactions = 0;
        TotalRotation = 0;
        _lastNonZeroTurn = TurnDirection.None;
    }

    public static double Normalize(double angle)
    {
        angle %= 360;
        if (angle > 180)
        {
            angle -= 360;
        }
        if (angle <= -180)
        {
            angle += 360;
        }
        return angle;
    }

    private (double Left, double Right) Hear(double worldAngle, double volume)
    {
        double relative = Normalize(worldAngle - HeadAngle) * Math.PI / 180;
        double side = Math.Sin(relative);
        double behind = 1.0;
        if (Math.Cos(relative) < 0)
        {
            behind = 0.85;
            side = (relative >= 0 ? 1 : -1) * Math.Max(Math.Abs(side), 0.6);
        }
        return (volume * behind * (0.5 - 0.5 * side), volume * behind * (0.5 + 0.5 * side));
    }
}
