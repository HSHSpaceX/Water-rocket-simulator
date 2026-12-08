using WaterRocketSimulator;

internal static class Program
{
    private static int Main()
    {
        var failures = new List<string>();

        Run("topology N bottles uses N-1 connectors", TestTopology, failures);
        Run("four bottles use exactly three connector segments", TestFourBottleConnectorSegments, failures);
        Run("connector losses increase with a narrower bore", TestNarrowConnectorLoss, failures);
        Run("drag reduces apogee", TestDragReducesApogee, failures);
        Run("launch angle changes ballistic range", TestLaunchAngleRange, failures);
        Run("chart series stay aligned and finite", TestSeriesIntegrity, failures);
        Run("CSV exposes the complete telemetry header", TestCsvHeader, failures);
        Run("seven UI languages resolve required labels", TestLocalization, failures);

        if (failures.Count == 0)
        {
            Console.WriteLine("All model and export checks passed.");
            return 0;
        }

        foreach (var failure in failures)
        {
            Console.Error.WriteLine(failure);
        }

        return 1;
    }

    private static void TestTopology()
    {
        for (var bottleCount = 1; bottleCount <= 4; bottleCount++)
        {
            var session = CreateSession(bottleCount);
            session.Connectors = Enumerable
                .Range(0, bottleCount - 1)
                .Select(_ => CreateConnector(14, 80))
                .ToList();
            SimulationEngine.Run(session);
        }

        var invalid = CreateSession(4);
        invalid.Connectors = Enumerable.Range(0, 4)
            .Select(_ => CreateConnector(14, 80))
            .ToList();

        try
        {
            SimulationEngine.Run(invalid);
            throw new InvalidOperationException("Four connectors were incorrectly accepted for four bottles.");
        }
        catch (SimulationValidationException exception)
        {
            Check(exception.Error == SimulationInputError.ConnectorTopology,
                $"Expected ConnectorTopology, got {exception.Error}.");
        }
    }

    private static void TestFourBottleConnectorSegments()
    {
        var connectors = new List<ConnectorInput>
        {
            CreateConnector(16, 70),
            CreateConnector(12, 110),
            CreateConnector(9, 55)
        };
        var session = CreateSession(4);
        session.Connectors = connectors;

        var result = SimulationEngine.Run(session);
        var expectedVolumeMl = connectors.Sum(connector =>
            Math.PI * Math.Pow(connector.InnerDiameterMm / 2.0, 2) *
            connector.LengthMm / 1000.0);

        CheckClose(result.ConnectorVolumeMl, expectedVolumeMl, 1e-7,
            "Connector volume must count each physical connector exactly once.");
    }

    private static void TestNarrowConnectorLoss()
    {
        var wide = CreateSession(2);
        wide.Connectors = [CreateConnector(24, 100)];

        var narrow = CreateSession(2);
        narrow.Connectors = [CreateConnector(8, 100)];

        var wideResult = SimulationEngine.Run(wide);
        var narrowResult = SimulationEngine.Run(narrow);

        Check(narrowResult.MaxConnectorPressureDropBar > wideResult.MaxConnectorPressureDropBar,
            "A narrower connector must produce greater pressure loss.");
    }

    private static void TestDragReducesApogee()
    {
        var lowDrag = CreateSession(1);
        lowDrag.LaunchAngleDegrees = 90;
        lowDrag.DragCoefficient = 0.15;

        var highDrag = CreateSession(1);
        highDrag.LaunchAngleDegrees = 90;
        highDrag.DragCoefficient = 0.9;

        var lowDragResult = SimulationEngine.Run(lowDrag);
        var highDragResult = SimulationEngine.Run(highDrag);

        Check(highDragResult.ApogeeMeters < lowDragResult.ApogeeMeters,
            "Higher drag must reduce apogee.");
    }

