using System.Globalization;

namespace ElectricCalcApp.Services;

public static class ElectricalCalculationEngine
{
    private const double CopperResistivity = 0.0175;
    private const double AluminumResistivity = 0.0282;
    private static readonly double[] StandardSections = [1.5, 2.5, 4, 6, 10, 16, 25, 35, 50, 70, 95, 120];
    private static readonly double[] BreakerRatings = [6, 10, 16, 20, 25, 32, 40, 50, 63];
    private static readonly double[] CopperAmpacityScreen = [16, 21, 28, 36, 50, 68, 89, 110, 134, 171, 207, 239];
    private static readonly double[] AluminumAmpacityScreen = [12, 16, 22, 28, 39, 53, 70, 86, 104, 133, 161, 186];
    private static readonly string[] GeneralSafetyNotes =
    [
        "Estimate only. It is not a substitute for a design by a qualified electrical professional.",
        "Cable ampacity, protective-device coordination, installation method, ambient temperature, grouping, and local regulations must be checked separately."
    ];

    public static CalculatorResult Calculate(string calculatorId, IReadOnlyDictionary<string, string> values)
    {
        Validate(calculatorId, values);

        return calculatorId switch
        {
            "cable-sizing" => CableSizing(values),
            "voltage-drop" => VoltageDrop(values),
            "kw-a" => KilowattsAndAmps(values),
            "ohms-law" => OhmsLaw(values),
            "breaker" => Breaker(values),
            "room-lighting" => RoomLighting(values),
            "energy-use" => EnergyUse(values),
            "led-savings" => LedSavings(values),
            "led-strip" => LedStrip(values),
            "ip-helper" => IpHelper(values),
            "ev-charger" => EvCharger(values),
            "circuit-load" => CircuitLoad(values),
            "panel-sizing" => PanelSizing(values),
            "solar-dc" => SolarDc(values),
            "ups-battery" => UpsBattery(values),
            "generator" => Generator(values),
            "led-driver" => LedDriver(values),
            "rcd-rcbo" => RcdRcbo(values),
            "conduit-fill" => ConduitFill(values),
            "awg-mm2" => AwgMm2(values),
            _ => throw new ArgumentException("Select a calculator from the catalog.", nameof(calculatorId))
        };
    }

    private static void Validate(string calculatorId, IReadOnlyDictionary<string, string> values)
    {
        var calculator = ElectricalCalculatorService.Catalog.FirstOrDefault(item => item.Id == calculatorId)
            ?? throw new ArgumentException("Select a calculator from the catalog.", nameof(calculatorId));

        foreach (var field in calculator.Fields)
        {
            if (!values.TryGetValue(field.Key, out var raw) || string.IsNullOrWhiteSpace(raw))
                throw new ArgumentException($"Въведете стойност за {field.Label}.");

            if (field.Type == CalculatorFieldType.Number)
            {
                if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
                    throw new ArgumentException($"Въведете валидно число за {field.Label}.");
                if (field.Minimum.HasValue && number < field.Minimum.Value || field.Maximum.HasValue && number > field.Maximum.Value)
                    throw new ArgumentException($"{field.Label} трябва да е между {field.Minimum?.ToString(CultureInfo.InvariantCulture) ?? "произволна стойност"} и {field.Maximum?.ToString(CultureInfo.InvariantCulture) ?? "произволна стойност"}.");
            }
            else if (field.Options is not null && !field.Options.Any(option => option.Value == raw))
            {
                throw new ArgumentException($"Изберете валидна опция за {field.Label}.");
            }
        }

        if (calculatorId == "ohms-law" && GetChoice(values, "first") == GetChoice(values, "second"))
            throw new ArgumentException("Изберете две различни известни величини.");
    }

    private static double GetNumber(IReadOnlyDictionary<string, string> values, string key) =>
        double.Parse(values[key], NumberStyles.Float, CultureInfo.InvariantCulture);

    private static string GetChoice(IReadOnlyDictionary<string, string> values, string key) => values[key];
    private static double NominalVoltage(string phase) => phase == "three" ? 400 : 230;
    private static string F(double value, string format = "N2") => value.ToString(format, CultureInfo.InvariantCulture);
    private static string Percent(double value) => $"{F(value)}%";
    private static string Money(double value) => $"{F(value)} €";
    private static string MaterialName(string value) => value == "aluminum" ? "Aluminum" : "Copper";
    private static double Resistivity(string material) => material == "aluminum" ? AluminumResistivity : CopperResistivity;
    private static double CurrentForPower(double watts, double voltage, string phase, double powerFactor) =>
        watts / (phase == "three" ? Math.Sqrt(3) * voltage * powerFactor : voltage * powerFactor);

    private sealed record CableSectionChoice(double VoltageDropSection, double AmpacitySection, double MinimumCalculatedSection, double RecommendedSection);

    private static double VoltageDrop(double current, double length, double section, string material, string phase)
    {
        var phaseMultiplier = phase == "three" ? Math.Sqrt(3) : 2;
        return phaseMultiplier * length * current * Resistivity(material) / section;
    }

    private static double StandardSectionAtLeast(double required, string errorMessage)
    {
        foreach (var section in StandardSections)
        {
            if (section >= required)
                return section;
        }

        throw new ArgumentException(errorMessage);
    }

