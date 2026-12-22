using ElectricCalcApp.Services;
using Xunit;

namespace ElectricCalcApp.Tests;

public sealed class ElectricalCalculationOegParityTests
{
    [Fact]
    public void LocalizationTable_InitializesAndTranslatesCalculatorCatalog()
    {
        Assert.Equal(20, ElectricalCalculatorService.Catalog.Count);
        Assert.Equal("Сечение на кабел", BulgarianText.Translate("Cable cross-section"));
        Assert.Equal("Кабели", BulgarianText.Translate("Cables"));
        Assert.Equal("Настройки", BulgarianText.Translate("Settings"));
    }

    [Fact]
    public void CalculatorResults_TranslateSummariesDetailsAndSafetyNotes()
    {
        foreach (var calculator in ElectricalCalculatorService.Catalog)
        {
            var values = calculator.Fields.ToDictionary(field => field.Key, field => field.DefaultValue);
            var result = ElectricalCalculationEngine.Calculate(calculator.Id, values);
            var userFacingText = new[] { result.Headline, result.Summary }
                .Concat(result.Details.SelectMany(detail => new[] { detail.Label, detail.Explanation }))
                .Concat(result.Notes)
                .Concat(result.MaterialComparisons?.SelectMany(comparison => new[] { comparison.Material, comparison.Summary }) ?? []);
            var untranslatedText = userFacingText.Where(text => !IsFormula(text) && BulgarianResultText.Translate(text) == text && ContainsEnglishWords(text)).ToArray();

            Assert.True(untranslatedText.Length == 0, $"{calculator.Id}: {string.Join(" | ", untranslatedText)}");
        }
    }

    [Fact]
    public void CalculatorCatalog_ExposesValidInputsForEveryCalculator()
    {
        foreach (var calculator in ElectricalCalculatorService.Catalog)
        {
            var values = calculator.Fields.ToDictionary(field => field.Key, field => field.DefaultValue);
            var result = ElectricalCalculationEngine.Calculate(calculator.Id, values);

            Assert.False(string.IsNullOrWhiteSpace(result.PrimaryValue), calculator.Name);
        }
    }

    [Fact]
    public void CableSizing_UsesOegResistivityAndAmpacityScreen()
    {
        var result = Calculate("cable-sizing", new Dictionary<string, string>
        {
            ["mode"] = "current",
            ["load"] = "10",
            ["phase"] = "single",
            ["length"] = "20",
            ["material"] = "copper",
            ["maxDrop"] = "3",
            ["voltage"] = "230",
            ["powerFactor"] = "0.9"
        });

        Assert.Equal("1.50 mm² Copper", result.PrimaryValue);
        Assert.Equal("4.67 V (2.03%)", Detail(result, "Estimated voltage drop"));
        Assert.Equal("1.50 mm²", Detail(result, "Section from preliminary ampacity screen"));
    }

    [Fact]
    public void GeneratorSizing_UsesOegStartingLoadReserveAndPowerFactor()
    {
        var result = Calculate("generator", new Dictionary<string, string>
        {
            ["running"] = "2000",
            ["motor"] = "500",
            ["startMultiplier"] = "3",
            ["reserve"] = "25",
            ["powerFactor"] = "0.8"
        });

        Assert.Equal("4.69 kVA", result.PrimaryValue);
        Assert.Equal("3,750.00 W", Detail(result, "Demand including reserve"));
    }

    [Fact]
    public void ConduitFill_UsesCircularAreasAndRoundsMaximumCountDown()
    {
        var result = Calculate("conduit-fill", new Dictionary<string, string>
        {
            ["cableDiameter"] = "8",
            ["count"] = "3",
            ["conduitDiameter"] = "25",
            ["limit"] = "40"
        });

        Assert.Equal("30.72%", result.PrimaryValue);
        Assert.Equal("3", Detail(result, "Maximum cable count"));
    }

    [Fact]
    public void VoltageDrop_UsesOegSinglePhaseEquationWithoutPowerFactorMultiplier()
    {
        var result = Calculate("voltage-drop", new Dictionary<string, string>
        {
            ["current"] = "10",
            ["section"] = "1.5",
            ["length"] = "20",
            ["phase"] = "single",
            ["material"] = "copper",
            ["voltage"] = "230"
        });

        Assert.Equal("4.67 V (2.03%)", result.PrimaryValue);
        Assert.Equal("Good", Detail(result, "Assessment"));
    }

    private static CalculatorResult Calculate(string calculatorId, IReadOnlyDictionary<string, string> values) =>
        ElectricalCalculationEngine.Calculate(calculatorId, values);

    private static string Detail(CalculatorResult result, string label) =>
        result.Details.Single(line => line.Label == label).Value;

