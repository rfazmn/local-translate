namespace LocalTranslate.Engines.Onnx;

internal static class ModelCard
{
    public const string FileName = "README.md";
    private const string Border = "---";
    private const string LicenseKey = "license:";
    private const int MaxLines = 200;
    private const int MaxLength = 60;

    public static string? ReadLicense(string folder)
    {
        var path = Path.Combine(folder, FileName);
        if (!File.Exists(path))
        {
            return null;
        }

        var lines = File.ReadLines(path).Take(MaxLines).ToArray();
        if (lines.Length == 0 || lines[0].Trim() != Border)
        {
            return null;
        }

        var license = lines.Skip(1)
            .TakeWhile(l => l.Trim() != Border)
            .FirstOrDefault(l => l.StartsWith(LicenseKey, StringComparison.Ordinal))?[LicenseKey.Length..]
            .Trim(' ', '"', '\'');
        return string.IsNullOrEmpty(license) ? null : license[..Math.Min(license.Length, MaxLength)];
    }
}