    private static CableSectionChoice ChooseCableSection(double current, double length, double voltage, string material, string phase, double maximumDropPercent)
    {
        var voltageDropSection = (phase == "three" ? Math.Sqrt(3) : 2) * length * current * Resistivity(material) / (voltage * maximumDropPercent / 100);
        var ampacityScreen = material == "aluminum" ? AluminumAmpacityScreen : CopperAmpacityScreen;
        var ampacityIndex = Array.FindIndex(ampacityScreen, value => value >= current);
        if (ampacityIndex < 0)
            throw new ArgumentException("Current exceeds this calculator’s preliminary screen (maximum 120 mm²). A project-specific design is required.");

        var ampacitySection = StandardSections[ampacityIndex];
        var minimum = Math.Max(voltageDropSection, ampacitySection);
        var recommended = StandardSectionAtLeast(minimum, "Required section exceeds 120 mm²; a project-specific design is required.");
        return new CableSectionChoice(voltageDropSection, ampacitySection, minimum, recommended);
    }

    private static MaterialResult MaterialResultFor(string material, double section, double current, double length, double voltage, string phase, double maximumDropPercent)
    {
        var drop = VoltageDrop(current, length, section, material, phase);
        var percent = drop / voltage * 100;
        var rating = percent <= maximumDropPercent ? "Within the selected voltage-drop limit" : "Above the selected voltage-drop limit";
        var loopResistance = (phase == "three" ? Math.Sqrt(3) : 2) * length * Resistivity(material) / section;
        return new MaterialResult(MaterialName(material), $"{F(section)} mm²", $"{F(drop)} V", Percent(percent), $"{F(loopResistance)} Ω", rating);
    }

    private static MaterialResult CompareCableMaterial(string material, double current, double length, double voltage, string phase, double maximumDropPercent)
    {
        try
        {
            var sizing = ChooseCableSection(current, length, voltage, material, phase, maximumDropPercent);
            return MaterialResultFor(material, sizing.RecommendedSection, current, length, voltage, phase, maximumDropPercent);
        }
        catch (ArgumentException)
        {
            return new MaterialResult(MaterialName(material), "—", "—", "—", "—", "Outside the published preliminary range");
        }
    }

    private static MaterialResult CompareSolarMaterial(string material, double current, double length, double voltage, double maximumDropPercent)
    {
        try
        {
            var requiredSection = 2 * length * current * Resistivity(material) / (voltage * maximumDropPercent / 100);
            var section = StandardSectionAtLeast(requiredSection, "Required section exceeds 120 mm².");
            return MaterialResultFor(material, section, current, length, voltage, "single", maximumDropPercent);
        }
        catch (ArgumentException)
        {
            return new MaterialResult(MaterialName(material), "—", "—", "—", "—", "Outside the published section range");
        }
    }

    private static CalculatorResult CableSizing(IReadOnlyDictionary<string, string> values)
    {
        var phase = GetChoice(values, "phase");
        var voltage = GetNumber(values, "voltage");
        var powerFactor = GetNumber(values, "powerFactor");
        var current = GetChoice(values, "mode") == "power"
            ? CurrentForPower(GetNumber(values, "load") * 1000, voltage, phase, powerFactor)
            : GetNumber(values, "load");
        var length = GetNumber(values, "length");
        var maxDrop = GetNumber(values, "maxDrop");
        var selectedMaterial = GetChoice(values, "material");
        var selectedSizing = ChooseCableSection(current, length, voltage, selectedMaterial, phase, maxDrop);
        var section = selectedSizing.RecommendedSection;
        var voltageDrop = VoltageDrop(current, length, section, selectedMaterial, phase);
        var comparisons = new[]
        {
            CompareCableMaterial("copper", current, length, voltage, phase, maxDrop),
            CompareCableMaterial("aluminum", current, length, voltage, phase, maxDrop)
        };

        return new CalculatorResult(
            "Estimated standard conductor size",
            $"{F(section)} mm² {MaterialName(selectedMaterial)}",
            $"Estimated current is {F(current)} A. The selected material reaches {F(voltageDrop)} V ({Percent(voltageDrop / voltage * 100)}) drop at {F(section)} mm².",
            [
                new("Load current", $"{F(current)} A", GetChoice(values, "mode") == "power" ? "I = P ÷ (V × cos φ) for single-phase, or P ÷ (√3 × V × cos φ) for three-phase." : "The supplied current is used directly."),
                new("Supply voltage", $"{F(voltage)} V", phase == "three" ? "Nominal three-phase line voltage." : "Nominal single-phase voltage."),
                new("Selected material", MaterialName(selectedMaterial), $"Conductor resistivity used: {F(Resistivity(selectedMaterial), "0.000000")} Ω·mm²/m at the model reference temperature."),
                new("Section required by voltage drop", $"{F(selectedSizing.VoltageDropSection)} mm²", "S = phase factor × one-way length × current × resistivity ÷ allowable voltage drop."),
                new("Section from preliminary ampacity screen", $"{F(selectedSizing.AmpacitySection)} mm²", "Uses OEG’s published screening values; it is not a normative ampacity table."),
                new("Minimum calculated section", $"{F(selectedSizing.MinimumCalculatedSection)} mm²", "The greater of the voltage-drop requirement and preliminary ampacity screen."),
                new("Estimated voltage drop", $"{F(voltageDrop)} V ({Percent(voltageDrop / voltage * 100)})", "Single-phase: 2 × L × I × ρ ÷ S. Three-phase: √3 × L × I × ρ ÷ S."),
                new("Allowed voltage drop", Percent(maxDrop), $"Target drop: {F(voltage * maxDrop / 100)} V at {F(voltage)} V.")
            ],
            [.. GeneralSafetyNotes, "The ampacity figures are OEG’s conservative preliminary screen for a stated reference case, not a normative table. Confirm conductor installation, insulation, ambient temperature, grouping, and protection coordination."] ,
            comparisons);
    }

