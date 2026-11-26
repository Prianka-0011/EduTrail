using EduTrail.Application.QuestionCatalog;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators;
using EduTrail.Infrastructure.Services;
using Xunit;

namespace EduTrail.Tests;

public class GetGeneratorsQueryTests
{
    [Fact]
    public async Task ReturnsRegisteredKeysSortedWithDescriptions()
    {
        var registry = new QuestionGeneratorRegistry(new IQuestionGenerator[]
        {
            new SumTwoNumbersGenerator(),
            new ModularArithmeticGenerator()
        });

        var handler = new GetGeneratorsQuery.Handler(registry);
        var result = await handler.Handle(new GetGeneratorsQuery(), default);

        Assert.Equal(2, result.Count);
        Assert.Equal("modular-arithmetic", result[0].Key); // sorted
        Assert.Equal("sum-two-numbers", result[1].Key);
        Assert.All(result, g => Assert.False(string.IsNullOrWhiteSpace(g.Description)));
    }
}
