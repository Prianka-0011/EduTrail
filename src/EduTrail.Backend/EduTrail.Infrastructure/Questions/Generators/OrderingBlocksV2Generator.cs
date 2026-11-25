using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/ordering-blocks-v2/server.py (identical to order-block).
    public sealed class OrderingBlocksV2Generator : IQuestionGenerator
    {
        public string Key => "ordering-blocks-v2";
        public GeneratedVariant Generate(IRandomSource rng) => OrderBlocksHelper.BinarySearch(rng);
    }
}