    private static CalculatorResult VoltageDrop(IReadOnlyDictionary<string, string> values)
    {
        var phase = GetChoice(values, "phase");
        var voltage = GetNumber(values, "voltage");
        var current = GetNumber(values, "current");
        var section = GetNumber(values, "section");
        var length = GetNumber(values, "length");
        var material = GetChoice(values, "material");
        var drop = VoltageDrop(current, length, section, material, phase);
        var dropPercent = drop / voltage * 100;
        var assessment = dropPercent <= 3 ? "Good" : dropPercent <= 5 ? "Acceptable" : "High";
        var comparisons = new[]
        {
            MaterialResultFor("copper", section, current, length, voltage, phase, 3),
            MaterialResultFor("aluminum", section, current, length, voltage, phase, 3)
        };

        return new CalculatorResult(
            "Voltage drop",
            $"{F(drop)} V ({Percent(dropPercent)})",
            $"For {F(current)} A over {F(length)} m using {F(section)} mm² {MaterialName(material)}, OEG’s model estimates a drop of {F(drop)} V.",
            [
                new("Conductor resistance", $"{F(Resistivity(material) / section)} Ω/m", "R = resistivity ÷ cross-sectional area."),
                new("Voltage-drop model", $"{F(drop)} V", "Single-phase: 2 × I × L × ρ ÷ S. Three-phase: √3 × I × L × ρ ÷ S."),
                new("Percentage of supply", Percent(dropPercent), "Voltage drop ÷ system voltage × 100."),
                new("Assessment", assessment, "OEG thresholds: up to 3%, up to 5%, and above 5%."),
                new("Approximate receiving voltage", $"{F(voltage - drop)} V", "Supply voltage minus estimated line drop.")
            ],
            [.. GeneralSafetyNotes, "The model includes conductor resistance only and does not model cable reactance, temperature correction, or connection resistance."],
            comparisons);
    }

    private static CalculatorResult KilowattsAndAmps(IReadOnlyDictionary<string, string> values)
    {
        var direction = GetChoice(values, "direction");
        var phase = GetChoice(values, "phase");
        var voltage = NominalVoltage(phase);
        var powerFactor = GetNumber(values, "powerFactor");
        var phaseFactor = phase == "three" ? Math.Sqrt(3) : 1;
        var input = GetNumber(values, "value");
        var current = direction == "kw-to-a" ? input * 1000 / (phaseFactor * voltage * powerFactor) : input;
        var power = direction == "kw-to-a" ? input : current * phaseFactor * voltage * powerFactor / 1000;

        return new CalculatorResult(
            direction == "kw-to-a" ? "Estimated current" : "Estimated active power",
            direction == "kw-to-a" ? $"{F(current)} A" : $"{F(power)} kW",
            direction == "kw-to-a" ? $"{F(input)} kW requires approximately {F(current)} A at {F(voltage)} V." : $"{F(current)} A corresponds to approximately {F(power)} kW at {F(voltage)} V.",
            [
                new("Supply", phase == "three" ? "Three-phase, 400 V" : "Single-phase, 230 V", "Nominal supply voltage used in the calculation."),
                new("Power factor", F(powerFactor), "cos φ for AC active-power conversion."),
                new("Formula", direction == "kw-to-a" ? "I = P ÷ (V × cos φ)" : "P = V × I × cos φ", phase == "three" ? "Three-phase calculation includes √3." : "Single-phase calculation."),
                new("Result", direction == "kw-to-a" ? $"{F(current)} A" : $"{F(power)} kW", phase == "three" ? "Three-phase multiplier: √3." : "Single-phase multiplier: 1.")
            ],
            ["For non-sinusoidal or motor loads, real current can differ; check equipment ratings and manufacturer data."]);
    }

    private static CalculatorResult OhmsLaw(IReadOnlyDictionary<string, string> values)
    {
        var first = GetChoice(values, "first");
        var second = GetChoice(values, "second");
        var a = GetNumber(values, "firstValue");
        var b = GetNumber(values, "secondValue");
        var known = new Dictionary<string, double> { [first] = a, [second] = b };
        double voltage;
        double current;
        double resistance;
        double power;

        if (known.ContainsKey("voltage") && known.ContainsKey("current"))
        {
            voltage = known["voltage"]; current = known["current"]; resistance = voltage / current; power = voltage * current;
        }
        else if (known.ContainsKey("voltage") && known.ContainsKey("resistance"))
        {
            voltage = known["voltage"]; resistance = known["resistance"]; current = voltage / resistance; power = voltage * current;
        }
        else if (known.ContainsKey("voltage") && known.ContainsKey("power"))
        {
            voltage = known["voltage"]; power = known["power"]; current = power / voltage; resistance = voltage / current;
        }
        else if (known.ContainsKey("current") && known.ContainsKey("resistance"))
        {
            current = known["current"]; resistance = known["resistance"]; voltage = current * resistance; power = voltage * current;
        }
        else if (known.ContainsKey("current") && known.ContainsKey("power"))
        {
            current = known["current"]; power = known["power"]; voltage = power / current; resistance = voltage / current;
        }
        else
        {
            resistance = known["resistance"]; power = known["power"]; current = Math.Sqrt(power / resistance); voltage = current * resistance;
        }

        return new CalculatorResult(
            "Ohm’s law results",
            $"{F(voltage)} V",
            $"From {first} = {F(a)} and {second} = {F(b)}, the derived current is {F(current)} A, resistance is {F(resistance)} Ω, and power is {F(power)} W.",
            [
                new("Voltage", $"{F(voltage)} V", "V = I × R, or derived from the known pair."),
                new("Current", $"{F(current)} A", "I = V ÷ R; power combinations use P = V × I."),
                new("Resistance", $"{F(resistance)} Ω", "R = V ÷ I."),
                new("Power", $"{F(power)} W", "P = V × I = I² × R = V² ÷ R.")
            ],
            ["This calculation assumes a simple resistive DC or equivalent load."]);
    }

