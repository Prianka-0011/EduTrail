using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators;
using Xunit;

namespace EduTrail.Tests;

public class SimpleGeneratorTests
{
    private static IRandomSource Rng(int seed) => new SeededRandomSource(seed);

    [Fact]
    public void Add_ResultIsDoubleOfX()
    {
        var v = new AddGenerator().Generate(Rng(1));
        int x = v.Params["x"]!.GetValue<int>();
        Assert.InRange(x, 1, 10);
        Assert.Equal(x * 2, v.CorrectAnswers["result"]!.GetValue<int>());
    }

    [Fact]
    public void DoubleANumber_ResultIsDoubleOfX()
    {
        var v = new DoubleANumberGenerator().Generate(Rng(1));
        int x = v.Params["x"]!.GetValue<int>();
        Assert.Equal(x * 2, v.CorrectAnswers["result"]!.GetValue<int>());
    }

    [Fact]
    public void FileReadWrite_ProvidesSolutionAndFiveTests()
    {
        var v = new FileReadWriteGenerator().Generate(Rng(2));
        var cases = v.CorrectAnswers["code"]!.AsArray();
        Assert.Equal(5, cases.Count);
        Assert.All(cases, c => { Assert.NotNull(c!["input"]); Assert.NotNull(c!["expected"]); });
        Assert.False(string.IsNullOrWhiteSpace(v.CorrectAnswers["solution"]!.GetValue<string>()));
        Assert.NotNull(v.Params["prompt"]);
        Assert.NotNull(v.Params["sample_input"]);
        Assert.NotNull(v.Params["starter_code"]);
    }

    [Fact]
    public void PrimeNumber_CorrectIsSevenAndPresentInFourOptions()
    {
        var v = new PrimeNumberGenerator().Generate(Rng(3));
        var opts = v.Params["opts"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        Assert.Equal("7", v.CorrectAnswers["ans"]!.GetValue<string>());
        Assert.Equal(4, opts.Count);
        Assert.Contains("7", opts);
    }

    [Fact]
    public void MultipleChoice_HasFourOptionsIncludingCorrectPrime()
    {
        var primes = new[] { "2", "3", "5", "7", "11", "13", "17", "19", "23", "29" };
        var v = new MultipleChoiceGenerator().Generate(Rng(4));
        var opts = v.Params["opts"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        var ans = v.CorrectAnswers["ans"]!.GetValue<string>();
        Assert.Equal(4, opts.Count);
        Assert.Contains(ans, opts);
        Assert.Contains(ans, primes);
    }

    public static IEnumerable<object[]> OrderBlockGenerators()
    {
        yield return new object[] { new OrderBlockGenerator() };
        yield return new object[] { new OrderBlocksGenerator() };
        yield return new object[] { new OrderingBlocksV2Generator() };
    }

    [Theory]
    [MemberData(nameof(OrderBlockGenerators))]
    public void OrderBlocks_ResultIsCanonicalAndOptionsArePermutation(IQuestionGenerator gen)
    {
        var v = gen.Generate(Rng(5));
        var result = v.CorrectAnswers["result"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        var opts = v.Params["opts"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();

        Assert.Equal(7, result.Count);
        Assert.Equal("Set low = 0, high = len(arr) - 1", result[0]);
        Assert.Equal("Return -1", result[^1]);
        Assert.Equal(result.OrderBy(s => s), opts.OrderBy(s => s));
    }
}
