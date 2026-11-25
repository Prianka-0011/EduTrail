using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/add/server.py (double of a number).
    public sealed class AddGenerator : IQuestionGenerator
    {
        public string Key => "add";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            int x = rng.NextInt(1, 10);
            return new GeneratedVariant(
                new JsonObject { ["x"] = x },
                new JsonObject { ["result"] = x * 2 });
        }
    }
}