    private static bool ContainsEnglishWords(string text) =>
        System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(the|and|or|for|with|from|used|selected|estimate|estimated|current|voltage|power|load|supply|cable|section|drop|rating|this|that|must|check|verify|enter|actual|required|calculated|system|output|input|single|three|phase|daily|monthly|annual|energy|cost|battery|capacity|recommended|standard|value|area|total|number|room|target|fixture|factor|result|nominal|resistance|conductor|material|OEG|RCD|RCDs|device|modules|panel|remaining|based|allow|approximately|assumes|does|not|include|include|includes|account|accounted|manufacturer|professional|application|connection|installation|temperature|ambient|grouping|coordination|method|limit|maximum|minimum|above|below|within|entered|published|preliminary|screening|table|confirm|check|checklist|curve|fault|equipment|requirements|suitable|certification|location|dust|moisture|water|exposure|strip|length|rated|per|meter|efficiency|usable|runtime|hours|minutes|reserve|starting|running|motor|connected|demand|installed|converter|formula|multiplier|savings|saved|price|purchase|lifetime|glare|uniformity|reflectance|mounting|height|distribution|losses|taxes|charges|utility|bill|earthing|dedicated|protective|inverter|drive|geometric|bends|pulling|tension|derating|local|rules|nearest|approximation|equivalent|interchangeability|gauge|metric|diameter|fill|percentage|conduit|circular|size|selected|chosen|different|known|quantity|quantities|derived|assumes|simple|resistive|DC|AC|sensitivity|poles|arrangement|type|layout|additional|personal|protection|selectivity|suitable|guarantee|safety|approval|design|standardized|list|next|ceiling|base|beyond|spare|enclosure|neutral|earth|terminals|wiring|space|heat|dissipation|capacity|manufacturer|data|nonlinear|sinusoidal|behavior|transient|altitude|polarity|ventilation|controller|controller|usable|age|discharge|operating|calculated|calculation|selected|estimate|screen|reference|temperature|insulation|normative|conservative|preliminary|conductor|resistivity|reference|temperature|single-phase|three-phase|lumen|lumens|watts|watt|rounded|up|down|target|task|assumes|equal|similar|useful|output|energy|power|tariff|kWh|monthly|daily|annualized|cost|savings|existing|replacement|quantity|area|cable|route|resistivity|allowable|voltage|phase|factor|effective|path|summary|notes|important|calculation|details|results|result|estimated|illustrative|approximate|suggested|standard|supply|rating|model|load|current|voltage|resistance|power|formula|assessment|location|exposure|environment|indicative|screening|published|OEG|actual|manufacturer|professional|only|substitute|design|qualified|separately|ambient|grouping|installation|protection|coordination|equipment|requirements|entered|selected|target|requested|usable|nominal|capacity|efficiency|running|starting|reserve|motor|largest|other|including|excluding|converted|sum|three|entered|diversity|factor|installed|module|modules|enclosure|size|standard|list|remaining|selected|base|circuit|devices|groups|per|main|total|ceiling|percentage|battery|runtime|UPS|output|load|power|factor|assumes|actual|varies|age|temperature|rate|inverter|behavior|manufacturer|reserve|requirements|compatible|constant|current|driver|supply|rated|above|entered|dimming|verify|voltage|polarity|limits|ventilation|application|configuration|protection|type|selectivity|sensitivity|local|documentation|chargers|drives|conduit|fill|outside|inside|diameter|area|cable|count|maximum|limit|floor|nearest|whole|gauge|metric|cross-sectional|area|geometric|ampacity|interchangeability|AWG|American|Wire|Gauge|conversion|equivalent|actual|product|certification|IP|code|temporary|immersion|splash|jets|humidity|dust|indoor|outdoor|residential|industrial|yard|bathroom|kitchen|office|bedroom|living|warehouse|custom|target|illuminance|fixture|lumens|lighting|reflectance|luminaire|distribution|losses|purchase|price|lifetime|strip|rated|meter|headroom|recommended|standard|rating|published|list|selected|maximum|entered|distance|route|charging|power|supply|phase|operating|rating|breaker|dedicated|earthing|installation|qualified|professional|safety|approval|design|coordinated|conductor|ampacity|fault|trip|curve|project-specific|required|exceeds|above|greater|positive|valid|choose|select|enter|must|between|any|different|known|quantity|quantities|calculator|catalog|screen|current|maximum|project|design|outside|range|published|section|preliminary|normative|table|confirm|temperature|insulation|ambient|grouping|conservative|stated|reference|case|protection|coordinated|actual|requirements|local|regulations|checked|separately|input|used|calculation|nominal|three-phase|single-phase|line|voltage|model|includes|conductor|resistance|reactance|connection|target|savings|monthly|annually|energy|cost|tariff|power|factor|maximum|minimum|within|above|acceptable|good|high|outside|published|preliminary|range|screen|assessment|selected|material|aluminum|copper|estimated|voltage|drop|percentage|supply|drop|percentage|effective|path|resistance|section|cross-sectional|area|conduit|fill|maximum|cable|count|standard|rating|breaker|load|type|resistive|lighting|motor|battery|UPS|generator|solar|solar|DC|AC|EV|charger|RCD|RCBO|LED|IP|AWG|DIN|Wh|kVA|VA|Ah|W|V|A|kW|kWh|lm|lx|mm²|Ω|mA)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    private static bool IsFormula(string text) =>
        System.Text.RegularExpressions.Regex.IsMatch(text, @"^(?:I|P|R|V|S)\s*=");
}
