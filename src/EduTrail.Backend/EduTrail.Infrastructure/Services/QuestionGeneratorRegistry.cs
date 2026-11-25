using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Services
{
    // Indexes all registered IQuestionGenerator implementations by their Key.
    public sealed class QuestionGeneratorRegistry : IQuestionGeneratorRegistry
    {
        private readonly Dictionary<string, IQuestionGenerator> _byKey;

        public QuestionGeneratorRegistry(IEnumerable<IQuestionGenerator> generators)
            => _byKey = generators.ToDictionary(g => g.Key, StringComparer.OrdinalIgnoreCase);

        public IQuestionGenerator? Resolve(string key)
            => key is not null && _byKey.TryGetValue(key, out var g) ? g : null;

        public IReadOnlyCollection<string> Keys => _byKey.Keys;
    }
}
