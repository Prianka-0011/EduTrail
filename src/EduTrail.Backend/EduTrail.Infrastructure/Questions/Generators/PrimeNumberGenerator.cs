using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/prime-number/server.py (fixed correct answer "7").
    public sealed class PrimeNumberGenerator : IQuestionGenerator
    {
        public string Key => "prime-number";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var options = new List<string> { "7", "4", "6", "9" };
            rng.Shuffle(options);
            return new GeneratedVariant(
                new JsonObject { ["opts"] = new JsonArray(options.Select(s => (JsonNode)s!).ToArray()) },
                new JsonObject { ["ans"] = "7" });
        }
    }
}
