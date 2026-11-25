using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/multiple-choice/server.py (pick a prime among non-primes).
    public sealed class MultipleChoiceGenerator : IQuestionGenerator
    {
        private static readonly int[] Primes = { 2, 3, 5, 7, 11, 13, 17, 19, 23, 29 };
        private static readonly int[] NonPrimes = { 4, 6, 8, 9, 10, 12, 14, 15, 16, 18, 20, 21, 22, 25 };

        public string Key => "multiple-choice";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            string correct = rng.Choice(Primes).ToString();
            var distractors = rng.Sample(NonPrimes, 3).Select(x => x.ToString());

            var options = new List<string> { correct };
            options.AddRange(distractors);
            rng.Shuffle(options);

            return new GeneratedVariant(
                new JsonObject { ["opts"] = new JsonArray(options.Select(s => (JsonNode)s!).ToArray()) },
                new JsonObject { ["ans"] = correct });
        }
    }
}
