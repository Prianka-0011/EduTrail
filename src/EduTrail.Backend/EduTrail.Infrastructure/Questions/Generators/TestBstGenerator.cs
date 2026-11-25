using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/testbst/server.py (identical to bst-traversal).
    public sealed class TestBstGenerator : IQuestionGenerator
    {
        public string Key => "testbst";
        public GeneratedVariant Generate(IRandomSource rng) => BstHelper.Build(rng);
    }
}
