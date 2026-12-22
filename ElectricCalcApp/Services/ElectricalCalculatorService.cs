namespace ElectricCalcApp.Services;

public enum CalculatorFieldType
{
    Number,
    Choice
}

public sealed record CalculatorOption(string Value, string Label);

public sealed record CalculatorField(
    string Key,
    string Label,
    string Unit,
    CalculatorFieldType Type,
    string DefaultValue,
    double? Minimum = null,
    double? Maximum = null,
    IReadOnlyList<CalculatorOption>? Options = null);

public sealed record CalculatorDefinition(
    string Id,
    string Category,
    string Name,
    string Description,
    string Icon,
    IReadOnlyList<CalculatorField> Fields);

public sealed record CalculationLine(string Label, string Value, string Explanation);

public sealed record MaterialResult(
    string Material,
    string SectionMm2,
    string VoltageDropV,
    string VoltageDropPercent,
    string ResistanceOhm,
    string Summary);

public sealed record CalculatorResult(
    string Headline,
    string PrimaryValue,
    string Summary,
    IReadOnlyList<CalculationLine> Details,
    IReadOnlyList<string> Notes,
    IReadOnlyList<MaterialResult>? MaterialComparisons = null);

public static class ElectricalCalculatorService
{
    private static readonly CalculatorOption[] Phases =
    [
        new("single", "Single-phase (230 V)"),
        new("three", "Three-phase (400 V)")
    ];

    private static readonly CalculatorOption[] Materials =
    [
        new("copper", "Мед"),
        new("aluminum", "Алуминий")
    ];

    private static CalculatorField Number(string key, string label, string unit, string value, double min = 0, double? max = null) =>
        new(key, label, unit, CalculatorFieldType.Number, value, min, max);

    private static CalculatorField Choice(string key, string label, string value, params CalculatorOption[] options) =>
        new(key, label, string.Empty, CalculatorFieldType.Choice, value, Options: options);

    private static CalculatorOption Option(string value, string label) => new(value, label);

