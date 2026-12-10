using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Text;

public sealed class EnglishAnalyzerTests
{
    [Fact]
    public void Lower_cases_drops_stop_words_and_possessives_and_stems()
    {
        EnglishAnalyzer.Analyze("The Witches of the East and Mowgli’s wolves were running.")
            .ShouldBe(["witch", "east", "mowgli", "wolv", "were", "run"]);
    }

    [Fact]
    public void Apostrophes_inside_a_word_are_dropped()
    {
        EnglishAnalyzer.Analyze("don't Don’t").ShouldBe(["dont", "dont"]);
    }

    [Fact]
    public void Other_alphabets_pass_lower_cased()
    {
        EnglishAnalyzer.Analyze("Где жил Волшебник Оз?").ShouldBe(["где", "жил", "волшебник", "оз"]);
    }
}
