using System.Text.Json;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Infrastructure.Services;
using Xunit;

namespace EduTrail.Tests;

// The renderer must reproduce the old ParamSubstitution value contract:
//   - scalar string/number -> inserted as text
//   - array/object         -> compact JSON, with " escaped to &quot; inside attr="..."
// Templates are flat ({{params.<key>}}) — the only surface the old regex matched.
public class HandlebarsTemplateRendererTests
{
    private static JsonElement Params(string json) => JsonDocument.Parse(json).RootElement;

    private readonly IQuestionTemplateRenderer _renderer = new HandlebarsTemplateRenderer();

    [Fact]
    public void RendersScalarStringAsText()
    {
        var result = _renderer.Render("<p>{{params.prompt}}</p>", Params("""{ "prompt": "Add" }"""));
        Assert.Equal("<p>Add</p>", result);
    }

    [Fact]
    public void RendersNumberAsText()
    {
        var result = _renderer.Render("= {{params.m}}", Params("""{ "m": 5 }"""));
        Assert.Equal("= 5", result);
    }

    [Fact]
    public void RendersArrayAsQuotEscapedJson()
    {
        var result = _renderer.Render(
            @"<pl-multiple-choice options=""{{params.opts}}""></pl-multiple-choice>",
            Params("""{ "opts": ["2","4"] }"""));
        Assert.Equal(
            @"<pl-multiple-choice options=""[&quot;2&quot;,&quot;4&quot;]""></pl-multiple-choice>",
            result);
    }

    [Fact]
    public void RendersObjectAsJson()
    {
        var result = _renderer.Render(
            @"data=""{{params.cfg}}""",
            Params("""{ "cfg": { "a": 1 } }"""));
        Assert.Equal(@"data=""{&quot;a&quot;:1}""", result);
    }

    [Fact]
    public void MissingKeyRendersEmpty()
    {
        var result = _renderer.Render("x{{params.nope}}y", Params("""{ "prompt": "Add" }"""));
        Assert.Equal("xy", result);
    }
}