    private static void TestLaunchAngleRange()
    {
        var fortyFive = CreateSession(1);
        fortyFive.LaunchAngleDegrees = 45;

        var eighty = CreateSession(1);
        eighty.LaunchAngleDegrees = 80;

        var fortyFiveResult = SimulationEngine.Run(fortyFive);
        var eightyResult = SimulationEngine.Run(eighty);

        Check(fortyFiveResult.RangeMeters > 0,
            "A 45 degree launch must produce a positive range.");
        Check(fortyFiveResult.RangeMeters > eightyResult.RangeMeters * 2,
            "A near-vertical launch should have substantially less range.");
    }

    private static void TestSeriesIntegrity()
    {
        var session = CreateSession(3);
        session.Connectors = [CreateConnector(14, 80), CreateConnector(12, 100)];
        var result = SimulationEngine.Run(session);
        var expectedMetrics = Enum.GetValues<ChartMetric>();

        Check(result.TimeSeconds.Length > 10, "The simulation should export a real time series.");
        Check(result.Series.Count == expectedMetrics.Length,
            "All eight chart metrics must be present.");

        foreach (var metric in expectedMetrics)
        {
            var series = result.Series[metric];
            Check(series.Length == result.TimeSeconds.Length,
                $"{metric} length does not match the time series.");
            Check(series.All(double.IsFinite),
                $"{metric} contains a non-finite value.");
        }
    }

    private static void TestCsvHeader()
    {
        var session = CreateSession(2);
        session.Connectors = [CreateConnector(14, 80)];
        session.ApplyResult(SimulationEngine.Run(session));

        const string expectedHeader =
            "time_s,thrust_N,chamber_pressure_bar,water_mass_kg," +
            "acceleration_m_s2,actual_speed_m_s,connector_pressure_loss_bar," +
            "altitude_m,drag_N";
        var csv = SessionExport.BuildCsv(session);

        Check(csv.Contains(expectedHeader, StringComparison.Ordinal),
            "CSV telemetry header is incomplete.");
    }

    private static void TestLocalization()
    {
        var keys = new[]
        {
            Localization.AppTitle,
            Localization.NewSimulation,
            Localization.Run,
            Localization.Connectors,
            Localization.LaunchAngle,
            Localization.DragCoefficientCd,
            Localization.FrontalArea,
            Localization.Apogee,
            Localization.Range,
            Localization.Settings,
            Localization.ExportCurrent
        };

        foreach (var language in Enum.GetValues<UiLanguage>())
        {
            foreach (var key in keys)
            {
                var text = Localization.Text(language, key);
                Check(!string.IsNullOrWhiteSpace(text) && text != key,
                    $"{language} is missing localization key {key}.");
            }
        }
    }

    private static SimulationSession CreateSession(int bottleCount)
    {
        return new SimulationSession
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"Test {bottleCount} bottle(s)",
            BottleCount = bottleCount,
            BottleVolumeLiters = 2,
            PressureBarAbsolute = 8,
            WaterFillPercent = 35,
            WaterTemperatureCelsius = 20,
            DryMassKg = 0.25,
            WaterDensityKgM3 = 998,
            OutletDiameterMm = 9,
            LaunchAngleDegrees = 90,
            DragCoefficient = 0.45,
            FrontalAreaCm2 = 86.6,
            LiquidDischargeCoefficient = 0.92,
            GasDischargeCoefficient = 0.90,
            Connectors = []
        };
    }

    private static ConnectorInput CreateConnector(double diameterMm, double lengthMm)
    {
        return new ConnectorInput
        {
            InnerDiameterMm = diameterMm,
            LengthMm = lengthMm,
            MinorLossCoefficient = 0.08
        };
    }

    private static void Run(string name, Action test, ICollection<string> failures)
    {
        try
        {
            test();
            Console.WriteLine($"PASS: {name}");
        }
        catch (Exception exception)
        {
            failures.Add($"FAIL: {name}: {exception.Message}");
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void CheckClose(double actual, double expected, double tolerance, string message)
    {
        Check(Math.Abs(actual - expected) <= tolerance,
            $"{message} Actual={actual:R}, expected={expected:R}.");
    }
}
