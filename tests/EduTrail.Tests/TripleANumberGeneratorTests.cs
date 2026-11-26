using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators;
using Xunit;

namespace EduTrail.Tests;

public class TripleANumberGeneratorTests
{
    [Fact]
    public void ResultIsTripleOfX()
    {
        var v = new TripleANumberGenerator().Generate(new SeededRandomSource(1));
        int x = v.Params["x"]!.GetValue<int>();
        Assert.InRange(x, 1, 10);
        Assert.Equal(x * 3, v.CorrectAnswers["result"]!.GetValue<int>());
    }

    [Fact]
    public void KeyIsTripleANumber()
    {
        Assert.Equal("triple-a-number", new TripleANumberGenerator().Key);
    }
}
