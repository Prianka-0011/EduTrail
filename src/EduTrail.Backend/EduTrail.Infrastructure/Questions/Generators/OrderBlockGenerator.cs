using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/order-block/server.py (binary-search step ordering).
    public sealed class OrderBlockGenerator : IQuestionGenerator
    {
        public string Key => "order-block";
        public GeneratedVariant Generate(IRandomSource rng) => OrderBlocksHelper.BinarySearch(rng);
    }
}
