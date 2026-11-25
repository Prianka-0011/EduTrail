using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/bst-traversal/server.py.
    public sealed class BstTraversalGenerator : IQuestionGenerator
    {
        public string Key => "bst-traversal";
        public GeneratedVariant Generate(IRandomSource rng) => BstHelper.Build(rng);
    }
}
