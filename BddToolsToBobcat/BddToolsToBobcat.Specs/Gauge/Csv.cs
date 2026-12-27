namespace BddToolsToBobcat.Specs.Gauge;

public static class Csv
{
    /// <summary>Good for plain values; a quoted comma needs a real CSV reader.</summary>
    public static StepTable Read(string file) => File.ReadAllText(file).Replace(',', '|');
}
