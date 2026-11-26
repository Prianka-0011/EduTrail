using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/merge-sort/server.py.
    // n*log2(n) for n a power of two so the answer is a whole number.
    public sealed class MergeSortGenerator : IQuestionGenerator
    {
        private static readonly int[] Sizes = { 2, 4, 8, 16, 32 };

        public string Key => "merge-sort";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            int x = rng.Choice(Sizes);
            // x is a power of two; round to avoid any floating-point truncation of log2.
            int log2 = (int)Math.Round(Math.Log2(x));
            var @params = new JsonObject { ["x"] = x };
            var correct = new JsonObject { ["result"] = x * log2 };
            return new GeneratedVariant(@params, correct);
        }
    }
}
