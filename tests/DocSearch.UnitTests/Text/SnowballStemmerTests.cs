using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Text;

/// <summary>Russian and Swedish Snowball stemmers and analyzers (EXP-11); expected stems from the Snowball vocabularies.</summary>
public sealed class SnowballStemmerTests
{
    [Theory]
    [InlineData("кроликом", "кролик")]
    [InlineData("кролика", "кролик")]
    [InlineData("важная", "важн")]
    [InlineData("важнейшими", "важн")]
    [InlineData("валяется", "валя")]
    [InlineData("вагоны", "вагон")]
    [InlineData("осторожность", "осторожн")]
    [InlineData("бежала", "бежа")]
    [InlineData("черепаха", "черепах")]
    [InlineData("вдруг", "вдруг")]
    [InlineData("вашего", "ваш")]
    [InlineData("ещё", "ещ")]
    public void Russian(string word, string stem) => RussianStemmer.Stem(word).ShouldBe(stem);

    [Theory]
    [InlineData("klokheten", "klok")]
    [InlineData("kaninen", "kanin")]
    [InlineData("flickorna", "flick")]
    [InlineData("jaktkarlarne", "jaktkarl")]
    [InlineData("klokare", "klok")]
    [InlineData("lycklig", "lyck")]
    [InlineData("katter", "katt")]
    [InlineData("bröderna", "bröd")]
    [InlineData("hus", "hus")]
    [InlineData("hattmakaren", "hattmak")]
    [InlineData("djurens", "djur")]
    public void Swedish(string word, string stem) => SwedishStemmer.Stem(word).ShouldBe(stem);

    [Fact]
    public void Analyzers_drop_stop_words_and_stem_inflected_forms_alike()
    {
        RussianAnalyzer.Analyze("Алиса и Белый Кролик").ShouldBe(["алис", "бел", "кролик"]);
        RussianAnalyzer.Analyze("с Кроликом, у Алисы").ShouldBe(["кролик", "алис"]);
        SwedishAnalyzer.Analyze("Alice och den vita kaninen").ShouldBe(["alic", "vit", "kanin"]);
        TextAnalyzers.Analyze("en", "Mowgli’s brothers").ShouldBe(EnglishAnalyzer.Analyze("Mowgli’s brothers"));
        TextAnalyzers.Name("sv").ShouldBe("swedish-snowball");
        Should.Throw<ArgumentException>(() => TextAnalyzers.Analyze("de", "Hund"));
    }
}
