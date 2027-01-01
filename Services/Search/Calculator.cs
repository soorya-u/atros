// Ported from rustyfiles (crates/rf-app/src/calc.rs), MIT License, Copyright (c) 2026 Özer Güzel (gelenmedya).
using System.Globalization;

namespace Atros.Services.Search;

/// <summary>Arithmetic and unit conversions typed into the search box. Pure: nothing leaves the machine.</summary>
internal static class Calculator
{
    private const int MaxLength = 100;

    private sealed record Unit(string[] Names, string Kind, double Size, double Shift = 0);

    private static Unit U(string kind, double size, params string[] names) => new(names, kind, size);

    private static readonly Unit[] Units =
    [
        U("length", 0.001, "mm", "millimeter", "millimeters", "millimetre", "millimetres"),
        U("length", 0.01, "cm", "centimeter", "centimeters", "centimetre", "centimetres"),
        U("length", 1, "m", "meter", "meters", "metre", "metres"),
        U("length", 1000, "km", "kilometer", "kilometers", "kilometre", "kilometres"),
        U("length", 0.0254, "in", "inch", "inches"),
        U("length", 0.3048, "ft", "foot", "feet"),
        U("length", 0.9144, "yd", "yard", "yards"),
        U("length", 1609.344, "mi", "mile", "miles"),
        U("length", 1852, "nmi", "nautical miles", "nautical mile"),
        U("mass", 1e-6, "mg", "milligram", "milligrams"),
        U("mass", 0.001, "g", "gram", "grams"),
        U("mass", 1, "kg", "kilogram", "kilograms", "kilo", "kilos"),
        U("mass", 1000, "t", "ton", "tons", "tonne", "tonnes"),
        U("mass", 0.028349523125, "oz", "ounce", "ounces"),
        U("mass", 0.45359237, "lb", "lbs", "pound", "pounds"),
        U("volume", 0.001, "ml", "milliliter", "milliliters", "millilitre", "millilitres"),
        U("volume", 0.01, "cl"),
        U("volume", 1, "l", "liter", "liters", "litre", "litres"),
        U("volume", 3.785411784, "gal", "gallon", "gallons"),
        U("speed", 1, "m/s"),
        U("speed", 1 / 3.6, "km/h", "kmh", "kph"),
        U("speed", 0.44704, "mph"),
        U("speed", 1852.0 / 3600, "kn", "knot", "knots"),
        U("data", 0.125, "bit", "bits"),
        U("data", 1, "B", "byte", "bytes"),
        U("data", 1e3, "KB"),
        U("data", 1e6, "MB"),
        U("data", 1e9, "GB"),
        U("data", 1e12, "TB"),
        U("data", 1024, "KiB"),
        U("data", 1048576, "MiB"),
        U("data", 1073741824, "GiB"),
        U("data", 1099511627776, "TiB"),
        U("time", 0.001, "ms", "millisecond", "milliseconds"),
        U("time", 1, "s", "sec", "second", "seconds"),
        U("time", 60, "min", "minute", "minutes"),
        U("time", 3600, "h", "hour", "hours"),
        U("time", 86400, "days", "day", "d"),
        U("time", 604800, "weeks", "week"),
        U("area", 1, "m²", "m2"),
        U("area", 1e6, "km²", "km2"),
        U("area", 0.09290304, "ft²", "ft2"),
        U("area", 1e4, "ha", "hectare", "hectares"),
        U("area", 4046.8564224, "acres", "acre"),
        new(["°C", "c", "celsius"], "temperature", 1, 273.15),
        new(["°F", "f", "fahrenheit"], "temperature", 5.0 / 9, 273.15 - 32 * 5.0 / 9),
        new(["K", "kelvin"], "temperature", 1),
    ];

    /// <summary>The answer when <paramref name="query"/> is a calculation, otherwise null (a lone number included).</summary>
    public static string? Answer(string query)
    {
        query = query.Trim();
        if (query.StartsWith('=')) query = query[1..].Trim();
        else if (query.EndsWith('=')) query = query[..^1].Trim();
        if (query.Length > MaxLength) return null;
        if (Convert(query) is { } converted) return converted;

        return Evaluate(query) is { Operations: > 0 } result ? Write(result.Value, query.Contains(',')) : null;
    }

    private static (double Value, int Operations)? Evaluate(string text)
    {
        if (!text.All(c => char.IsAsciiDigit(c) || " .,+-*/^%()".Contains(c))) return null;
        var parser = new Parser(text);
        return parser.Sum() is { } value && parser.Peek() == '\0' ? (value, parser.Operations) : null;
    }

