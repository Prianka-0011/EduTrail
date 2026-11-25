using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/double-a-number/server.py.
    public sealed class DoubleANumberGenerator : IQuestionGenerator
    {
        public string Key => "double-a-number";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            int x = rng.NextInt(1, 10);
            return new GeneratedVariant(
                new JsonObject { ["x"] = x },
                new JsonObject { ["result"] = x * 2 });
        }
    }
}
