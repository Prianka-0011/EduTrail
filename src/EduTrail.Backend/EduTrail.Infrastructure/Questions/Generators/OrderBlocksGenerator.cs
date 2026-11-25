using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/order-blocks/server.py (identical to order-block).
    public sealed class OrderBlocksGenerator : IQuestionGenerator
    {
        public string Key => "order-blocks";
        public GeneratedVariant Generate(IRandomSource rng) => OrderBlocksHelper.BinarySearch(rng);
    }
}
