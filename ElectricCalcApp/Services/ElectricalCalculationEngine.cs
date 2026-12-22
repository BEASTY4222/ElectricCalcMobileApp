using System.Globalization;

namespace ElectricCalcApp.Services;

public static class ElectricalCalculationEngine
{
    private const double CopperResistivity = 0.017241;
    private const double AluminumResistivity = 0.028264;
    private static readonly double[] StandardSections = [1.5, 2.5, 4, 6, 10, 16, 25, 35, 50, 70, 95, 120, 150, 185, 240, 300];
    private static readonly double[] BreakerRatings = [6, 10, 13, 16, 20, 25, 32, 40, 50, 63, 80, 100, 125, 160, 200, 250, 315, 400];
    private static readonly int[] AwgSizes = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37, 38, 39, 40];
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
                throw new ArgumentException($"Enter a value for {field.Label}.");

            if (field.Type == CalculatorFieldType.Number)
            {
                if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number))
                    throw new ArgumentException($"Enter a valid number for {field.Label}.");
                if (field.Minimum.HasValue && number < field.Minimum.Value || field.Maximum.HasValue && number > field.Maximum.Value)
                    throw new ArgumentException($"{field.Label} must be between {field.Minimum?.ToString(CultureInfo.InvariantCulture) ?? "any"} and {field.Maximum?.ToString(CultureInfo.InvariantCulture) ?? "any"}.");
            }
            else if (field.Options is not null && !field.Options.Any(option => option.Value == raw))
            {
                throw new ArgumentException($"Choose a valid option for {field.Label}.");
            }
        }

        if (calculatorId == "ohms-law" && GetChoice(values, "first") == GetChoice(values, "second"))
            throw new ArgumentException("Choose two different known quantities.");
    }

    private static double GetNumber(IReadOnlyDictionary<string, string> values, string key) =>
        double.Parse(values[key], NumberStyles.Float, CultureInfo.InvariantCulture);

    private static string GetChoice(IReadOnlyDictionary<string, string> values, string key) => values[key];
    private static double NominalVoltage(string phase) => phase == "three" ? 400 : 230;
    private static string F(double value, string format = "N2") => value.ToString(format, CultureInfo.InvariantCulture);
    private static string Percent(double value) => $"{F(value)}%";
    private static string Money(double value) => $"{F(value)} in the entered currency";
    private static string MaterialName(string value) => value == "aluminum" ? "Aluminum" : "Copper";
    private static double Resistivity(string material) => material == "aluminum" ? AluminumResistivity : CopperResistivity;
    private static double CurrentForPower(double watts, double voltage, string phase, double powerFactor) =>
        watts / (phase == "three" ? Math.Sqrt(3) * voltage * powerFactor : voltage * powerFactor);

    private static double VoltageDrop(double current, double length, double section, string material, string phase, double powerFactor)
    {
        var phaseMultiplier = phase == "three" ? Math.Sqrt(3) : 2;
        return phaseMultiplier * current * length * Resistivity(material) / section * powerFactor;
    }

    private static double RecommendedSection(double current, double length, double voltage, string material, string phase, double powerFactor, double maximumDropPercent)
    {
        foreach (var section in StandardSections)
        {
            var drop = VoltageDrop(current, length, section, material, phase, powerFactor);
            if (drop / voltage * 100 <= maximumDropPercent)
                return section;
        }

        return StandardSections[^1];
    }

    private static MaterialResult MaterialResultFor(string material, double section, double current, double length, double voltage, string phase, double powerFactor, double maximumDropPercent)
    {
        var drop = VoltageDrop(current, length, section, material, phase, powerFactor);
        var percent = drop / voltage * 100;
        var rating = percent <= maximumDropPercent ? "Within the selected voltage-drop limit" : "Above the selected voltage-drop limit";
        var loopResistance = (phase == "three" ? Math.Sqrt(3) : 2) * length * Resistivity(material) / section;
        return new MaterialResult(MaterialName(material), $"{F(section)} mm²", $"{F(drop)} V", Percent(percent), $"{F(loopResistance)} Ω", rating);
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
        var section = RecommendedSection(current, length, voltage, selectedMaterial, phase, powerFactor, maxDrop);
        var voltageDrop = VoltageDrop(current, length, section, selectedMaterial, phase, powerFactor);
        var copperSection = RecommendedSection(current, length, voltage, "copper", phase, powerFactor, maxDrop);
        var aluminumSection = RecommendedSection(current, length, voltage, "aluminum", phase, powerFactor, maxDrop);
        var comparisons = new[]
        {
            MaterialResultFor("copper", copperSection, current, length, voltage, phase, powerFactor, maxDrop),
            MaterialResultFor("aluminum", aluminumSection, current, length, voltage, phase, powerFactor, maxDrop)
        };

        return new CalculatorResult(
            "Estimated standard conductor size",
            $"{F(section)} mm² {MaterialName(selectedMaterial)}",
            $"Estimated current is {F(current)} A. The selected material reaches {F(voltageDrop)} V ({Percent(voltageDrop / voltage * 100)}) drop at {F(section)} mm².",
            [
                new("Load current", $"{F(current)} A", GetChoice(values, "mode") == "power" ? "I = P ÷ (V × cos φ) for single-phase, or P ÷ (√3 × V × cos φ) for three-phase." : "The supplied current is used directly."),
                new("Supply voltage", $"{F(voltage)} V", phase == "three" ? "Nominal three-phase line voltage." : "Nominal single-phase voltage."),
                new("Selected material", MaterialName(selectedMaterial), $"Conductor resistivity used: {F(Resistivity(selectedMaterial), "0.000000")} Ω·mm²/m at the model reference temperature."),
                new("Estimated voltage drop", $"{F(voltageDrop)} V ({Percent(voltageDrop / voltage * 100)})", "Resistive approximation: multiplier × current × one-way length × resistivity ÷ area × cos φ."),
                new("Allowed voltage drop", Percent(maxDrop), $"Target drop: {F(voltage * maxDrop / 100)} V at {F(voltage)} V.")
            ],
            [.. GeneralSafetyNotes, "This recommendation is based on voltage drop only; no installation-method ampacity table is applied."],
            comparisons);
    }

    private static CalculatorResult VoltageDrop(IReadOnlyDictionary<string, string> values)
    {
        var phase = GetChoice(values, "phase");
        var voltage = GetNumber(values, "voltage");
        var current = GetNumber(values, "current");
        var section = GetNumber(values, "section");
        var length = GetNumber(values, "length");
        var powerFactor = GetNumber(values, "powerFactor");
        var material = GetChoice(values, "material");
        var drop = VoltageDrop(current, length, section, material, phase, powerFactor);
        var comparisons = new[]
        {
            MaterialResultFor("copper", section, current, length, voltage, phase, powerFactor, 3),
            MaterialResultFor("aluminum", section, current, length, voltage, phase, powerFactor, 3)
        };

        return new CalculatorResult(
            "Voltage drop",
            $"{F(drop)} V ({Percent(drop / voltage * 100)})",
            $"For {F(current)} A over {F(length)} m using {F(section)} mm² {MaterialName(material)}, the estimated drop is {F(drop)} V.",
            [
                new("Conductor resistance", $"{F(Resistivity(material) / section)} Ω/m", "R = resistivity ÷ cross-sectional area."),
                new("Voltage-drop model", $"{F(drop)} V", "Single-phase: 2 × I × L × ρ ÷ S × cos φ. Three-phase: √3 × I × L × ρ ÷ S × cos φ."),
                new("Percentage of supply", Percent(drop / voltage * 100), "Voltage drop ÷ system voltage × 100."),
                new("Approximate receiving voltage", $"{F(Math.Max(0, voltage - drop))} V", "Supply voltage minus estimated line drop.")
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
        var suggestedRating = BreakerRatings.FirstOrDefault(rating => rating >= current);
        if (suggestedRating == 0)
            suggestedRating = BreakerRatings[^1];
        var startFactor = GetChoice(values, "loadType") == "motor" ? 1.25 : 1.1;

        return new CalculatorResult(
            "Illustrative breaker rating",
            $"{F(suggestedRating, "0")} A",
            $"Estimated operating current is {F(current)} A; {F(suggestedRating, "0")} A is the next standard rating in this lookup table.",
            [
                new("Load current", $"{F(current)} A", phase == "three" ? "I = P ÷ (√3 × V × cos φ)." : "I = P ÷ (V × cos φ)."),
                new("Suggested standard rating", $"{F(suggestedRating, "0")} A", "Rounded up to the next value from the included common-rating list."),
                new("Load type", GetChoice(values, "loadType"), $"Starting-current allowance is not a protection-curve selection; motor estimate factor used for context: {F(startFactor)}.")
            ],
            [.. GeneralSafetyNotes, "Breaker rating and trip curve must be coordinated with conductor ampacity, fault current, and equipment requirements. The suggested rating is not a safety approval."]);
    }

    private static CalculatorResult RoomLighting(IReadOnlyDictionary<string, string> values)
    {
        var lux = GetChoice(values, "room") switch { "kitchen" => 300d, "office" or "workshop" => 500d, _ => 150d };
        var area = GetNumber(values, "area");
        var utilization = GetNumber(values, "utilization") / 100;
        var maintenance = GetNumber(values, "maintenance") / 100;
        var lumens = GetNumber(values, "lumens");
        var requiredLumens = area * lux / (utilization * maintenance);
        var fixtures = Math.Ceiling(requiredLumens / lumens);
        var installedLumens = fixtures * lumens;
        var achievedLux = installedLumens * utilization * maintenance / area;

        return new CalculatorResult(
            "Estimated lighting quantity",
            $"{F(fixtures, "0")} fixtures",
            $"About {F(requiredLumens, "N0")} lm of fixture output is indicated for {F(area)} m² at the selected target of {F(lux, "0")} lx.",
            [
                new("Target illuminance", $"{F(lux, "0")} lx", "Illustrative target chosen by room type; verify with a lighting design standard for the actual task."),
                new("Required fixture lumens", $"{F(requiredLumens, "N0")} lm", "Area × target lux ÷ (utilization factor × maintenance factor)."),
                new("Fixture count", F(fixtures, "0"), "Required output divided by lumens per fixture, rounded up."),
                new("Estimated maintained illuminance", $"{F(achievedLux, "N0")} lx", "Installed lumens × utilization × maintenance ÷ room area.")
            ],
            ["Layout, mounting height, surface reflectance, glare, and uniformity are not modeled."]);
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
        var savedPower = (GetNumber(values, "oldPower") - GetNumber(values, "newPower")) * count;
        var hoursPerYear = GetNumber(values, "hours") * GetNumber(values, "days");
        var savedEnergy = savedPower * hoursPerYear / 1000;
        var savedCost = savedEnergy * GetNumber(values, "tariff");
        var oldEnergy = GetNumber(values, "oldPower") * count * hoursPerYear / 1000;
        var newEnergy = GetNumber(values, "newPower") * count * hoursPerYear / 1000;

        return new CalculatorResult(
            "Estimated LED savings",
            $"{F(savedEnergy)} kWh / year",
            $"The replacement saves approximately {Money(savedCost)} per year at the entered tariff.",
            [
                new("Existing lighting", $"{F(oldEnergy)} kWh / year", "Existing watts × quantity × annual operating hours ÷ 1,000."),
                new("LED lighting", $"{F(newEnergy)} kWh / year", "LED watts × quantity × annual operating hours ÷ 1,000."),
                new("Energy saved", $"{F(savedEnergy)} kWh / year", "Existing energy minus LED energy."),
                new("Cost saved", Money(savedCost), "Annual energy saved × entered tariff.")
            ],
            [savedPower < 0 ? "The selected LED replacement uses more power than the existing lamps." : "Purchase price, installation cost, and lamp lifetime are not included."]);
    }

    private static CalculatorResult LedStrip(IReadOnlyDictionary<string, string> values)
    {
        var power = GetNumber(values, "length") * GetNumber(values, "powerPerMeter");
        var voltage = GetNumber(values, "voltage");
        var supplyPower = power * (1 + GetNumber(values, "reserve") / 100);
        var current = supplyPower / voltage;

        return new CalculatorResult(
            "LED supply estimate",
            $"{F(supplyPower)} W minimum",
            $"The strip uses about {F(power)} W; select a supply rated at or above {F(supplyPower)} W with the entered reserve.",
            [
                new("Strip power", $"{F(power)} W", "Length × rated watts per meter."),
                new("Operating current", $"{F(power / voltage)} A", "Strip power ÷ strip voltage."),
                new("Supply with reserve", $"{F(supplyPower)} W", "Strip power × (1 + reserve percentage)."),
                new("Supply current", $"{F(current)} A", "Recommended supply power ÷ output voltage.")
            ],
            ["Check the strip voltage, controller rating, connection limits, and voltage drop along the strip."]);
    }

    private static CalculatorResult IpHelper(IReadOnlyDictionary<string, string> values)
    {
        var firstDigit = GetChoice(values, "dust") switch { "high" => 6, "moderate" => 5, _ => 2 };
        var secondDigit = GetChoice(values, "water") switch { "immersion" => 7, "jet" => 5, "splash" => 4, _ => 0 };
        if (GetChoice(values, "location") == "washdown" && secondDigit < 5)
            secondDigit = 5;
        if (GetChoice(values, "location") == "outdoor" && secondDigit < 4)
            secondDigit = 4;
        var code = $"IP{firstDigit}{secondDigit}";
        var meaning = firstDigit >= 5 ? "dust-protected or dust-tight, depending on the exact rating" : "protection against access/objects at the indicated level";
        var waterMeaning = secondDigit switch { 7 => "temporary immersion under defined test conditions", 5 => "water jets under defined test conditions", 4 => "splashing water under defined test conditions", _ => "no specific water protection indicated" };

        return new CalculatorResult(
            "Illustrative IP rating",
            code,
            $"The entered exposure suggests considering {code}: {meaning} and {waterMeaning}.",
            [
                new("First digit", F(firstDigit, "0"), "Chosen from the dust/solid-object exposure option."),
                new("Second digit", F(secondDigit, "0"), "Chosen from the water exposure and location options."),
                new("Suggested code", code, "The equipment’s certified rating must match the exact environment and applicable standard.")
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
        var section = RecommendedSection(current, length, voltage, material, phase, powerFactor, maxDrop);
        var drop = VoltageDrop(current, length, section, material, phase, powerFactor);
        var comparisons = new[]
        {
            MaterialResultFor("copper", RecommendedSection(current, length, voltage, "copper", phase, powerFactor, maxDrop), current, length, voltage, phase, powerFactor, maxDrop),
            MaterialResultFor("aluminum", RecommendedSection(current, length, voltage, "aluminum", phase, powerFactor, maxDrop), current, length, voltage, phase, powerFactor, maxDrop)
        };

        return new CalculatorResult(
            "EV charger estimate",
            $"{F(current)} A · {F(section)} mm² {MaterialName(material)}",
            $"Estimated charging current is {F(current)} A; voltage-drop sizing gives {F(section)} mm² {MaterialName(material)} at the entered route length.",
            [
                new("Charging power", $"{F(GetNumber(values, "power"))} kW", "User-entered charger power."),
                new("Estimated current", $"{F(current)} A", phase == "three" ? "P ÷ (√3 × 400 V × cos φ)." : "P ÷ (230 V × cos φ)."),
                new("Estimated cable size", $"{F(section)} mm² {MaterialName(material)}", $"Selected for a maximum {Percent(maxDrop)} drop at the entered distance."),
                new("Voltage drop", $"{F(drop)} V ({Percent(drop / voltage * 100)})", "Resistive conductor approximation; installation method and EV-specific protection are not modeled.")
            ],
            [.. GeneralSafetyNotes, "EV circuit design requires dedicated protective-device, earthing, and installation checks by a qualified professional."],
            comparisons);
    }

    private static CalculatorResult CircuitLoad(IReadOnlyDictionary<string, string> values)
    {
        var connected = GetNumber(values, "load1") + GetNumber(values, "load2") + GetNumber(values, "load3");
        var demand = connected * GetNumber(values, "simultaneity") / 100;
        var phase = GetChoice(values, "phase");
        var voltage = NominalVoltage(phase);
        var powerFactor = GetNumber(values, "powerFactor");
        var current = CurrentForPower(demand, voltage, phase, powerFactor);

        return new CalculatorResult(
            "Estimated circuit demand",
            $"{F(demand)} W · {F(current)} A",
            $"Connected load is {F(connected)} W. At the selected simultaneity factor, estimated demand is {F(demand)} W.",
            [
                new("Connected load", $"{F(connected)} W", "Sum of the three entered loads."),
                new("Demand load", $"{F(demand)} W", "Connected load × simultaneity percentage."),
                new("Estimated current", $"{F(current)} A", phase == "three" ? "P ÷ (√3 × 400 V × cos φ)." : "P ÷ (230 V × cos φ)."),
                new("Power factor", F(powerFactor), "Entered cos φ used for current estimation.")
            ],
            ["The simultaneity factor is an estimate and should be selected from the actual load profile and applicable design rules."]);
    }

    private static CalculatorResult PanelSizing(IReadOnlyDictionary<string, string> values)
    {
        var circuits = Math.Ceiling(GetNumber(values, "circuits"));
        var rcdGroups = Math.Ceiling(GetNumber(values, "rcdGroups"));
        var circuitModules = double.Parse(GetChoice(values, "circuitModules"), CultureInfo.InvariantCulture);
        var rcdModules = double.Parse(GetChoice(values, "rcdModules"), CultureInfo.InvariantCulture);
        var mainModules = GetNumber(values, "mainModules");
        var baseModules = circuits * circuitModules + rcdGroups * rcdModules + mainModules;
        var withReserve = baseModules * (1 + GetNumber(values, "reserve") / 100);
        var recommended = new[] { 6, 8, 12, 18, 24, 36, 48, 54, 72 }.FirstOrDefault(size => size >= withReserve);
        if (recommended == 0)
            recommended = (int)Math.Ceiling(withReserve / 12) * 12;

        return new CalculatorResult(
            "Estimated panel capacity",
            $"{recommended} DIN modules",
            $"Calculated allowance is {F(withReserve, "N0")} modules including reserve; consider the next listed panel size of {recommended} modules.",
            [
                new("Circuit devices", F(circuits * circuitModules, "N0"), "Number of circuits × modules per circuit device."),
                new("RCD devices", F(rcdGroups * rcdModules, "N0"), "RCD groups × modules per RCD."),
                new("Main device", F(mainModules, "N0"), "Entered module allowance for the main device."),
                new("Total with reserve", F(withReserve, "N0"), "Base module count × (1 + reserve percentage)."),
                new("Suggested panel", F(recommended, "0"), "Rounded up to a common panel module capacity.")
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
        var section = RecommendedSection(current, length, voltage, material, "single", 1, maxDrop);
        var drop = VoltageDrop(current, length, section, material, "single", 1);
        var loss = current * drop;
        var comparisons = new[]
        {
            MaterialResultFor("copper", RecommendedSection(current, length, voltage, "copper", "single", 1, maxDrop), current, length, voltage, "single", 1, maxDrop),
            MaterialResultFor("aluminum", RecommendedSection(current, length, voltage, "aluminum", "single", 1, maxDrop), current, length, voltage, "single", 1, maxDrop)
        };

        return new CalculatorResult(
            "Solar DC cable estimate",
            $"{F(current)} A · {F(section)} mm² {MaterialName(material)}",
            $"Estimated current is {F(current)} A. At the selected voltage-drop target, the recommended voltage-drop-based size is {F(section)} mm².",
            [
                new("Input load", $"{F(GetNumber(values, "power"))} W", "DC load power entered by the user."),
                new("Estimated current", $"{F(current)} A", "DC load power ÷ (system voltage × efficiency)."),
                new("Voltage drop", $"{F(drop)} V ({Percent(drop / voltage * 100)})", "2 × current × one-way length × resistivity ÷ area."),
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
        var continuous = GetNumber(values, "continuous");
        var motor = GetNumber(values, "motor");
        var startMultiplier = GetNumber(values, "startMultiplier");
        var reserve = 1 + GetNumber(values, "reserve") / 100;
        var powerFactor = GetNumber(values, "powerFactor");
        var runningW = continuous + motor;
        var startW = continuous + motor * startMultiplier;
        var requiredKva = Math.Max(runningW, startW) * reserve / (1000 * powerFactor);

        return new CalculatorResult(
            "Estimated generator capacity",
            $"{F(requiredKva)} kVA",
            $"The estimated starting demand with reserve is {F(Math.Max(runningW, startW) * reserve)} W; at the entered power factor this is {F(requiredKva)} kVA.",
            [
                new("Running load", $"{F(runningW)} W", "Continuous loads plus largest motor running power."),
                new("Motor-starting load", $"{F(startW)} W", "Continuous loads plus motor power × starting multiplier."),
                new("Demand including reserve", $"{F(Math.Max(runningW, startW) * reserve)} W", "Larger of running/start loads × (1 + reserve)."),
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
        var protection = application switch
        {
            "ev" => "Use the EV charging equipment instructions to determine required DC residual-current detection; common solutions include Type B RCD or Type A RCD with 6 mA DC detection.",
            "inverter" => "Check inverter manufacturer instructions and residual DC current characteristics; Type B or an explicitly approved alternative may be required.",
            "motor" => "Check the drive manufacturer’s instructions; variable-speed drives can require a suitable Type F or Type B device.",
            "bathroom" => "Confirm required additional protection and zones against local wiring rules; 30 mA RCD protection is commonly required for applicable circuits.",
            _ => "Select the RCD type and sensitivity based on the load waveform, earthing arrangement, and local wiring rules; Type A is common for many general electronic loads."
        };
        var layout = GetChoice(values, "configuration") == "rcbo" ? "Individual RCBO" : "RCD group plus individual circuit breakers";
        var phase = GetChoice(values, "phase") == "three" ? "Three-phase" : "Single-phase";

        return new CalculatorResult(
            "Protection design prompts",
            layout,
            protection,
            [
                new("Application", application, "Entered use case used to select the reminder text."),
                new("Supply", phase, "Confirm pole count and switching requirements for the actual installation."),
                new("Arrangement", layout, "The selected layout is descriptive and is not a device rating."),
                new("Personal protection", GetChoice(values, "people") == "yes" ? "Requested" : "Requires project review", "Confirm residual operating current and selectivity from the design requirements.")
            ],
            ["This helper does not specify a final RCD/RCBO type, rated current, breaking capacity, selectivity, or wiring design. Verify the manufacturer guidance and applicable standards with a qualified electrician."]);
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

        return new CalculatorResult(
            "Conduit fill",
            $"{F(fill)}%",
            fill <= limit ? $"The estimated fill is within the entered {Percent(limit)} limit." : $"The estimated fill exceeds the entered {Percent(limit)} limit by {F(fill - limit)} percentage points.",
            [
                new("Area per cable", $"{F(cableArea)} mm²", "π × (cable outside diameter ÷ 2)²."),
                new("Total cable area", $"{F(usedArea)} mm²", "Area per cable × cable count."),
                new("Conduit internal area", $"{F(conduitArea)} mm²", "π × (conduit inside diameter ÷ 2)²."),
                new("Fill percentage", Percent(fill), "Total cable area ÷ conduit area × 100."),
                new("Area at selected limit", $"{F(availableArea)} mm²", "Conduit area × selected maximum fill percentage.")
            ],
            ["This geometric estimate does not account for bends, pulling tension, thermal derating, or local conduit-fill rules."]);
    }

    private static CalculatorResult AwgMm2(IReadOnlyDictionary<string, string> values)
    {
        var direction = GetChoice(values, "direction");
        var input = GetNumber(values, "value");
        double awg;
        double area;
        if (direction == "awg-to-mm2")
        {
            awg = Math.Clamp(Math.Round(input), 0, 40);
            var diameter = 0.127 * Math.Pow(92, (36 - awg) / 39);
            area = Math.PI * diameter * diameter / 4;
        }
        else
        {
            area = input;
            awg = AwgSizes.MinBy(size => Math.Abs(AwgArea(size) - area));
        }

        return new CalculatorResult(
            "Wire size conversion",
            $"{F(area, "N3")} mm²",
            $"The entered value corresponds to approximately AWG {F(awg, "0")} and {F(area, "N3")} mm² conductor area.",
            [
                new("AWG", F(awg, "0"), "AWG gauge number; fractional input is rounded to the nearest whole gauge."),
                new("Metric area", $"{F(area, "N3")} mm²", "Area calculated from the standard AWG diameter relationship."),
                new("Equivalent diameter", $"{F(Math.Sqrt(4 * area / Math.PI), "N3")} mm", "Diameter of a round conductor with the calculated cross-sectional area.")
            ],
            [direction == "mm2-to-awg" ? "The nearest AWG size is an approximation; AWG and metric cable standards do not always have exact equivalents." : "Conductor area is geometric and does not establish cable ampacity or interchangeability."]);
    }

    private static double AwgArea(int gauge)
    {
        var diameter = 0.127 * Math.Pow(92, (36 - gauge) / 39d);
        return Math.PI * diameter * diameter / 4;
    }
}
