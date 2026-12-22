using System.Text.RegularExpressions;

namespace ElectricCalcApp.Services;

public static class BulgarianResultText
{
    private static readonly IReadOnlyDictionary<string, string> Fixed = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Estimated standard conductor size"] = "Оценено стандартно сечение на проводника",
        ["Illustrative breaker rating"] = "Ориентировъчен номинал на прекъсвача",
        ["Estimated lighting quantity"] = "Оценен брой осветители",
        ["Estimated electricity use"] = "Оценено потребление на електроенергия",
        ["Estimated LED savings"] = "Оценени икономии от LED осветление",
        ["LED supply estimate"] = "Оценка на захранването за LED лента",
        ["Illustrative IP rating"] = "Ориентировъчна степен на защита IP",
        ["Existing watts × quantity × daily hours × days per month ÷ 1,000."] = "Мощност на съществуващото осветление × брой × часове дневно × дни месечно ÷ 1 000.",
        ["LED watts × quantity × daily hours × days per month ÷ 1,000."] = "Мощност на LED осветлението × брой × часове дневно × дни месечно ÷ 1 000.",
        ["Load type"] = "Тип товар",
        ["I = P ÷ (V × cos φ)."] = "I = P ÷ (V × cos φ).",
        ["Load current × 1.15 for the selected load type."] = "Ток на товара × 1,15 за избрания тип товар.",
        ["Next rating from OEG’s published 6–63 A list."] = "Следващ номинал от публикувания списък на OEG от 6 до 63 A.",
        ["The reserve factor is an estimate; it does not select a breaker curve or verify coordination."] = "Коефициентът на резерв е ориентировъчен; той не избира характеристиката на прекъсвача и не проверява координацията.",
        ["Ohm’s law results"] = "Резултати по закона на Ом",
        ["R = V ÷ I."] = "R = V ÷ I.",
        ["P = V × I = I² × R = V² ÷ R."] = "P = V × I = I² × R = V² ÷ R.",
        ["Conductor resistivity used: 0.017500 Ω·mm²/m at the model reference temperature."] = "Използвано специфично съпротивление на проводника: 0,017500 Ω·mm²/m при референтната температура на модела.",
        ["S = phase factor × one-way length × current × resistivity ÷ allowable voltage drop."] = "S = фазов коефициент × дължина в едната посока × ток × специфично съпротивление ÷ допустим пад на напрежение.",
        ["Uses OEG’s published screening values; it is not a normative ampacity table."] = "Използва предварителните стойности на OEG; това не е нормативна таблица за допустим ток.",
        ["The greater of the voltage-drop requirement and preliminary ampacity screen."] = "По-голямата стойност между изискването за пад на напрежение и предварителната проверка на допустимия ток.",
        ["Estimate only. It is not a substitute for a design by a qualified electrical professional."] = "Само ориентировъчна оценка. Не замества проект от квалифициран електропроектант.",
        ["Cable ampacity, protective-device coordination, installation method, ambient temperature, grouping, and local regulations must be checked separately."] = "Проверете отделно допустимия ток на кабела, координацията на защитните апарати, начина на полагане, околната температура, групирането и местните нормативи.",
        ["Within the selected voltage-drop limit"] = "В рамките на избрания лимит за пад на напрежение",
        ["Above the selected voltage-drop limit"] = "Над избрания лимит за пад на напрежение",
        ["OEG thresholds: up to 3%, up to 5%, and above 5%."] = "Прагове на OEG: до 3%, до 5% и над 5%.",
        ["Outside the published preliminary range"] = "Извън публикувания предварителен диапазон",
        ["Outside the published section range"] = "Извън публикувания диапазон на сеченията",
        ["Copper"] = "Мед",
        ["Aluminum"] = "Алуминий",
        ["Voltage"] = "Напрежение", ["Current"] = "Ток", ["Resistance"] = "Съпротивление", ["Power"] = "Мощност", ["Load current"] = "Ток на товара", ["Supply voltage"] = "Захранващо напрежение", ["Selected material"] = "Избран материал", ["Section required by voltage drop"] = "Сечение според пада на напрежение", ["Section from preliminary ampacity screen"] = "Сечение според предварителната проверка на допустимия ток", ["Minimum calculated section"] = "Минимално изчислено сечение", ["Estimated voltage drop"] = "Оценен пад на напрежение", ["Allowed voltage drop"] = "Допустим пад на напрежение", ["Conductor resistance"] = "Съпротивление на проводника", ["Voltage-drop model"] = "Модел за пад на напрежение", ["Percentage of supply"] = "Процент от захранващото напрежение", ["Assessment"] = "Оценка", ["Approximate receiving voltage"] = "Приблизително напрежение в края", ["Supply"] = "Захранване", ["Power factor"] = "Фактор на мощността", ["Formula"] = "Формула", ["Result"] = "Резултат", ["Design current with reserve"] = "Проектен ток с резерв", ["Suggested standard rating"] = "Предложен стандартен номинал", ["Target illuminance"] = "Целева осветеност", ["Required total luminous flux"] = "Необходим общ светлинен поток", ["Fixture count"] = "Брой осветители", ["Daily energy"] = "Дневна енергия", ["Monthly energy"] = "Месечна енергия", ["Monthly cost"] = "Месечен разход", ["Annualized cost"] = "Годишен разход", ["Existing lighting"] = "Съществуващо осветление", ["LED lighting"] = "LED осветление", ["Energy saved"] = "Спестена енергия", ["Energy reduction"] = "Намаление на потреблението", ["Monthly cost saved"] = "Месечна икономия", ["Annual cost saved"] = "Годишна икономия", ["Strip power"] = "Мощност на лентата", ["Operating current"] = "Работен ток", ["Supply with reserve"] = "Захранване с резерв", ["Recommended standard rating"] = "Препоръчителен стандартен номинал", ["Supply current"] = "Ток на захранването", ["Location"] = "Местоположение", ["Dust exposure"] = "Запрашеност", ["Moisture"] = "Влажност", ["Water exposure"] = "Излагане на вода", ["Environment"] = "Среда", ["Indicative rating"] = "Ориентировъчна степен", ["Charging power"] = "Мощност на зареждане", ["Estimated current"] = "Оценен ток", ["Estimated cable size"] = "Оценено сечение на кабела", ["Voltage drop"] = "Пад на напрежение", ["Indicative breaker"] = "Ориентировъчен прекъсвач", ["Installed load"] = "Инсталирана мощност", ["Demand load"] = "Изчислителна мощност", ["Circuit devices"] = "Апарати по вериги", ["RCD devices"] = "ДТЗ", ["Main device"] = "Главен апарат", ["Total with reserve"] = "Общо с резерв", ["Suggested panel"] = "Предложено табло", ["Remaining modules"] = "Оставащи модули", ["Input load"] = "Входен товар", ["Cable loss"] = "Загуби в кабела", ["Load energy"] = "Енергия на товара", ["Required nominal battery energy"] = "Необходим номинален капацитет на акумулатора", ["Battery capacity"] = "Капацитет на акумулатора", ["UPS output"] = "Изходна мощност на UPS", ["Running load"] = "Работен товар", ["Motor-starting load"] = "Товар при пуск на двигателя", ["Demand including reserve"] = "Мощност с резерв", ["Estimated generator rating"] = "Оценена мощност на генератора", ["Connected load"] = "Свързана мощност", ["Protective-device arrangement"] = "Конфигурация на защитата", ["Indicative type"] = "Ориентировъчен тип", ["Pole count"] = "Брой полюси", ["Sensitivity"] = "Чувствителност", ["Area per cable"] = "Площ на един кабел", ["Total cable area"] = "Обща площ на кабелите", ["Conduit internal area"] = "Вътрешна площ на тръбата", ["Fill percentage"] = "Процент запълване", ["Area at selected limit"] = "Площ при избрания лимит", ["Maximum cable count"] = "Максимален брой кабели", ["Calculated AWG"] = "Изчислен AWG", ["Nearest whole AWG"] = "Най-близък цял AWG размер", ["Equivalent diameter"] = "Еквивалентен диаметър", ["Metric area"] = "Метрично сечение",
        ["I = P ÷ (V × cos φ) for single-phase, or P ÷ (√3 × V × cos φ) for three-phase."] = "I = P ÷ (V × cos φ) при еднофазно захранване или P ÷ (√3 × V × cos φ) при трифазно.", ["The supplied current is used directly."] = "Използва се директно въведеният ток.", ["Nominal three-phase line voltage."] = "Номинално линейно напрежение при трифазно захранване.", ["Nominal single-phase voltage."] = "Номинално напрежение при еднофазно захранване.", ["R = resistivity ÷ cross-sectional area."] = "R = специфично съпротивление ÷ площ на напречното сечение.", ["Single-phase: 2 × I × L × ρ ÷ S. Three-phase: √3 × I × L × ρ ÷ S."] = "Еднофазно: 2 × I × L × ρ ÷ S. Трифазно: √3 × I × L × ρ ÷ S.", ["Voltage drop ÷ system voltage × 100."] = "Пад на напрежение ÷ системно напрежение × 100.", ["Supply voltage minus estimated line drop."] = "Захранващо напрежение минус оценения пад по линията.", ["Nominal supply voltage used in the calculation."] = "В изчислението е използвано номиналното захранващо напрежение.", ["cos φ for AC active-power conversion."] = "cos φ при преобразуване на активна мощност в променливотокова верига.", ["Three-phase calculation includes √3."] = "При трифазно изчисление се използва множител √3.", ["Single-phase calculation."] = "Еднофазно изчисление.", ["Three-phase multiplier: √3."] = "Множител за трифазно захранване: √3.", ["Single-phase multiplier: 1."] = "Множител за еднофазно захранване: 1.", ["V = I × R, or derived from the known pair."] = "V = I × R или се извежда от известната двойка величини.", ["I = V ÷ R; power combinations use P = V × I."] = "I = V ÷ R; при комбинации с мощност се използва P = V × I.", ["R = V ÷ I."] = "R = V ÷ I.", ["P = V × I = I² × R = V² ÷ R."] = "P = V × I = I² × R = V² ÷ R.", ["Illustrative target chosen by room type; verify with a lighting design standard for the actual task."] = "Ориентировъчна стойност според помещението; проверете спрямо стандарта за осветление и конкретната дейност.", ["Room area × target illuminance."] = "Площ на помещението × целева осветеност.", ["Required total lumens ÷ lumens per fixture, rounded up."] = "Необходим общ светлинен поток ÷ лумени на осветител, закръглено нагоре.", ["Power in watts × hours per day ÷ 1,000."] = "Мощност във ватове × часове на ден ÷ 1 000.", ["Daily energy × days per month."] = "Дневна енергия × дни в месеца.", ["Monthly kWh × entered tariff per kWh."] = "Месечни kWh × въведената цена за kWh.", ["Monthly cost × 12; assumes the entered usage repeats each month."] = "Месечен разход × 12; приема се, че въведеното потребление се повтаря всеки месец.", ["Existing energy minus LED energy."] = "Енергия при старото осветление минус енергията при LED осветлението.", ["Power reduction ÷ existing lamp power × 100."] = "Намаление на мощността ÷ мощност на старата лампа × 100.", ["Monthly energy saved × entered tariff."] = "Спестена месечна енергия × въведената тарифа.", ["Monthly savings × 12."] = "Месечна икономия × 12.", ["Length × rated watts per meter."] = "Дължина × номинална мощност на метър.", ["Strip power ÷ strip voltage."] = "Мощност на лентата ÷ напрежение на лентата.", ["Strip power × (1 + reserve percentage)."] = "Мощност на лентата × (1 + процент резерв).", ["Next rating from OEG’s published supply list."] = "Следващ номинал от публикувания списък на OEG.", ["Recommended supply power ÷ output voltage."] = "Препоръчителна мощност на захранването ÷ изходно напрежение.", ["OEG input used by the rating selection rules."] = "Входен параметър на OEG за правилата за избор на степен.", ["Confirm the required IP code and product certification for the actual location."] = "Потвърдете необходимия IP код и сертификацията на продукта за конкретното място.", ["User-entered charger power."] = "Въведена от потребителя мощност на зарядното.", ["P ÷ (√3 × 400 V × cos φ)."] = "P ÷ (√3 × 400 V × cos φ).", ["P ÷ (230 V × cos φ)."] = "P ÷ (230 V × cos φ).", ["Calculated from the selected maximum drop and OEG’s material resistivity."] = "Изчислено според избрания максимален пад и специфичното съпротивление на материала според OEG.", ["OEG conservative screening value; not a normative ampacity table."] = "Консервативна предварителна стойност на OEG; не е нормативна таблица за допустим ток.", ["Single-phase: 2 × L × I × ρ ÷ S. Three-phase: √3 × L × I × ρ ÷ S."] = "Еднофазно: 2 × L × I × ρ ÷ S. Трифазно: √3 × L × I × ρ ÷ S.", ["Next OEG standard rating at or above 1.1 × operating current."] = "Следващ стандартен номинал на OEG, равен на или по-голям от 1,1 × работния ток.", ["Sum of the three entered loads, converted to kW."] = "Сбор на трите въведени товара, преобразуван в kW.", ["Installed load × user-entered diversity factor."] = "Инсталирана мощност × въведения коефициент на едновременност.", ["Entered cos φ used for current estimation."] = "Въведеният cos φ, използван за оценка на тока.", ["Number of circuits × modules per circuit device."] = "Брой вериги × модули за апарат на верига.", ["RCD groups × modules per RCD."] = "Групи ДТЗ × модули за една ДТЗ.", ["Entered module allowance for the main device."] = "Въведеният брой модули за главния апарат.", ["Ceiling of base module count × (1 + reserve percentage)."] = "Закръгляне нагоре на базовия брой модули × (1 + процент резерв).", ["Next enclosure size from OEG’s standard list."] = "Следващ размер на табло от стандартния списък на OEG.", ["Selected panel size minus base installed modules."] = "Избран размер на таблото минус базовия брой инсталирани модули.", ["DC load power entered by the user."] = "Въведена от потребителя мощност на DC товара.", ["DC load power ÷ (system voltage × efficiency)."] = "Мощност на DC товара ÷ (системно напрежение × ефективност).", ["S = 2 × one-way length × current × resistivity ÷ allowable voltage drop."] = "S = 2 × дължина в едната посока × ток × специфично съпротивление ÷ допустим пад на напрежение.", ["2 × current × one-way length × resistivity ÷ standard section."] = "2 × ток × дължина в едната посока × специфично съпротивление ÷ стандартно сечение.", ["Estimated current × voltage drop."] = "Оценен ток × пад на напрежение.", ["Actual runtime varies with battery age, temperature, discharge rate, inverter behavior, and manufacturer reserve requirements."] = "Реалното време на работа зависи от възрастта на акумулатора, температурата, разряда, работата на инвертора и изискванията на производителя за резерв.", ["Load watts × runtime in hours."] = "Мощност на товара във ватове × време на работа в часове.", ["Load energy ÷ (UPS efficiency × usable battery fraction)."] = "Енергия на товара ÷ (ефективност на UPS × използваема част от капацитета на акумулатора).", ["Required nominal Wh ÷ battery voltage."] = "Необходима номинална енергия във Wh ÷ напрежение на акумулатора.", ["Load watts ÷ load power factor."] = "Мощност на товара във ватове ÷ фактор на мощността на товара.", ["For constant-current systems, verify the LED string’s required current and voltage range; the estimate alone is not enough to select a driver."] = "При системи с постоянен ток проверете необходимия ток и диапазона на напрежение на LED веригата; тази оценка сама по себе си не е достатъчна за избор на драйвер.", ["Verify output voltage, polarity, load limits, enclosure, and ventilation."] = "Проверете изходното напрежение, поляритета, ограниченията на товара, корпуса и вентилацията.", ["Check actual device widths, neutral/earth terminals, wiring space, heat dissipation, and manufacturer enclosure capacity."] = "Проверете реалната ширина на апаратите, клемите за нула и защитен проводник, мястото за окабеляване, отвеждането на топлината и капацитета на таблото според производителя.", ["The simultaneity factor is an estimate and should be selected from the actual load profile and applicable design rules."] = "Коефициентът на едновременност е ориентировъчен и трябва да се избере според реалния профил на товара и приложимите проектни правила.", ["This calculation assumes a simple resistive DC or equivalent load."] = "Изчислението приема прост активен DC товар или еквивалентен товар.", ["For non-sinusoidal or motor loads, real current can differ; check equipment ratings and manufacturer data."] = "При несинусоидални товари или двигатели реалният ток може да се различава; проверете номиналните данни на оборудването и документацията на производителя.", ["The ampacity figures are OEG’s conservative preliminary screen for a stated reference case, not a normative table. Confirm conductor installation, insulation, ambient temperature, grouping, and protection coordination."] = "Стойностите за допустим ток на OEG са консервативна предварителна оценка за зададени условия, а не нормативна таблица. Проверете полагането, изолацията, околната температура, групирането и координацията на защитите.", ["The model includes conductor resistance only and does not model cable reactance, temperature correction, or connection resistance."] = "Моделът отчита само съпротивлението на проводника и не включва реактивното съпротивление на кабела, температурни корекции или съпротивление на връзките.", ["Breaker rating and trip curve must be coordinated with conductor ampacity, fault current, and equipment requirements. The suggested rating is not a safety approval."] = "Номиналът и характеристиката на прекъсвача трябва да се съгласуват с допустимия ток на проводника, тока на повреда и изискванията на оборудването. Предложението не представлява потвърждение за безопасност.", ["This OEG estimate does not account for mounting height, reflectance, luminaire distribution, losses, glare, or uniformity."] = "Оценката на OEG не отчита височината на монтаж, отражателната способност, разпределението на светлината, загубите, заслепяването или равномерността.", ["Tariff, taxes, and fixed charges are not checked against a utility bill."] = "Тарифата, данъците и постоянните такси не са сверени със сметка от доставчика.", ["The comparison assumes equal daily operating time and similar useful light output. Purchase price and lamp lifetime are not included."] = "Сравнението приема еднакво дневно време на работа и сходен полезен светлинен поток. Покупната цена и животът на лампите не са включени.", ["Check the strip voltage, controller rating, connection limits, and voltage drop along the strip."] = "Проверете напрежението на лентата, номинала на контролера, ограниченията на връзките и пада на напрежение по лентата.", ["This is a screening helper, not a certification or guarantee that a product is suitable for the application."] = "Това е помощна предварителна проверка, а не сертификат или гаранция, че продуктът е подходящ за приложението.", ["EV circuit design requires dedicated protective-device, earthing, and installation checks by a qualified professional."] = "Проектирането на верига за електромобил изисква отделна проверка на защитите, заземяването и начина на монтаж от квалифициран специалист.", ["This helper does not establish suitability or compliance. Follow local requirements and the manufacturer’s documentation for EV chargers, inverters, and drives."] = "Този помощник не установява пригодност или съответствие. Спазвайте местните изисквания и документацията на производителя за зарядни станции, инвертори и задвижвания.", ["This geometric estimate does not account for bends, pulling tension, thermal derating, or local conduit-fill rules."] = "Геометричната оценка не отчита огъвания, усилие при изтегляне, температурно намаляване на допустимия ток или местни правила за запълване на тръби.", ["The nearest AWG size is an approximation; AWG and metric cable standards do not always have exact equivalents."] = "Най-близкият размер AWG е приближение; стандартите AWG и метричните стандарти за кабели невинаги имат точно съответствие.", ["Conductor area is geometric and does not establish cable ampacity or interchangeability."] = "Сечението е геометрична стойност и не определя допустимия ток или взаимозаменяемостта на кабелите."
    };

    public static string Translate(string value)
    {
        if (Fixed.TryGetValue(value, out var translation))
            return translation;

        return TranslateDynamic(value);
    }

    private static string TranslateDynamic(string value)
    {
        var match = Regex.Match(value, @"^From (.+) = (.+) and (.+) = (.+), the derived current is (.+) A, resistance is (.+) Ω, and power is (.+) W\.$");
        if (match.Success)
            return $"При {match.Groups[1].Value} = {match.Groups[2].Value} и {match.Groups[3].Value} = {match.Groups[4].Value} получените ток, съпротивление и мощност са съответно {match.Groups[5].Value} A, {match.Groups[6].Value} Ω и {match.Groups[7].Value} W.";

        match = Regex.Match(value, @"^For (.+) A over (.+) m using (.+) mm² (.+), OEG’s model estimates a drop of (.+) V\.$");
        if (match.Success)
            return $"При ток {match.Groups[1].Value} A по трасе с дължина {match.Groups[2].Value} m и проводник {match.Groups[3].Value} mm² {match.Groups[4].Value}, моделът на OEG оценява пад от {match.Groups[5].Value} V.";

        match = Regex.Match(value, @"^Estimated current is (.+) A\. The selected material reaches (.+) V \((.+)\) drop at (.+) mm²\.$");
        if (match.Success)
            return $"Оцененият ток е {match.Groups[1].Value} A. При избрания материал и сечение {match.Groups[4].Value} mm² падът е {match.Groups[2].Value} V ({match.Groups[3].Value}).";

        match = Regex.Match(value, @"^Estimated operating current is (.+) A; the OEG load-type reserve gives (.+) A and a next standard rating of (.+) A\.$");
        if (match.Success)
            return $"Оцененият работен ток е {match.Groups[1].Value} A; резервът на OEG за този тип товар дава {match.Groups[2].Value} A и следващ стандартен номинал {match.Groups[3].Value} A.";

        match = Regex.Match(value, @"^OEG’s lumen method estimates (.+) lm total output and (.+) fixtures for the selected area and room target\.$");
        if (match.Success)
            return $"Методът на OEG за светлинен поток оценява общо {match.Groups[1].Value} lm и {match.Groups[2].Value} осветителя за зададената площ и целева осветеност.";

        match = Regex.Match(value, @"^Estimated cost is (.+) per month at the entered tariff\.$");
        if (match.Success)
            return $"Оцененият разход при въведената тарифа е {match.Groups[1].Value} месечно.";

        match = Regex.Match(value, @"^Estimated savings are (.+) per month and (.+) per year\.$");
        if (match.Success)
            return $"Оценената икономия е {match.Groups[1].Value} месечно и {match.Groups[2].Value} годишно.";

        match = Regex.Match(value, @"^The strip uses (.+) W\. OEG’s standard rating list rounds the calculated (.+) W requirement up to (.+) W\.$");
        if (match.Success)
            return $"Лентата потребява {match.Groups[1].Value} W. Според стандартния списък на OEG изискването от {match.Groups[2].Value} W се закръгля нагоре до {match.Groups[3].Value} W.";

        match = Regex.Match(value, @"^OEG’s selection rules return (IP\d+) for the entered location, dust, moisture, and water-exposure inputs\.$");
        if (match.Success)
            return $"Правилата за избор на OEG определят {match.Groups[1].Value} за въведените местоположение, запрашеност, влажност и излагане на вода.";

        match = Regex.Match(value, @"^Estimated charging current is (.+) A; voltage-drop sizing gives (.+) mm² (.+) at the entered route length\.$");
        if (match.Success)
            return $"Оцененият заряден ток е {match.Groups[1].Value} A; според пада на напрежение при въведената дължина е необходимо сечение {match.Groups[2].Value} mm² {match.Groups[3].Value}.";

        match = Regex.Match(value, @"^Connected load is (.+) kW\. OEG’s entered diversity factor gives (.+) kW design demand\.$");
        if (match.Success)
            return $"Свързаната мощност е {match.Groups[1].Value} kW. Въведеният коефициент на едновременност на OEG дава изчислителна мощност {match.Groups[2].Value} kW.";

        match = Regex.Match(value, @"^Base installation uses (.+) modules; with reserve, OEG selects a (.+)-module panel, leaving (.+) modules beyond the base count\.$");
        if (match.Success)
            return $"Базовата конфигурация използва {match.Groups[1].Value} модула; с резерв OEG избира табло с {match.Groups[2].Value} модула, като остават {match.Groups[3].Value} модула над базовия брой.";

        match = Regex.Match(value, @"^Estimated current is (.+) A\. At the selected voltage-drop target, the recommended voltage-drop-based size is (.+) mm²\.$");
        if (match.Success)
            return $"Оцененият ток е {match.Groups[1].Value} A. При избрания целеви пад на напрежение препоръчителното сечение е {match.Groups[2].Value} mm².";

        match = Regex.Match(value, @"^Allow approximately (.+) Wh of nominal battery energy and (.+) VA of UPS output for the entered load and runtime\.$");
        if (match.Success)
            return $"За въведения товар и време на работа предвидете приблизително {match.Groups[1].Value} Wh номинална енергия на акумулатора и {match.Groups[2].Value} VA изходна мощност на UPS.";

        match = Regex.Match(value, @"^The estimated starting demand with reserve is (.+) W; at the entered power factor this is (.+) kVA\.$");
        if (match.Success)
            return $"Оценената пускова мощност с резерв е {match.Groups[1].Value} W, или {match.Groups[2].Value} kVA при въведения фактор на мощността.";

        match = Regex.Match(value, @"^Select a compatible (.+) supply rated at or above (.+) W and (.+) A at the entered output voltage\.$");
        if (match.Success)
            return $"Изберете съвместимо захранване тип „{match.Groups[1].Value}“ с номинал поне {match.Groups[2].Value} W и {match.Groups[3].Value} A при въведеното изходно напрежение.";

        match = Regex.Match(value, @"^Target drop: (.+) V at (.+) V\.$");
        if (match.Success)
            return $"Целевият пад е {match.Groups[1].Value} V при напрежение {match.Groups[2].Value} V.";

        match = Regex.Match(value, @"^(.+) kW requires approximately (.+) A at (.+) V\.$");
        if (match.Success)
            return $"За мощност {match.Groups[1].Value} kW са необходими приблизително {match.Groups[2].Value} A при {match.Groups[3].Value} V.";

        match = Regex.Match(value, @"^(.+) A corresponds to approximately (.+) kW at (.+) V\.$");
        if (match.Success)
            return $"Ток {match.Groups[1].Value} A съответства приблизително на {match.Groups[2].Value} kW при {match.Groups[3].Value} V.";

        return value;
    }
}
