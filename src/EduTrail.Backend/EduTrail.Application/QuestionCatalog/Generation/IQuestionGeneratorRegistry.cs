namespace EduTrail.Application.QuestionCatalog.Generation
{
    // Resolves a question's generator by key (slug). Backed by all IQuestionGenerator
    // implementations registered in DI.
    public interface IQuestionGeneratorRegistry
    {
        IQuestionGenerator? Resolve(string key);
        IReadOnlyCollection<string> Keys { get; }
    }
}
