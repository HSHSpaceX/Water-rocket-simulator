using System.Globalization;

namespace WaterRocketSimulator;

internal enum UiLanguage
{
    English,
    ChineseSimplified,
    Japanese,
    French,
    German,
    Spanish,
    Russian
}

internal enum ChartMetric
{
    Thrust,
    Pressure,
    WaterMass,
    Acceleration,
    Velocity,
    PressureLoss,
    Altitude,
    Drag
}

internal enum SessionPreset
{
    Custom,
    Baseline,
    Lightweight,
    Hydrogen
}

internal enum BottlePreset
{
    HalfLiter,
    OneLiter,
    OneAndQuarterLiter,
    OneAndHalfLiter,
    TwoLiter,
    Custom
}

internal sealed class LanguageOption
{
    public LanguageOption(UiLanguage language, string displayName)
    {
        Language = language;
        DisplayName = displayName;
    }

    public UiLanguage Language { get; }

    public string DisplayName { get; }

    public override string ToString() => DisplayName;
}

internal sealed class MetricOption
{
    public MetricOption(ChartMetric metric)
    {
        Metric = metric;
    }

    public ChartMetric Metric { get; }

    public override string ToString() =>
        Localization.Text(AppLanguage.Current, Localization.MetricKey(Metric));
}

internal sealed class BottlePresetOption
{
    public BottlePresetOption(BottlePreset preset)
    {
        Preset = preset;
    }

    public BottlePreset Preset { get; }

    public override string ToString() =>
        Localization.BottlePresetName(AppLanguage.Current, Preset);
}

internal sealed class ConnectorInput
{
    public double InnerDiameterMm { get; set; } = 12;

    public double LengthMm { get; set; } = 80;

    public double MinorLossCoefficient { get; set; } = 0.08;

    public ConnectorInput Clone()
    {
        return new ConnectorInput
        {
            InnerDiameterMm = InnerDiameterMm,
            LengthMm = LengthMm,
            MinorLossCoefficient = MinorLossCoefficient
        };
    }
}

internal sealed class SimulationSession
{
    public required string Id { get; init; }

    public required string Name { get; set; }

    public bool IsUserNamed { get; set; }

    public string Description { get; set; } = string.Empty;

    public SessionPreset Preset { get; set; } = SessionPreset.Custom;

    public string Gas { get; set; } = "Air";

    public double PressureBarAbsolute { get; set; } = 8;

    public BottlePreset BottlePreset { get; set; } = BottlePreset.TwoLiter;

    public int BottleCount { get; set; } = 1;

    public double BottleVolumeLiters { get; set; } = 2;

    public double OutletDiameterMm { get; set; } = 9;

    public double WaterFillPercent { get; set; } = 35;

    public double WaterTemperatureCelsius { get; set; } = 20;

    public double DryMassKg { get; set; } = 0.25;

    public double WaterDensityKgM3 { get; set; } = 998;

    public double LaunchAngleDegrees { get; set; } = 90;

    public double DragCoefficient { get; set; } = 0.45;

    public double FrontalAreaCm2 { get; set; } = 86.6;

    public double LiquidDischargeCoefficient { get; set; } = 0.92;

    public double GasDischargeCoefficient { get; set; } = 0.90;

    public double RodLengthMm { get; set; } = 0;

    public List<ConnectorInput> Connectors { get; set; } = [];

    public double TotalImpulseNs { get; set; }

    public double BurnTimeSeconds { get; set; }

    public double FlightTimeSeconds { get; set; }

    public double ApogeeMeters { get; set; }

    public double RangeMeters { get; set; }

    public double MaxSpeedMs { get; set; }

    public double DragLossJoules { get; set; }

    public double SpecificImpulseSeconds { get; set; }

    public double DeltaVms { get; set; }

    public double PeakThrustN { get; set; }

    public double MaxConnectorPressureDropBar { get; set; }

    public double ConnectorVolumeMl { get; set; }

    public double BottleneckDiameterMm { get; set; }

    public double PropellantMassKg { get; set; }

    public double InitialGasVolumeLiters { get; set; }

    public int SampleCount { get; set; }

    public int IntegrationSteps { get; set; }

    public DateTimeOffset? LastRunUtc { get; set; }

    public string ModelAssumptions { get; set; } = string.Empty;

    public double[] TimeSeconds { get; set; } = [];

    public IReadOnlyDictionary<ChartMetric, double[]> Series { get; set; } =
        Enum.GetValues<ChartMetric>().ToDictionary(metric => metric, _ => Array.Empty<double>());

    public bool HasResult => SampleCount > 0;

