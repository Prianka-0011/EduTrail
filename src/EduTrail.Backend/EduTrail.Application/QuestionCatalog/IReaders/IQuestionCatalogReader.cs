namespace EduTrail.Application.QuestionCatalog
{
    // Reads the on-disk question catalog (folders containing info.json / question.html / server.py).
    // Implemented in the Infrastructure layer so the Application layer stays free of file IO details.
    public interface IQuestionCatalogReader
    {
        Task<List<QuestionCatalogItemDto>> GetCatalogAsync();

        // Loads a single question (template + metadata + generator key) by slug,
        // or null if it doesn't exist. This is the DB-backed replacement for the old
        // file read.
        Task<QuestionRecord?> GetQuestionAsync(string slug);

        // TEMPORARY SHIM (removed in the player-wiring task): returns the question's
        // template as QuestionFiles so the not-yet-migrated player consumers keep
        // building. ServerPy is always empty — generation no longer uses it.
        Task<QuestionFiles?> GetQuestionFilesAsync(string slug);
    }
}