    private static CalculatorResult Breaker(IReadOnlyDictionary<string, string> values)
    {
        var phase = GetChoice(values, "phase");
        var voltage = GetNumber(values, "voltage");
        var powerFactor = GetNumber(values, "powerFactor");
        var current = CurrentForPower(GetNumber(values, "power") * 1000, voltage, phase, powerFactor);
        var type = GetChoice(values, "loadType");
        var reserveFactor = type switch { "resistive" => 1.15, "lighting" => 1.2, _ => 1.25 };
        var designCurrent = current * reserveFactor;
        var suggestedRating = BreakerRatings.FirstOrDefault(rating => rating >= designCurrent);
        if (suggestedRating == 0)
            throw new ArgumentException("Calculated design current exceeds 63 A; a project-specific design is required.");

        return new CalculatorResult(
            "Illustrative breaker rating",
            $"{F(suggestedRating, "0")} A",
            $"Estimated operating current is {F(current)} A; the OEG load-type reserve gives {F(designCurrent)} A and a next standard rating of {F(suggestedRating, "0")} A.",
            [
                new("Load current", $"{F(current)} A", phase == "three" ? "I = P ÷ (√3 × V × cos φ)." : "I = P ÷ (V × cos φ)."),
                new("Design current with reserve", $"{F(designCurrent)} A", $"Load current × {F(reserveFactor, "0.00")} for the selected load type."),
                new("Suggested standard rating", $"{F(suggestedRating, "0")} A", "Next rating from OEG’s published 6–63 A list."),
                new("Load type", type, "The reserve factor is an estimate; it does not select a breaker curve or verify coordination.")
            ],
            [.. GeneralSafetyNotes, "Breaker rating and trip curve must be coordinated with conductor ampacity, fault current, and equipment requirements. The suggested rating is not a safety approval."]);
    }

    private static CalculatorResult RoomLighting(IReadOnlyDictionary<string, string> values)
    {
        var room = GetChoice(values, "room");
        var lux = room switch
        {
            "living" => 200d,
            "bedroom" or "warehouse" => 150d,
            "kitchen" => 300d,
            "office" => 500d,
            "bathroom" => 200d,
            "custom" => GetNumber(values, "targetLux"),
            _ => 150d
        };
        var area = GetNumber(values, "area");
        var lumens = GetNumber(values, "lumens");
        var requiredLumens = area * lux;
        var fixtures = Math.Ceiling(requiredLumens / lumens);

        return new CalculatorResult(
            "Estimated lighting quantity",
            $"{F(fixtures, "0")} fixtures",
            $"OEG’s lumen method estimates {F(requiredLumens, "N0")} lm total output and {F(fixtures, "0")} fixtures for the selected area and room target.",
            [
                new("Target illuminance", $"{F(lux, "0")} lx", "Illustrative target chosen by room type; verify with a lighting design standard for the actual task."),
                new("Required total luminous flux", $"{F(requiredLumens, "N0")} lm", "Room area × target illuminance."),
                new("Fixture count", F(fixtures, "0"), "Required total lumens ÷ lumens per fixture, rounded up.")
            ],
            ["This OEG estimate does not account for mounting height, reflectance, luminaire distribution, losses, glare, or uniformity."]);
    }

    private static CalculatorResult EnergyUse(IReadOnlyDictionary<string, string> values)
    {
        var power = GetNumber(values, "power");
        var daily = power * GetNumber(values, "hours") / 1000;
        var monthly = daily * GetNumber(values, "days");
        var tariff = GetNumber(values, "tariff");
        var monthlyCost = monthly * tariff;

        return new CalculatorResult(
            "Estimated electricity use",
            $"{F(monthly)} kWh / month",
            $"Estimated cost is {Money(monthlyCost)} per month at the entered tariff.",
            [
                new("Daily energy", $"{F(daily)} kWh", "Power in watts × hours per day ÷ 1,000."),
                new("Monthly energy", $"{F(monthly)} kWh", "Daily energy × days per month."),
                new("Monthly cost", Money(monthlyCost), "Monthly kWh × entered tariff per kWh."),
                new("Annualized cost", Money(monthlyCost * 12), "Monthly cost × 12; assumes the entered usage repeats each month.")
            ],
            ["Tariff, taxes, and fixed charges are not checked against a utility bill."]);
    }

