// The size comparison in the README. From the sample's folder:
//
//     dotnet run tools/CountLines.cs
//
// It downloads the original files named in tools/sizes.json from GitHub, at the commit written there,
// and counts the same way on both sides. A line counts unless it is:
//
//   * blank, or has no letter or digit in it (lone braces, """, |---|, ====)
//   * a comment, a doc comment, or free prose in a .feature, .spec or .cpt file
//   * a using / import line, or a namespace / package line

#:property PublishAot=false

using System.Text.Json;
using System.Text.RegularExpressions;

var root = Directory.GetCurrentDirectory();
var manifest = JsonSerializer.Deserialize<Manifest>(
    File.ReadAllText(Path.Combine(root, "tools", "sizes.json")), JsonSerializerOptions.Web)!;

using var http = new HttpClient();
var downloaded = new Dictionary<string, string[]>();

Console.WriteLine("| Scenario | Original: text + steps + support | Total | Bobcat: specs + steps + support | Total |");
Console.WriteLine("|---|---|---:|---|---:|");
foreach (var scenario in manifest.Scenarios)
{
    var source = manifest.Sources[scenario.Source];
    int[] original =
    [
        await sum(scenario.Text, source), await sum(scenario.Steps, source), await sum(scenario.Support, source)
    ];

    // In our files the specifications come first and the step helpers after them
    var specLines = 0;
    var helperLines = 0;
    foreach (var file in scenario.Bobcat)
    {
        var (path, lines) = await select(file, null);
        var firstHelper = Array.FindIndex(lines, x => Regex.IsMatch(x, @"^\s*\[(Given|When|Then|Step)\("));
        if (firstHelper < 0) firstHelper = lines.Length;
        if (Path.GetFileName(path).EndsWith("Steps.cs")) firstHelper = 0;

        specLines += count(path, lines[..firstHelper]);
        helperLines += count(path, lines[firstHelper..]);
    }

    var support = await sum(scenario.BobcatSupport, null);
    Console.WriteLine(
        $"| {scenario.Name} | {string.Join(" + ", original)} | {original.Sum()} | {specLines} + {helperLines} + {support} | {specLines + helperLines + support} |");
}

async Task<int> sum(string[]? files, string? source)
{
    var total = 0;
    foreach (var file in files ?? [])
    {
        var (path, lines) = await select(file, source);
        total += count(path, lines);
    }

    return total;
}

// "path", "path#10-20,30-40" (lines), or "path@Login,LogOut" (a class and only these members of it)
async Task<(string Path, string[] Lines)> select(string file, string? source)
{
    var match = Regex.Match(file, @"^(?<path>[^#@]+)(#(?<lines>.+)|@(?<members>.+))?$");
    var path = match.Groups["path"].Value;
    var lines = await read(path, source);

    if (match.Groups["lines"].Success)
    {
        lines = match.Groups["lines"].Value.Split(',').Select(x => x.Split('-').Select(int.Parse).ToArray())
            .SelectMany(range => lines[(range[0] - 1)..range[1]]).ToArray();
    }
    else if (match.Groups["members"].Success)
    {
        lines = lines.Where(x => x.StartsWith("public class "))
            .Concat(match.Groups["members"].Value.Split(',').SelectMany(name => member(lines, name, path)))
            .ToArray();
    }

    return (path, lines);
}

static string[] member(string[] lines, string name, string path)
{
    var declaration = Array.FindIndex(lines, x => Regex.IsMatch(x, $@"^\s*(public|internal|private) .*\b{name}(\(| =|;| \{{)"));
    if (declaration < 0) throw new InvalidOperationException($"No member '{name}' in {path}");

    var start = declaration;
    while (lines[start - 1].TrimStart().StartsWith('[')) start--;

    var indent = lines[declaration].Length - lines[declaration].TrimStart().Length;
    var end = declaration;
    while (lines[end].Length - lines[end].TrimStart().Length > indent && end > declaration
           || !(lines[end].TrimEnd().EndsWith(';') || lines[end] == new string(' ', indent) + "}")) end++;

    return lines[start..(end + 1)];
}

async Task<string[]> read(string path, string? source)
{
    if (source == null) return await File.ReadAllLinesAsync(Path.Combine(root, path));

    var url = $"{source}/{path}";
    if (!downloaded.TryGetValue(url, out var lines))
    {
        downloaded[url] = lines = (await http.GetStringAsync(url)).TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
    }

    return lines;
}

static int count(string path, string[] lines) => Path.GetExtension(path) switch
{
    ".feature" => gherkin(lines),
    ".spec" or ".cpt" => gauge(lines),
    _ => code(lines)
};

static int code(string[] lines)
{
    var total = 0;
    var inComment = false;
    foreach (var line in lines.Select(x => x.Trim()))
    {
        if (line.StartsWith("/*")) inComment = true;
        if (inComment)
        {
            inComment = !line.Contains("*/");
            continue;
        }

        if (!line.Any(char.IsLetterOrDigit) || line.StartsWith("//")) continue;
        if (Regex.IsMatch(line, @"^((global )?using [\w.= ]+;|import .*|package .*|namespace .*|#(region|endregion).*)$")) continue;

        total++;
    }

    return total;
}

static int gherkin(string[] lines)
{
    var total = 0;
    var inDocString = false;
    foreach (var line in lines.Select(x => x.Trim()))
    {
        if (line.StartsWith("\"\"\""))
        {
            inDocString = !inDocString;
            continue;
        }

        if (!line.Any(char.IsLetterOrDigit)) continue;
        if (inDocString || Regex.IsMatch(line, @"^(\||@|(Given|When|Then|And|But|\*) |(Feature|Rule|Background|Example|Examples|Scenario|Scenario Outline):)")) total++;
    }

    return total;
}

static int gauge(string[] lines)
{
    var total = 0;
    for (var i = 0; i < lines.Length; i++)
    {
        var line = lines[i].Trim();
        if (!line.Any(char.IsLetterOrDigit)) continue;

        var underlined = i + 1 < lines.Length && Regex.IsMatch(lines[i + 1].Trim(), "^(=+|-+)$");
        if (underlined || Regex.IsMatch(line, @"^([*#|]|tags:)")) total++;
    }

    return total;
}

record Manifest(Dictionary<string, string> Sources, Scenario[] Scenarios);

record Scenario(string Name, string Source, string[] Text, string[] Steps, string[]? Support, string[] Bobcat, string[]? BobcatSupport);