    public static IReadOnlyList<CalculatorDefinition> Catalog { get; } =
    [
        new("cable-sizing", "Кабели", "Сечение на кабел", "Оценка на стандартно сечение според товара, дължината и допустимия пад на напрежение.", "⌁",
        [Choice("mode", "Известна величина", "power", Option("power", "Мощност"), Option("current", "Ток")), Number("load", "Мощност или ток", "kW / A", "5", 0.01, 10000000), Choice("phase", "Захранване", "single", Phases), Number("length", "Дължина в едната посока", "m", "20", 0.1, 10000), Choice("material", "Материал на проводника", "copper", Materials), Number("maxDrop", "Максимален пад на напрежение", "%", "3", 0.1, 15), Number("voltage", "Напрежение", "V", "230", 12, 1000), Number("powerFactor", "Фактор на мощността (cos φ)", "", "0.9", 0.1, 1)]),
        new("voltage-drop", "Кабели", "Пад на напрежение", "Изчислява пада на напрежение и сравнява медни и алуминиеви проводници.", "↘",
        [Number("current", "Ток на товара", "A", "20", 0.01, 5000), Number("section", "Сечение на проводника", "mm²", "4", 0.1, 120), Number("length", "Дължина в едната посока", "m", "25", 0.1, 10000), Choice("phase", "Захранване", "single", Phases), Choice("material", "Материал на проводника", "copper", Materials), Number("voltage", "Системно напрежение", "V", "230", 12, 1000)]),
        new("kw-a", "Converters", "kW ↔ A", "Convert active power to current or current to active power for single- or three-phase supply.", "⇄",
        [Choice("direction", "Conversion", "kw-to-a", Option("kw-to-a", "kW to A"), Option("a-to-kw", "A to kW")), Number("value", "Value", "kW / A", "5", 0.001), Choice("phase", "Supply", "single", Phases), Number("voltage", "Voltage", "V", "230", 1), Number("powerFactor", "Power factor (cos φ)", "", "1", 0.1, 1)]),
        new("ohms-law", "Electrical", "Ohm’s law", "Enter any two electrical quantities to derive voltage, current, resistance, and power.", "Ω",
        [Choice("first", "First known quantity", "voltage", Option("voltage", "Voltage"), Option("current", "Current"), Option("resistance", "Resistance"), Option("power", "Power")), Number("firstValue", "First value", "", "12", 0.0001), Choice("second", "Second known quantity", "current", Option("voltage", "Voltage"), Option("current", "Current"), Option("resistance", "Resistance"), Option("power", "Power")), Number("secondValue", "Second value", "", "2", 0.0001)]),
        new("breaker", "Helpers", "Circuit breaker estimate", "Estimate load current and a next standard breaker rating from power and supply details.", "▣",
        [Number("power", "Load power", "kW", "5", 0.01, 10000), Choice("phase", "Supply", "single", Phases), Number("voltage", "Voltage", "V", "230", 12, 1000), Choice("loadType", "Load type", "resistive", Option("resistive", "Resistive"), Option("lighting", "Lighting"), Option("motor", "Motor")), Number("powerFactor", "Power factor (cos φ)", "", "0.9", 0.1, 1)]),
        new("room-lighting", "Lighting", "Room lighting", "Estimate target lumens and fixture count from room area and intended use.", "☼",
        [Number("area", "Room area", "m²", "20", 0.1), Choice("room", "Room use", "living", Option("living", "Living room"), Option("bedroom", "Bedroom"), Option("kitchen", "Kitchen"), Option("office", "Office"), Option("bathroom", "Bathroom"), Option("warehouse", "Warehouse"), Option("custom", "Custom target")), Number("targetLux", "Custom target illuminance", "lx", "300", 1, 5000), Number("lumens", "Lumens per fixture", "lm", "1800", 1)]),
        new("energy-use", "Energy", "Electricity consumption", "Estimate daily and monthly energy use and cost.", "⚡",
        [Number("power", "Appliance power", "W", "1000", 0.1), Number("hours", "Use per day", "h", "4", 0.01, 24), Number("days", "Days per month", "days", "30", 1, 31), Number("tariff", "Electricity price", "EUR/kWh", "0.20", 0)]),
        new("led-savings", "Energy", "LED savings", "Compare energy and cost for existing lighting and LED replacement.", "◐",
        [Number("oldPower", "Existing lamp power", "W", "60", 0.1), Number("newPower", "LED lamp power", "W", "9", 0.1), Number("count", "Number of lamps", "", "10", 1), Number("hours", "Use per day", "h", "5", 0.01, 24), Number("days", "Days per month", "days", "30", 1, 31), Number("tariff", "Electricity price", "EUR/kWh", "0.20", 0)]),
        new("led-strip", "Lighting", "LED strip and power supply", "Estimate strip power, current, and a power supply with headroom.", "━",
        [Number("length", "Strip length", "m", "5", 0.1), Number("powerPerMeter", "Strip power", "W/m", "14.4", 0.1), Number("voltage", "Strip voltage", "V", "24", 1), Number("reserve", "Power reserve", "%", "20", 0, 100)]),
        new("ip-helper", "Helpers", "IP rating helper", "Suggest an ingress-protection rating based on dust, water, and exposure.", "◉",
        [Choice("location", "Location", "indoor", Option("indoor", "Indoor"), Option("outdoor", "Outdoor")), Choice("dust", "Dust exposure", "low", Option("low", "Low"), Option("medium", "Medium"), Option("high", "High")), Choice("moisture", "Moisture", "dry", Option("dry", "Dry"), Option("humid", "Humid"), Option("bathroom", "Bathroom")), Choice("water", "Water exposure", "none", Option("none", "None"), Option("splash", "Splashes"), Option("jets", "Water jets"), Option("temporary", "Temporary immersion")), Choice("environment", "Environment", "residential", Option("residential", "Residential"), Option("industrial", "Industrial"), Option("yard", "Yard"))]),
        new("ev-charger", "Cables", "EV charger", "Estimate charging current, cable voltage drop, and standard conductor size.", "⚡",
        [Number("power", "Charger power", "kW", "7.4", 0.1, 22), Choice("phase", "Supply", "single", Phases), Number("length", "One-way route length", "m", "20", 0.1, 10000), Choice("material", "Conductor material", "copper", Materials), Number("maxDrop", "Maximum voltage drop", "%", "3", 0.1, 15), Number("powerFactor", "Power factor (cos φ)", "", "0.99", 0.1, 1)]),
        new("circuit-load", "Electrical", "Circuit load", "Sum loads with a simultaneity factor and estimate circuit current.", "∑",
        [Number("load1", "Load 1", "W", "1000", 0), Number("load2", "Load 2", "W", "500", 0), Number("load3", "Load 3", "W", "250", 0), Choice("phase", "Supply", "single", Phases), Number("simultaneity", "Simultaneity factor", "", "0.8", 0.01, 1), Number("powerFactor", "Power factor (cos φ)", "", "0.9", 0.1, 1)]),
        new("panel-sizing", "Helpers", "Electrical panel planner", "Estimate DIN module count and reserve space from circuit and protective-device counts.", "▦",
        [Number("circuits", "Number of circuits", "", "8", 1), Choice("circuitModules", "Modules per circuit", "1", Option("1", "1 module"), Option("2", "2 modules")), Number("rcdGroups", "RCD groups", "", "2", 0), Choice("rcdModules", "Modules per RCD", "2", Option("2", "2 modules"), Option("4", "4 modules")), Number("mainModules", "Main device modules", "", "2", 0), Number("reserve", "Spare capacity", "%", "20", 0, 100)]),
        new("solar-dc", "Cables", "Solar DC (12/24/48 V)", "Estimate DC current, cable voltage drop, losses, and recommended cross-section.", "☀",
        [Number("power", "DC load power", "W", "500", 0.1), Choice("voltage", "System voltage", "24", Option("12", "12 V"), Option("24", "24 V"), Option("48", "48 V")), Number("length", "One-way cable length", "m", "5", 0.1), Choice("material", "Conductor material", "copper", Materials), Number("maxDrop", "Maximum voltage drop", "%", "3", 0.1, 10), Number("efficiency", "System efficiency", "%", "90", 1, 100)]),
        new("ups-battery", "Energy", "UPS and battery", "Estimate battery energy, capacity, and UPS VA for the requested runtime.", "🔋",
        [Number("load", "Load power", "W", "300", 0.1), Number("minutes", "Desired runtime", "min", "30", 1), Choice("voltage", "Battery voltage", "12", Option("12", "12 V"), Option("24", "24 V"), Option("48", "48 V")), Number("efficiency", "UPS efficiency", "%", "85", 1, 100), Number("usable", "Usable battery capacity", "%", "80", 1, 100), Number("powerFactor", "Load power factor", "", "0.8", 0.1, 1)]),
        new("generator", "Energy", "Generator sizing", "Estimate generator running and starting power with reserve.", "⚙",
        [Number("running", "Other running loads (excluding motor)", "W", "2000", 0), Number("motor", "Largest motor running power", "W", "500", 0), Number("startMultiplier", "Motor starting multiplier", "×", "3", 1, 10), Number("reserve", "Power reserve", "%", "25", 0, 100), Number("powerFactor", "Power factor", "", "0.8", 0.01, 1)]),
        new("led-driver", "Lighting", "LED power supply helper", "Estimate required output power/current and headroom for LED loads.", "LED",
        [Choice("type", "Supply type", "constant-voltage", Option("constant-voltage", "Constant voltage"), Option("constant-current", "Constant current")), Number("power", "Power per load", "W", "12", 0.1), Number("count", "Number of loads", "", "4", 1), Number("voltage", "Output voltage", "V", "24", 0.1), Number("reserve", "Power reserve", "%", "20", 0, 100), Choice("dimming", "Dimming required", "no", Option("no", "No"), Option("yes", "Yes"))]),
        new("rcd-rcbo", "Helpers", "RCD / RCBO helper", "Provide a high-level protection-type prompt based on application and supply.", "ΔI",
        [Choice("application", "Application", "general", Option("general", "General loads"), Option("bathroom", "Bathroom / wet area"), Option("ev", "EV charger"), Option("inverter", "Inverter / solar"), Option("motor", "Motor / variable speed drive")), Choice("configuration", "Protection layout", "rcd-mcb", Option("rcd-mcb", "RCD + separate breaker"), Option("rcbo", "RCBO for this circuit")), Choice("phase", "Supply", "single", Phases), Choice("people", "Additional personal protection", "yes", Option("yes", "Required"), Option("no", "Not specified / selective design"))]),
        new("conduit-fill", "Cables", "Conduit fill", "Calculate cable area, conduit area, and percentage fill against a selected limit.", "◉",
        [Number("cableDiameter", "Cable outside diameter", "mm", "8", 0.1), Number("count", "Number of cables", "", "3", 1), Number("conduitDiameter", "Conduit inside diameter", "mm", "25", 0.1), Number("limit", "Maximum fill", "%", "40", 1, 100)]),
        new("awg-mm2", "Converters", "AWG ↔ mm²", "Convert American Wire Gauge to metric conductor area and nearest AWG size.", "↔",
        [Choice("direction", "Conversion", "awg-to-mm2", Option("awg-to-mm2", "AWG to mm²"), Option("mm2-to-awg", "mm² to nearest AWG")), Number("value", "Value", "AWG / mm²", "12", 0, 60)])
    ];
}
