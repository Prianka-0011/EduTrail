using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators.Helpers
{
    // Shared by order-block / order-blocks / ordering-blocks-v2 (identical generate()).
    public static class OrderBlocksHelper
    {
        private static readonly string[] BinarySearchSteps =
        {
            "Set low = 0, high = len(arr) - 1",
            "While low <= high:",
            "    mid = (low + high) // 2",
            "    If arr[mid] == target: return mid",
            "    If arr[mid] < target: low = mid + 1",
            "    Else: high = mid - 1",
            "Return -1"
        };

        public static GeneratedVariant BinarySearch(IRandomSource rng)
        {
            var shuffled = BinarySearchSteps.ToList();
            rng.Shuffle(shuffled);

            var @params = new JsonObject
            {
                ["opts"] = new JsonArray(shuffled.Select(s => (JsonNode)s!).ToArray())
            };
            var correct = new JsonObject
            {
                ["result"] = new JsonArray(BinarySearchSteps.Select(s => (JsonNode)s!).ToArray())
            };
            return new GeneratedVariant(@params, correct);
        }
    }
}