    private static CalculatorResult LedSavings(IReadOnlyDictionary<string, string> values)
    {
        var count = GetNumber(values, "count");
        var oldPower = GetNumber(values, "oldPower");
        var newPower = GetNumber(values, "newPower");
        if (oldPower <= newPower)
            throw new ArgumentException("Existing lamp power must be greater than LED lamp power for this savings calculation.");
        var hoursPerMonth = GetNumber(values, "hours") * GetNumber(values, "days");
        var savedEnergy = (oldPower - newPower) * count * hoursPerMonth / 1000;
        var savedCost = savedEnergy * GetNumber(values, "tariff");
        var oldEnergy = oldPower * count * hoursPerMonth / 1000;
        var newEnergy = newPower * count * hoursPerMonth / 1000;
        var savedPercent = (oldPower - newPower) / oldPower * 100;

        return new CalculatorResult(
            "Estimated LED savings",
            $"{F(savedEnergy)} kWh / month",
            $"Estimated savings are {Money(savedCost)} per month and {Money(savedCost * 12)} per year.",
            [
                new("Existing lighting", $"{F(oldEnergy)} kWh / month", "Existing watts × quantity × daily hours × days per month ÷ 1,000."),
                new("LED lighting", $"{F(newEnergy)} kWh / month", "LED watts × quantity × daily hours × days per month ÷ 1,000."),
                new("Energy saved", $"{F(savedEnergy)} kWh / month", "Existing energy minus LED energy."),
                new("Energy reduction", Percent(savedPercent), "Power reduction ÷ existing lamp power × 100."),
                new("Monthly cost saved", Money(savedCost), "Monthly energy saved × entered tariff."),
                new("Annual cost saved", Money(savedCost * 12), "Monthly savings × 12.")
            ],
            ["The comparison assumes equal daily operating time and similar useful light output. Purchase price and lamp lifetime are not included."]);
    }

    private static CalculatorResult LedStrip(IReadOnlyDictionary<string, string> values)
    {
        var power = GetNumber(values, "length") * GetNumber(values, "powerPerMeter");
        var voltage = GetNumber(values, "voltage");
        var supplyPower = power * (1 + GetNumber(values, "reserve") / 100);
        var current = supplyPower / voltage;
        var standard = new[] { 30, 36, 45, 60, 75, 100, 120, 150, 200, 240, 300, 360, 500 }
            .FirstOrDefault(rating => rating >= supplyPower);
        if (standard == 0)
            standard = (int)Math.Ceiling(supplyPower / 50) * 50;

        return new CalculatorResult(
            "LED supply estimate",
            $"{standard} W standard supply",
            $"The strip uses {F(power)} W. OEG’s standard rating list rounds the calculated {F(supplyPower)} W requirement up to {standard} W.",
            [
                new("Strip power", $"{F(power)} W", "Length × rated watts per meter."),
                new("Operating current", $"{F(power / voltage)} A", "Strip power ÷ strip voltage."),
                new("Supply with reserve", $"{F(supplyPower)} W", "Strip power × (1 + reserve percentage)."),
                new("Recommended standard rating", $"{standard} W", "Next rating from OEG’s published supply list."),
                new("Supply current", $"{F(current)} A", "Recommended supply power ÷ output voltage.")
            ],
            ["Check the strip voltage, controller rating, connection limits, and voltage drop along the strip."]);
    }

    private static CalculatorResult IpHelper(IReadOnlyDictionary<string, string> values)
    {
        var location = GetChoice(values, "location");
        var dust = GetChoice(values, "dust");
        var moisture = GetChoice(values, "moisture");
        var water = GetChoice(values, "water");
        var environment = GetChoice(values, "environment");
        var code = "IP20";
        if (moisture is "humid" or "bathroom" || water == "splash")
            code = "IP44";
        if (dust == "medium")
            code = "IP54";
        if (location == "outdoor" || dust == "high" || water == "jets" || environment == "yard")
            code = "IP65";
        if (environment == "industrial" && (dust == "high" || water == "jets"))
            code = "IP66";
        if (water == "temporary")
            code = "IP67";

        return new CalculatorResult(
            "Illustrative IP rating",
            code,
            $"OEG’s selection rules return {code} for the entered location, dust, moisture, and water-exposure inputs.",
            [
                new("Location", location, "OEG input used by the rating selection rules."),
                new("Dust exposure", dust, "OEG input used by the rating selection rules."),
                new("Moisture", moisture, "OEG input used by the rating selection rules."),
                new("Water exposure", water, "OEG input used by the rating selection rules."),
                new("Environment", environment, "OEG input used by the rating selection rules."),
                new("Indicative rating", code, "Confirm the required IP code and product certification for the actual location.")
            ],
            ["This is a screening helper, not a certification or guarantee that a product is suitable for the application."]);
    }

    private static CalculatorResult EvCharger(IReadOnlyDictionary<string, string> values)
    {
        var phase = GetChoice(values, "phase");
        var voltage = NominalVoltage(phase);
        var powerFactor = GetNumber(values, "powerFactor");
        var current = CurrentForPower(GetNumber(values, "power") * 1000, voltage, phase, powerFactor);
        var length = GetNumber(values, "length");
        var maxDrop = GetNumber(values, "maxDrop");
        var material = GetChoice(values, "material");
        var sizing = ChooseCableSection(current, length, voltage, material, phase, maxDrop);
        var section = sizing.RecommendedSection;
        var drop = VoltageDrop(current, length, section, material, phase);
        var breaker = BreakerRatings.FirstOrDefault(rating => rating >= current * 1.1);
        var comparisons = new[]
        {
            CompareCableMaterial("copper", current, length, voltage, phase, maxDrop),
            CompareCableMaterial("aluminum", current, length, voltage, phase, maxDrop)
        };

        return new CalculatorResult(
            "EV charger estimate",
            $"{F(current)} A · {F(section)} mm² {MaterialName(material)}",
            $"Estimated charging current is {F(current)} A; voltage-drop sizing gives {F(section)} mm² {MaterialName(material)} at the entered route length.",
            [
                new("Charging power", $"{F(GetNumber(values, "power"))} kW", "User-entered charger power."),
                new("Estimated current", $"{F(current)} A", phase == "three" ? "P ÷ (√3 × 400 V × cos φ)." : "P ÷ (230 V × cos φ)."),
                new("Section required by voltage drop", $"{F(sizing.VoltageDropSection)} mm²", "Calculated from the selected maximum drop and OEG’s material resistivity."),
                new("Section from preliminary ampacity screen", $"{F(sizing.AmpacitySection)} mm²", "OEG conservative screening value; not a normative ampacity table."),
                new("Estimated cable size", $"{F(section)} mm² {MaterialName(material)}", $"Selected for a maximum {Percent(maxDrop)} drop at the entered distance."),
                new("Voltage drop", $"{F(drop)} V ({Percent(drop / voltage * 100)})", "Single-phase: 2 × L × I × ρ ÷ S. Three-phase: √3 × L × I × ρ ÷ S."),
                new("Indicative breaker", breaker == 0 ? "Above 63 A — project required" : $"{F(breaker, "0")} A", "Next OEG standard rating at or above 1.1 × operating current.")
            ],
            [.. GeneralSafetyNotes, "EV circuit design requires dedicated protective-device, earthing, and installation checks by a qualified professional."],
            comparisons);
    }

