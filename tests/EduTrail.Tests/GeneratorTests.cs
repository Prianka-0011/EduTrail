using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Services;
using EduTrail.Infrastructure.Questions.Generators;
using Xunit;

namespace EduTrail.Tests;

public class GeneratorTests
{
    private static IQuestionGeneratorRegistry BuildRegistry() =>
        new QuestionGeneratorRegistry(new IQuestionGenerator[]
        {
            new SumTwoNumbersGenerator(),
            new ModularArithmeticGenerator()
        });

    [Fact]
    public void RegistryResolvesByKey()
    {
        var registry = BuildRegistry();
        Assert.NotNull(registry.Resolve("sum-two-numbers"));
        Assert.Null(registry.Resolve("nope"));
    }

    [Fact]
    public void SumTwoNumbers_ProducesFiveCodeTestCases()
    {
        var variant = new SumTwoNumbersGenerator().Generate(new SeededRandomSource(1));

        var cases = variant.CorrectAnswers["code"]!.AsArray();
        Assert.Equal(5, cases.Count);
        Assert.All(cases, c =>
        {
            Assert.NotNull(c!["input"]);
            Assert.NotNull(c!["expected"]);
        });

        Assert.NotNull(variant.Params["prompt"]);
        Assert.NotNull(variant.Params["sample_input"]);
        Assert.NotNull(variant.Params["starter_code"]);
    }

    [Fact]
    public void ModularArithmetic_ResultEqualsFormula()
    {
        var variant = new ModularArithmeticGenerator().Generate(new SeededRandomSource(2));

        int a = variant.Params["a"]!.GetValue<int>();
        int b = variant.Params["b"]!.GetValue<int>();
        int m = variant.Params["m"]!.GetValue<int>();
        int result = variant.CorrectAnswers["result"]!.GetValue<int>();

        Assert.Equal((a * b) % m, result);
    }
}
