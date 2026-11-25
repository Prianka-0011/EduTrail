using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/modular-arithmetic/server.py.
    // (a * b) mod m, with a,b in [5,15] and m a small prime.
    public sealed class ModularArithmeticGenerator : IQuestionGenerator
    {
        private static readonly int[] Primes = { 3, 5, 7, 11, 13 };

        public string Key => "modular-arithmetic";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            int a = rng.NextInt(5, 15);
            int b = rng.NextInt(5, 15);
            int m = rng.Choice(Primes);

            var @params = new JsonObject { ["a"] = a, ["b"] = b, ["m"] = m };
            var correctAnswers = new JsonObject { ["result"] = (a * b) % m };

            return new GeneratedVariant(@params, correctAnswers);
        }
    }
}
