namespace EduTrail.Application.QuestionCatalog
{
    // A new question's contents, as entered in the Add Question form. The Handlebars
    // template plus which registered generator produces its variants.
    public record QuestionDraft(
        string Title,
        string Topic,
        List<string> Tags,
        string Template,
        string GeneratorKey);

    // Creates, deletes, and schedules catalog questions in the database.
    public interface IQuestionCatalogWriter
    {
        // Returns the generated slug, or null on failure.
        Task<string?> CreateQuestionAsync(QuestionDraft draft);

        // Deletes a question row. Returns true if removed, false if the slug is
        // invalid or the question doesn't exist.
        Task<bool> DeleteQuestionAsync(string slug);

        // Sets (or clears, when null) the week/day scheduling fields on a question.
        // Returns true if written, false if the question doesn't exist.
        Task<bool> SetScheduleAsync(string slug, int? week, int? day);
    }
}
