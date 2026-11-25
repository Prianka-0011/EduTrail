namespace EduTrail.Application.QuestionCatalog
{
    // A single catalog question loaded from the database: everything the player needs
    // to generate a variant (GeneratorKey) and render it (Template), plus metadata.
    public record QuestionRecord(
        string Slug,
        Guid Uuid,
        string Title,
        string Topic,
        List<string> Tags,
        int? Week,
        int? Day,
        bool ShowCorrectAnswer,
        string Template,
        string GeneratorKey);
}
