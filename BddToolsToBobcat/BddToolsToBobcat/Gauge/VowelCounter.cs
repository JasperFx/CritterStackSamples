namespace BddToolsToBobcat.Gauge;

/// <summary>Counts the letters of a word that a language treats as vowels.</summary>
public class VowelCounter(string vowels)
{
    public int Count(string word) => word.Count(letter => vowels.Contains(letter));
}
