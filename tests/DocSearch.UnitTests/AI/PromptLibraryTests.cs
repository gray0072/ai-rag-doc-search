using DocSearch.AI.Prompts;

namespace DocSearch.UnitTests.AI;

/// <summary>Versioned prompt files (AGENTS.md "AI code"): embedded, addressed by name and version.</summary>
public sealed class PromptLibraryTests
{
    private readonly PromptLibrary _prompts = new();

    [Fact]
    public void The_lab_chat_prompt_is_embedded_with_its_version()
    {
        var prompt = _prompts.Get("lab-chat");

        prompt.Id.ShouldBe("lab-chat.v1");
        prompt.Text.ShouldContain("language of the message");
        _prompts.GetById("lab-chat.v1").ShouldBe(prompt);
        _prompts.Names.ShouldContain("lab-chat");
    }

    [Theory]
    [InlineData("lab-chat.v99", "has no version 99")]
    [InlineData("nothing.v1", "is not embedded")]
    [InlineData("lab-chat", "is not a prompt id")]
    public void Unknown_prompts_and_versions_fail_with_a_clear_message(string id, string message)
    {
        Should.Throw<InvalidOperationException>(() => _prompts.GetById(id)).Message.ShouldContain(message);
    }

    [Fact]
    public void Render_replaces_placeholders_and_rejects_missing_or_unused_values()
    {
        var template = new PromptTemplate("answer", 1, "Book: {{book}}. Question: {{question}}");

        template.Render(new Dictionary<string, string> { ["book"] = "Oz", ["question"] = "Who?" }).ShouldBe("Book: Oz. Question: Who?");
        Should.Throw<InvalidOperationException>(() => template.Render(new Dictionary<string, string> { ["book"] = "Oz" }))
            .Message.ShouldContain("needs values for: question");
        Should.Throw<InvalidOperationException>(() => template.Render(new Dictionary<string, string> { ["book"] = "Oz", ["question"] = "?", ["extra"] = "!" }))
            .Message.ShouldContain("no placeholders for: extra");
    }
}