    private static CalculatorResult CircuitLoad(IReadOnlyDictionary<string, string> values)
    {
        var connected = GetNumber(values, "load1") + GetNumber(values, "load2") + GetNumber(values, "load3");
        var demand = connected * GetNumber(values, "simultaneity");
        var phase = GetChoice(values, "phase");
        var voltage = NominalVoltage(phase);
        var powerFactor = GetNumber(values, "powerFactor");
        var current = CurrentForPower(demand, voltage, phase, powerFactor);
        if (connected <= 0)
            throw new ArgumentException("Enter a positive total circuit load.");
        var breaker = BreakerRatings.FirstOrDefault(rating => rating >= current * 1.1);

        return new CalculatorResult(
            "Estimated circuit demand",
            $"{F(demand)} W · {F(current)} A",
            $"Connected load is {F(connected / 1000)} kW. OEG’s entered diversity factor gives {F(demand / 1000)} kW design demand.",
            [
                new("Installed load", $"{F(connected / 1000)} kW", "Sum of the three entered loads, converted to kW."),
                new("Demand load", $"{F(demand / 1000)} kW", "Installed load × user-entered diversity factor."),
                new("Estimated current", $"{F(current)} A", phase == "three" ? "P ÷ (√3 × 400 V × cos φ)." : "P ÷ (230 V × cos φ)."),
                new("Indicative breaker", breaker == 0 ? "Above 63 A — split/design required" : $"{F(breaker, "0")} A", "Next OEG rating at or above 1.1 × calculated current."),
                new("Power factor", F(powerFactor), "Entered cos φ used for current estimation.")
            ],
            ["The simultaneity factor is an estimate and should be selected from the actual load profile and applicable design rules."]);
    }

    private static CalculatorResult PanelSizing(IReadOnlyDictionary<string, string> values)
    {
        var circuits = GetNumber(values, "circuits");
        var rcdGroups = GetNumber(values, "rcdGroups");
        var circuitModules = double.Parse(GetChoice(values, "circuitModules"), CultureInfo.InvariantCulture);
        var rcdModules = double.Parse(GetChoice(values, "rcdModules"), CultureInfo.InvariantCulture);
        var mainModules = GetNumber(values, "mainModules");
        var baseModules = circuits * circuitModules + rcdGroups * rcdModules + mainModules;
        var withReserve = Math.Ceiling(baseModules * (1 + GetNumber(values, "reserve") / 100));
        var recommended = new[] { 8, 12, 18, 24, 36, 48, 54, 72, 96, 120 }.FirstOrDefault(size => size >= withReserve);
        if (recommended == 0)
            recommended = (int)Math.Ceiling(withReserve / 12) * 12;
        var freeModules = recommended - baseModules;

        return new CalculatorResult(
            "Estimated panel capacity",
            $"{recommended} DIN modules",
            $"Base installation uses {F(baseModules, "N0")} modules; with reserve, OEG selects a {recommended}-module panel, leaving {F(freeModules, "N0")} modules beyond the base count.",
            [
                new("Circuit devices", F(circuits * circuitModules, "N0"), "Number of circuits × modules per circuit device."),
                new("RCD devices", F(rcdGroups * rcdModules, "N0"), "RCD groups × modules per RCD."),
                new("Main device", F(mainModules, "N0"), "Entered module allowance for the main device."),
                new("Total with reserve", F(withReserve, "N0"), "Ceiling of base module count × (1 + reserve percentage)."),
                new("Suggested panel", F(recommended, "0"), "Next enclosure size from OEG’s standard list."),
                new("Remaining modules", F(freeModules, "N0"), "Selected panel size minus base installed modules.")
            ],
            ["Check actual device widths, neutral/earth terminals, wiring space, heat dissipation, and manufacturer enclosure capacity."]);
    }

