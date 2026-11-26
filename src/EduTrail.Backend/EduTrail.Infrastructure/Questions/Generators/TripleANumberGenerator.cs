using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Triple a number: random x in [1,10], answer is 3·x.
    public sealed class TripleANumberGenerator : IQuestionGenerator
    {
        public string Key => "triple-a-number";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            int x = rng.NextInt(1, 10);
            return new GeneratedVariant(
                new JsonObject { ["x"] = x },
                new JsonObject { ["result"] = x * 3 });
        }
    }
}
