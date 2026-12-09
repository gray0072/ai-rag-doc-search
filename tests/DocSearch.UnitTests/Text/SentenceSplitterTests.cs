using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Text;

/// <summary>Real paragraphs of the books (dialogue is where splitting goes wrong).</summary>
public sealed class SentenceSplitterTests
{
    [Fact]
    public void English_dialogue_keeps_the_speech_tag_with_the_quote()
    {
        Split("en", "“Quick, Dorothy!” she screamed. “Run for the cellar!”").ShouldBe([
            "“Quick, Dorothy!” she screamed.",
            "“Run for the cellar!”",
        ]);
    }

    [Fact]
    public void English_abbreviations_do_not_end_a_sentence()
    {
        Split("en", "“Now there is Mr. Joker, one of our clowns,” continued the china lady, “who is always trying to stand upon his head. He has broken himself so often that he is mended in a hundred places, and doesn’t look at all pretty. Here he comes now, so you can see for yourself.”")
            .ShouldBe([
                "“Now there is Mr. Joker, one of our clowns,” continued the china lady, “who is always trying to stand upon his head.",
                "He has broken himself so often that he is mended in a hundred places, and doesn’t look at all pretty.",
                "Here he comes now, so you can see for yourself.”",
            ]);
    }

    [Fact]
    public void Initials_do_not_end_a_sentence()
    {
        Split("en", "L. Frank Baum Chicago, April, 1900.").ShouldBe(["L. Frank Baum Chicago, April, 1900."]);
        Split("ru", "Перевод А. Д’Актиля. Издание 1923 года.").ShouldBe(["Перевод А. Д’Актиля.", "Издание 1923 года."]);
    }

    [Fact]
    public void Russian_dialogue_dash_followed_by_the_author_words_continues_the_sentence()
    {
        Split("ru", "— Ты не слушаешь! — сурово сказала Алисе Мышь. — О чем ты думаешь?").ShouldBe([
            "— Ты не слушаешь! — сурово сказала Алисе Мышь.",
            "— О чем ты думаешь?",
        ]);
        Split("ru", "— Огур!.. — сказал Отец Волк. — Пора мне идти на охоту.").ShouldBe([
            "— Огур!.. — сказал Отец Волк.",
            "— Пора мне идти на охоту.",
        ]);
    }

    [Fact]
    public void Russian_sentences_inside_a_reply_are_split()
    {
        Split("ru", "— Я уйду, — спокойно ответил Табаки. — Слышите, в чащах рычит Шер Хан? Я мог бы даже и не говорить вам о нем.").ShouldBe([
            "— Я уйду, — спокойно ответил Табаки.",
            "— Слышите, в чащах рычит Шер Хан?",
            "Я мог бы даже и не говорить вам о нем.",
        ]);
    }

    [Fact]
    public void Swedish_guillemets_on_both_sides_are_handled()
    {
        Split("sv", "»Det här var skojigt!» sade Alice. »Jag tror jag skjuts ihop som en kikare!»").ShouldBe([
            "»Det här var skojigt!» sade Alice.",
            "»Jag tror jag skjuts ihop som en kikare!»",
        ]);
        Split("sv", "»Tusen tack för god mat», sade han och slickade sig om nosen. »Så vackra de ädla barnen äro! Och så'na stora ögon de ha! Sannerligen, sannerligen, jag borde ha kommit ihåg, att kungabarn äro fullfärdiga redan i vaggan.»")
            .ShouldBe([
                "»Tusen tack för god mat», sade han och slickade sig om nosen.",
                "»Så vackra de ädla barnen äro!",
                "Och så'na stora ögon de ha!",
                "Sannerligen, sannerligen, jag borde ha kommit ihåg, att kungabarn äro fullfärdiga redan i vaggan.»",
            ]);
    }

    [Fact]
    public void Swedish_abbreviations_do_not_end_a_sentence()
    {
        Split("sv", "Det finns djur, t.ex. Kaa och Baloo. De bor i djungeln.").ShouldBe([
            "Det finns djur, t.ex. Kaa och Baloo.",
            "De bor i djungeln.",
        ]);
    }

    [Fact]
    public void Verse_line_breaks_are_whitespace()
    {
        Split("en", "Now Rann the Kite brings home the night\nThat Mang the Bat sets free.\nThe herds are shut in byre and hut.").ShouldBe([
            "Now Rann the Kite brings home the night\nThat Mang the Bat sets free.",
            "The herds are shut in byre and hut.",
        ]);
    }

    [Fact]
    public void Spans_point_into_the_text_without_surrounding_whitespace()
    {
        const string text = "  One. Two!  ";

        var spans = SentenceSplitter.ForLanguage("en").Split(text);

        spans.ShouldBe([new TextSpan(2, 4), new TextSpan(7, 4)]);
        SentenceSplitter.ForLanguage("en").Split("   ").ShouldBeEmpty();
    }

    [Fact]
    public void ForLanguage_rejects_unknown_languages() =>
        Should.Throw<ArgumentException>(() => SentenceSplitter.ForLanguage("de"));

    [Fact]
    public async Task Every_paragraph_of_the_corpus_splits_into_sentences_that_cover_it()
    {
        var corpus = await TestCorpus.GetAsync();

        foreach (var edition in corpus.Editions)
        {
            var splitter = SentenceSplitter.ForLanguage(edition.Language);
            foreach (var paragraph in edition.Paragraphs)
            {
                var spans = splitter.Split(paragraph.Text);
                spans.ShouldNotBeEmpty(paragraph.Id.ToString());
                spans[0].Start.ShouldBe(0, paragraph.Id.ToString());
                spans[^1].End.ShouldBe(paragraph.Text.Length, paragraph.Id.ToString());
                for (var i = 1; i < spans.Count; i++)
                {
                    var gap = paragraph.Text[spans[i - 1].End..spans[i].Start];
                    (gap.Length > 0 && string.IsNullOrWhiteSpace(gap)).ShouldBeTrue(paragraph.Id.ToString());
                }
            }
        }
    }

    private static IReadOnlyList<string> Split(string language, string text) => SentenceSplitter.ForLanguage(language).SplitToStrings(text);
}
