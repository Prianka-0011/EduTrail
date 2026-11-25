using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/bubble-sort-sequence/server.py.
    public sealed class BubbleSortSequenceGenerator : IQuestionGenerator
    {
        private static readonly string[] Blocks =
        {
            "def bubble_sort(arr):",
            "    n = len(arr)",
            "    for i in range(n):",
            "        for j in range(n - i - 1):",
            "            if arr[j] > arr[j + 1]:",
            "                arr[j], arr[j + 1] = arr[j + 1], arr[j]",
            "    return arr",
        };

        public string Key => "bubble-sort-sequence";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var shuffled = Blocks.ToList();
            rng.Shuffle(shuffled);

            var @params = new JsonObject
            {
                ["options"] = new JsonArray(shuffled.Select(s => (JsonNode)s!).ToArray())
            };
            var correct = new JsonObject
            {
                ["sequence"] = new JsonArray(Blocks.Select(s => (JsonNode)s!).ToArray())
            };
            return new GeneratedVariant(@params, correct);
        }
    }
}
