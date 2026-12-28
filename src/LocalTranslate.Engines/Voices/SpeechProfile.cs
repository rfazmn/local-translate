namespace LocalTranslate.Engines.Voices;

internal sealed record SpeechProfile
{
    public required INumberWords Numbers { get; init; }
    public required string DecimalComma { get; init; }
    public required string DecimalPoint { get; init; }
    public required string Minus { get; init; }
    public required string Percent { get; init; }
    public bool IsPercentFirst { get; init; }
    public string Range { get; init; } = "";
    public required string Fraction { get; init; }
    public required string And { get; init; }
    public required string Plus { get; init; }
    public required string EqualTo { get; init; }
    public required string At { get; init; }
    public required string Link { get; init; }
    public string FullHour { get; init; } = "{0}";
    public string HourAndMinutes { get; init; } = "{0} {1}";
    public string Date { get; init; } = "{0} {1} {2}";
    public bool HasOrdinalDays { get; init; }
    public bool HasOrdinalDots { get; init; }
    public required string Months { get; init; }
    public required string Abbreviations { get; init; }
    public required string Units { get; init; }
    public string OneBeforeUnit { get; init; } = "";
    public string UnitPlurals { get; init; } = "";
    public required string LetterNames { get; init; }
    public string Vowels { get; init; } = "AEIOUY";
}
