using System.Text.Json.Nodes;

namespace EduTrail.Application.QuestionCatalog.Generation
{
    // One generated variant of a question: the display/params object (fed to the
    // template renderer) and the correct-answers object (stored for grading).
    public record GeneratedVariant(JsonObject Params, JsonObject CorrectAnswers);

    // Produces variants for a single question, keyed by slug (Question.GeneratorKey).
    // Ported from the question's former server.py generate(data) function.
    public interface IQuestionGenerator
    {
        string Key { get; }
        GeneratedVariant Generate(IRandomSource rng);
    }
}