    public static SimulationSession CreateBaseline()
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Preset = SessionPreset.Baseline,
            Name = "Baseline - 8 bar",
            BottlePreset = BottlePreset.TwoLiter,
            BottleCount = 1,
            BottleVolumeLiters = 2,
            PressureBarAbsolute = 8,
            WaterFillPercent = 35,
            OutletDiameterMm = 9,
            DryMassKg = 0.25,
            Connectors = []
        };
    }

    public static SimulationSession CreateLightweight()
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Preset = SessionPreset.Lightweight,
            Name = "Lightweight - 10 bar",
            BottlePreset = BottlePreset.OneAndHalfLiter,
            BottleCount = 1,
            BottleVolumeLiters = 1.5,
            PressureBarAbsolute = 10,
            WaterFillPercent = 30,
            OutletDiameterMm = 8.5,
            DryMassKg = 0.18,
            Connectors = []
        };
    }

    public static SimulationSession CreateHydrogen()
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Preset = SessionPreset.Hydrogen,
            Name = "Hydrogen profile",
            Gas = "Hydrogen",
            BottlePreset = BottlePreset.TwoLiter,
            BottleCount = 2,
            BottleVolumeLiters = 2,
            PressureBarAbsolute = 6,
            WaterFillPercent = 40,
            OutletDiameterMm = 10,
            DryMassKg = 0.32,
            Connectors =
            [
                new ConnectorInput
                {
                    InnerDiameterMm = 14,
                    LengthMm = 90,
                    MinorLossCoefficient = 0.08
                }
            ]
        };
    }

    public SimulationSession Duplicate()
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Preset = SessionPreset.Custom,
            Name = $"{Name} ({Localization.CopySuffix(AppLanguage.Current)})",
            IsUserNamed = true,
            Description = Description,
            Gas = Gas,
            PressureBarAbsolute = PressureBarAbsolute,
            BottlePreset = BottlePreset,
            BottleCount = BottleCount,
            BottleVolumeLiters = BottleVolumeLiters,
            OutletDiameterMm = OutletDiameterMm,
            WaterFillPercent = WaterFillPercent,
            WaterTemperatureCelsius = WaterTemperatureCelsius,
            DryMassKg = DryMassKg,
            WaterDensityKgM3 = WaterDensityKgM3,
            LaunchAngleDegrees = LaunchAngleDegrees,
            DragCoefficient = DragCoefficient,
            FrontalAreaCm2 = FrontalAreaCm2,
            LiquidDischargeCoefficient = LiquidDischargeCoefficient,
            GasDischargeCoefficient = GasDischargeCoefficient,
            RodLengthMm = RodLengthMm,
            Connectors = Connectors.Select(connector => connector.Clone()).ToList(),
            TotalImpulseNs = TotalImpulseNs,
            BurnTimeSeconds = BurnTimeSeconds,
            FlightTimeSeconds = FlightTimeSeconds,
            ApogeeMeters = ApogeeMeters,
            RangeMeters = RangeMeters,
            MaxSpeedMs = MaxSpeedMs,
            DragLossJoules = DragLossJoules,
            SpecificImpulseSeconds = SpecificImpulseSeconds,
            DeltaVms = DeltaVms,
            PeakThrustN = PeakThrustN,
            MaxConnectorPressureDropBar = MaxConnectorPressureDropBar,
            ConnectorVolumeMl = ConnectorVolumeMl,
            BottleneckDiameterMm = BottleneckDiameterMm,
            PropellantMassKg = PropellantMassKg,
            InitialGasVolumeLiters = InitialGasVolumeLiters,
            SampleCount = SampleCount,
            IntegrationSteps = IntegrationSteps,
            LastRunUtc = LastRunUtc,
            ModelAssumptions = ModelAssumptions,
            TimeSeconds = TimeSeconds.ToArray(),
            Series = Series.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.ToArray())
        };
    }

    public void ApplyResult(SimulationRunResult result)
    {
        TotalImpulseNs = result.TotalImpulseNs;
        BurnTimeSeconds = result.BurnTimeSeconds;
        FlightTimeSeconds = result.FlightTimeSeconds;
        ApogeeMeters = result.ApogeeMeters;
        RangeMeters = result.RangeMeters;
        MaxSpeedMs = result.MaxSpeedMs;
        DragLossJoules = result.DragLossJoules;
        SpecificImpulseSeconds = result.SpecificImpulseSeconds;
        DeltaVms = result.DeltaVms;
        PeakThrustN = result.PeakThrustN;
        MaxConnectorPressureDropBar = result.MaxConnectorPressureDropBar;
        ConnectorVolumeMl = result.ConnectorVolumeMl;
        BottleneckDiameterMm = result.BottleneckDiameterMm;
        PropellantMassKg = result.PropellantMassKg;
        InitialGasVolumeLiters = result.InitialGasVolumeLiters;
        IntegrationSteps = result.IntegrationSteps;
        LastRunUtc = DateTimeOffset.UtcNow;
        ModelAssumptions = result.ModelAssumptions;
        TimeSeconds = result.TimeSeconds;
        Series = result.Series;
        SampleCount = result.TimeSeconds.Length;
    }

    public string FormatLocalizedMetricSummary()
    {
        var totalVolume = BottleCount * BottleVolumeLiters;
        return string.Format(
            CultureInfo.CurrentCulture,
            Localization.Text(AppLanguage.Current, Localization.SessionSummaryFormat),
            Localization.GasName(AppLanguage.Current, Gas),
            totalVolume,
            PressureBarAbsolute,
            WaterFillPercent);
    }

    public static double GetBottleCapacity(BottlePreset preset)
    {
        return preset switch
        {
            BottlePreset.HalfLiter => 0.5,
            BottlePreset.OneLiter => 1.0,
            BottlePreset.OneAndQuarterLiter => 1.25,
            BottlePreset.OneAndHalfLiter => 1.5,
            BottlePreset.TwoLiter => 2.0,
            _ => 0
        };
    }
}