    private static CalculatorResult SolarDc(IReadOnlyDictionary<string, string> values)
    {
        var voltage = double.Parse(GetChoice(values, "voltage"), CultureInfo.InvariantCulture);
        var efficiency = GetNumber(values, "efficiency") / 100;
        var current = GetNumber(values, "power") / (voltage * efficiency);
        var length = GetNumber(values, "length");
        var maxDrop = GetNumber(values, "maxDrop");
        var material = GetChoice(values, "material");
        var requiredSection = 2 * length * current * Resistivity(material) / (voltage * maxDrop / 100);
        var section = StandardSectionAtLeast(requiredSection, "Required section exceeds 120 mm²; a project-specific design is required.");
        var drop = VoltageDrop(current, length, section, material, "single");
        var loss = current * drop;
        var comparisons = new[]
        {
            CompareSolarMaterial("copper", current, length, voltage, maxDrop),
            CompareSolarMaterial("aluminum", current, length, voltage, maxDrop)
        };

        return new CalculatorResult(
            "Solar DC cable estimate",
            $"{F(current)} A · {F(section)} mm² {MaterialName(material)}",
            $"Estimated current is {F(current)} A. At the selected voltage-drop target, the recommended voltage-drop-based size is {F(section)} mm².",
            [
                new("Input load", $"{F(GetNumber(values, "power"))} W", "DC load power entered by the user."),
                new("Estimated current", $"{F(current)} A", "DC load power ÷ (system voltage × efficiency)."),
                new("Section required by voltage drop", $"{F(requiredSection)} mm²", "S = 2 × one-way length × current × resistivity ÷ allowable voltage drop."),
                new("Voltage drop", $"{F(drop)} V ({Percent(drop / voltage * 100)})", "2 × current × one-way length × resistivity ÷ standard section."),
                new("Cable loss", $"{F(loss)} W", "Estimated current × voltage drop."),
                new("Estimated cable size", $"{F(section)} mm² {MaterialName(material)}", $"Selected to meet the entered {Percent(maxDrop)} voltage-drop limit.")
            ],
            [.. GeneralSafetyNotes, "This estimate does not check solar string voltage, short-circuit current, fuse sizing, or connector ratings."],
            comparisons);
    }

    private static CalculatorResult UpsBattery(IReadOnlyDictionary<string, string> values)
    {
        var load = GetNumber(values, "load");
        var runtimeHours = GetNumber(values, "minutes") / 60;
        var efficiency = GetNumber(values, "efficiency") / 100;
        var usable = GetNumber(values, "usable") / 100;
        var voltage = double.Parse(GetChoice(values, "voltage"), CultureInfo.InvariantCulture);
        var requiredEnergy = load * runtimeHours / (efficiency * usable);
        var capacityAh = requiredEnergy / voltage;
        var va = load / GetNumber(values, "powerFactor");

        return new CalculatorResult(
            "Estimated UPS and battery capacity",
            $"{F(capacityAh)} Ah at {F(voltage, "0")} V",
            $"Allow approximately {F(requiredEnergy)} Wh of nominal battery energy and {F(va)} VA of UPS output for the entered load and runtime.",
            [
                new("Load energy", $"{F(load * runtimeHours)} Wh", "Load watts × runtime in hours."),
                new("Required nominal battery energy", $"{F(requiredEnergy)} Wh", "Load energy ÷ (UPS efficiency × usable battery fraction)."),
                new("Battery capacity", $"{F(capacityAh)} Ah", "Required nominal Wh ÷ battery voltage."),
                new("UPS output", $"{F(va)} VA", "Load watts ÷ load power factor.")
            ],
            ["Actual runtime varies with battery age, temperature, discharge rate, inverter behavior, and manufacturer reserve requirements."]);
    }

    private static CalculatorResult Generator(IReadOnlyDictionary<string, string> values)
    {
        var running = GetNumber(values, "running");
        var motor = GetNumber(values, "motor");
        var startMultiplier = GetNumber(values, "startMultiplier");
        var reserve = 1 + GetNumber(values, "reserve") / 100;
        var powerFactor = GetNumber(values, "powerFactor");
        var runningW = running + motor;
        var startW = running + motor * Math.Max(0, startMultiplier - 1);
        if (runningW <= 0)
            throw new ArgumentException("Running load plus motor load must be greater than zero.");
        var requiredKva = startW * reserve / (1000 * powerFactor);

        return new CalculatorResult(
            "Estimated generator capacity",
            $"{F(requiredKva)} kVA",
            $"The estimated starting demand with reserve is {F(startW * reserve)} W; at the entered power factor this is {F(requiredKva)} kVA.",
            [
                new("Running load", $"{F(runningW)} W", "Entered running load plus largest motor running power."),
                new("Motor-starting load", $"{F(startW)} W", "Running load plus motor power × max(0, starting multiplier − 1)."),
                new("Demand including reserve", $"{F(startW * reserve)} W", "Starting load × (1 + reserve percentage), following OEG’s published formula."),
                new("Estimated generator rating", $"{F(requiredKva)} kVA", "Demand watts ÷ power factor ÷ 1,000.")
            ],
            ["Motor starting behavior, generator transient response, altitude, temperature, and nonlinear loads need manufacturer/design checks."]);
    }

    private static CalculatorResult LedDriver(IReadOnlyDictionary<string, string> values)
    {
        var loadPower = GetNumber(values, "power") * GetNumber(values, "count");
        var requiredPower = loadPower * (1 + GetNumber(values, "reserve") / 100);
        var voltage = GetNumber(values, "voltage");
        var current = requiredPower / voltage;
        var type = GetChoice(values, "type");

        return new CalculatorResult(
            "LED supply estimate",
            $"{F(requiredPower)} W · {F(current)} A",
            $"Select a compatible {type.Replace('-', ' ')} supply rated at or above {F(requiredPower)} W and {F(current)} A at the entered output voltage.",
            [
                new("Connected load", $"{F(loadPower)} W", "Power per load × quantity."),
                new("Recommended supply power", $"{F(requiredPower)} W", "Connected load × (1 + reserve percentage)."),
                new("Estimated output current", $"{F(current)} A", "Supply power ÷ output voltage."),
                new("Dimming", GetChoice(values, "dimming") == "yes" ? "Required" : "Not required", "Verify that the driver and dimmer use a compatible dimming method.")
            ],
            [type == "constant-current" ? "For constant-current systems, verify the LED string’s required current and voltage range; the estimate alone is not enough to select a driver." : "Verify output voltage, polarity, load limits, enclosure, and ventilation."]);
    }