    private static Unit? Find(string name) =>
        Units.FirstOrDefault(u => u.Names.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase));

    private static string? Convert(string query)
    {
        foreach (var word in (string[])[" to ", " in "])
        {
            // Tried from the back: in "5 in in cm" the first "in" is a unit.
            for (var at = query.LastIndexOf(word, StringComparison.OrdinalIgnoreCase);
                 at >= 0;
                 at = at == 0 ? -1 : query.LastIndexOf(word, at + word.Length - 2, StringComparison.OrdinalIgnoreCase))
            {
                if (Find(query[(at + word.Length)..]) is not { } to) continue;

                var source = query[..at];
                var split = source.ToList().FindIndex(c => char.IsLetter(c) || c == '°');
                if (split < 0 || Evaluate(source[..split].Trim()) is not { } amount) return null;
                if (Find(source[split..]) is not { } from || from.Kind != to.Kind) return null;

                var total = amount.Value * from.Size + from.Shift;
                var value = (total - to.Shift) / to.Size;
                if (Math.Abs(total - to.Shift) < 1e-12 * Math.Max(Math.Abs(total), 1e-300)) value = 0;
                if (from.Kind == "temperature") value = Math.Round(value, 6);
                return Write(value, query.Contains(',')) is { } written ? $"{written} {to.Names[0]}" : null;
            }
        }

        return null;
    }

    // Twelve significant digits without trailing zeros.
    private static string? Write(double value, bool comma)
    {
        if (!double.IsFinite(value) || Math.Abs(value) >= 1e15) return null;
        if (value == 0) return "0";

        var decimals = Math.Clamp(11 - (int)Math.Floor(Math.Log10(Math.Abs(value))), 0, 30);
        var text = value.ToString("F" + decimals, CultureInfo.InvariantCulture);
        if (text.Contains('.')) text = text.TrimEnd('0').TrimEnd('.');
        return comma ? text.Replace('.', ',') : text;
    }

    private sealed class Parser(string text)
    {
        private int _at;
        // The value read last was a lone percentage: "200 + 10%" adds a tenth of the 200.
        private bool _percent;

        public int Operations { get; private set; }

        public char Peek()
        {
            while (_at < text.Length && text[_at] == ' ') _at++;
            return _at < text.Length ? text[_at] : '\0';
        }

        public double? Sum()
        {
            if (Product() is not { } value) return null;
            var ofPercent = _percent;

            while (Peek() is '+' or '-')
            {
                var op = text[_at++];
                Operations++;
                if (Product() is not { } next) return null;
                if (_percent && !ofPercent) next *= value;
                if (op == '-') next = -next;

                var result = value + next;
                var rounding = Math.Min(1e-12 * Math.Max(Math.Abs(value), Math.Abs(next)), 1e-9);
                value = Math.Abs(result) < rounding ? 0 : result;
                _percent = false;
            }

            return value;
        }

        private double? Product()
        {
            if (Value() is not { } value) return null;

            while (Peek() is '*' or '/')
            {
                var op = text[_at++];
                Operations++;
                if (Value() is not { } next) return null;
                _percent = false;
                if (op == '*') value *= next;
                else if (next == 0) return null;
                else value /= next;
            }

            return value;
        }

        private double? Value()
        {
            if (Signed() is not { } value) return null;
            _percent = false;
            if (Peek() != '%') return value;
            _at++;
            _percent = true;
            return value / 100;
        }

        private double? Signed()
        {
            switch (Peek())
            {
                case '+':
                    _at++;
                    return Signed();
                case '-':
                    _at++;
                    return -Signed();
                default:
                    return Power();
            }
        }

        private double? Power()
        {
            if (Plain() is not { } value) return null;
            if (Peek() != '^') return value;
            _at++;
            Operations++;
            return Signed() is { } exponent ? Math.Pow(value, exponent) : null;
        }

        // Depth is bounded by MaxLength.
        private double? Plain()
        {
            if (Peek() == '(')
            {
                _at++;
                var inner = Sum();
                if (Peek() != ')') return null;
                _at++;
                return inner;
            }

            var start = _at;
            while (_at < text.Length && (char.IsAsciiDigit(text[_at]) || text[_at] is '.' or ',')) _at++;
            var number = text[start.._at].Replace(',', '.');
            return double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ? value : null;
        }
    }
}
