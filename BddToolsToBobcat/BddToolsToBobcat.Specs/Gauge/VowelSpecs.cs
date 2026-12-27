using BddToolsToBobcat.Gauge;

namespace BddToolsToBobcat.Specs.Gauge;

/// <summary>Gauge's own .NET project template: a context step, a plain scenario and a table.</summary>
[BobcatFeature("Vowel counts")]
public class VowelSpecs
{
    private VowelCounter _counter = null!;

    [BobcatSpec]
    public void vowel_counts_in_single_word()
    {
        VowelsAre("aeiou");
        TheWordHas("gauge", 3);
    }

    [BobcatSpec]
    public async Task vowel_counts_in_multiple_words()
    {
        VowelsAre("aeiou");
        await AlmostAllWordsHaveVowels("""
            | Word   | Vowel Count |
            | Gauge  | 3           |
            | Mingle | 2           |
            | Snap   | 1           |
            | GoCD   | 1           |
            | Rhythm | 0           |
            """);
    }

    [Step("Vowels in the English language are \"{vowels}\"")]
    internal void VowelsAre(string vowels) => _counter = new VowelCounter(vowels);

    [Step("The word \"{word}\" has {vowels} vowels")]
    internal void TheWordHas(string word, int vowels) => SpecAssert.Check("vowels", _counter.Count(word), vowels);

    [Step("Almost all words have vowels")]
    internal Task AlmostAllWordsHaveVowels(StepTable words) => TableRunner.Run(this, nameof(countVowels), words);

    private int countVowels(string word) => _counter.Count(word);
}