    private static CalculatorResult RcdRcbo(IReadOnlyDictionary<string, string> values)
    {
        var application = GetChoice(values, "application");
        var type = application switch
        {
            "ev" => "Type A with 6 mA DC detection or Type B, according to the charger",
            "inverter" => "Type per inverter manufacturer; often A, F, or B",
            "motor" => "Type F or B, according to the drive",
            _ => "Type A"
        };
        var layout = GetChoice(values, "configuration") == "rcbo" ? "RCBO for this circuit" : "RCD + separate overcurrent protection";
        var poles = GetChoice(values, "phase") == "three" ? "4-pole" : "2-pole";
        var sensitivity = GetChoice(values, "people") == "yes" ? "30 mA is commonly used for additional protection" : "Selectivity/sensitivity by project design";

        return new CalculatorResult(
            "RCD / RCBO guidance",
            layout,
            type,
            [
                new("Protective-device arrangement", layout, "Selected by the user."),
                new("Indicative type", type, "Guidance follows the selected application; check product documentation."),
                new("Pole count", poles, "Two-pole for single-phase or four-pole for three-phase in this helper."),
                new("Sensitivity", sensitivity, "Project requirements and selectivity take precedence.")
            ],
            ["This helper does not establish suitability or compliance. Follow local requirements and the manufacturer’s documentation for EV chargers, inverters, and drives."]);
    }

    private static CalculatorResult ConduitFill(IReadOnlyDictionary<string, string> values)
    {
        var cableDiameter = GetNumber(values, "cableDiameter");
        var count = GetNumber(values, "count");
        var conduitDiameter = GetNumber(values, "conduitDiameter");
        var cableArea = Math.PI * Math.Pow(cableDiameter / 2, 2);
        var conduitArea = Math.PI * Math.Pow(conduitDiameter / 2, 2);
        var fill = cableArea * count / conduitArea * 100;
        var limit = GetNumber(values, "limit");
        var usedArea = cableArea * count;
        var availableArea = conduitArea * limit / 100;
        var maximumCableCount = Math.Floor(availableArea / cableArea);

        return new CalculatorResult(
            "Conduit fill",
            $"{F(fill)}%",
            fill <= limit ? $"The estimated fill is within the entered {Percent(limit)} limit." : $"The estimated fill exceeds the entered {Percent(limit)} limit by {F(fill - limit)} percentage points.",
            [
                new("Area per cable", $"{F(cableArea)} mm²", "π × (cable outside diameter ÷ 2)²."),
                new("Total cable area", $"{F(usedArea)} mm²", "Area per cable × cable count."),
                new("Conduit internal area", $"{F(conduitArea)} mm²", "π × (conduit inside diameter ÷ 2)²."),
                new("Fill percentage", Percent(fill), "Total cable area ÷ conduit area × 100."),
                new("Area at selected limit", $"{F(availableArea)} mm²", "Conduit area × selected maximum fill percentage."),
                new("Maximum cable count", F(maximumCableCount, "0"), "Floor of the area available at the selected limit ÷ area per cable.")
            ],
            ["This geometric estimate does not account for bends, pulling tension, thermal derating, or local conduit-fill rules."]);
    }

    private static CalculatorResult AwgMm2(IReadOnlyDictionary<string, string> values)
    {
        var direction = GetChoice(values, "direction");
        var input = GetNumber(values, "value");
        double calculatedAwg;
        double nearestAwg;
        double diameter;
        double area;
        if (direction == "awg-to-mm2")
        {
            if (input > 40 || input != Math.Truncate(input))
                throw new ArgumentException("AWG values must be whole numbers from 0 through 40.");
            calculatedAwg = input;
            nearestAwg = input;
            diameter = 0.127 * Math.Pow(92, (36 - input) / 39);
            area = Math.PI * diameter * diameter / 4;
        }
        else
        {
            if (input <= 0)
                throw new ArgumentException("Enter a cross-sectional area greater than zero.");
            area = input;
            diameter = Math.Sqrt(4 * area / Math.PI);
            calculatedAwg = 36 - 39 * Math.Log(diameter / 0.127) / Math.Log(92);
            nearestAwg = Math.Clamp(Math.Round(calculatedAwg), 0, 40);
        }

        return new CalculatorResult(
            "Wire size conversion",
            direction == "awg-to-mm2" ? $"{F(area, "N3")} mm²" : $"AWG {F(nearestAwg, "0")}",
            direction == "awg-to-mm2"
                ? $"AWG {F(nearestAwg, "0")} has an equivalent geometric area of {F(area, "N3")} mm²."
                : $"{F(area, "N3")} mm² corresponds to calculated AWG {F(calculatedAwg)}; nearest whole gauge is AWG {F(nearestAwg, "0")}.",
            [
                new("Calculated AWG", F(calculatedAwg), "36 − 39 × ln(diameter ÷ 0.127 mm) ÷ ln(92)."),
                new("Nearest whole AWG", F(nearestAwg, "0"), "OEG rounds the calculated gauge and clamps the display to 0–40."),
                new("Equivalent diameter", $"{F(diameter, "N3")} mm", "For AWG input: 0.127 mm × 92^((36 − AWG) ÷ 39). For mm² input: √(4A ÷ π)."),
                new("Metric area", $"{F(area, "N3")} mm²", "π × diameter² ÷ 4.")
            ],
            [direction == "mm2-to-awg" ? "The nearest AWG size is an approximation; AWG and metric cable standards do not always have exact equivalents." : "Conductor area is geometric and does not establish cable ampacity or interchangeability."]);
    }
}
