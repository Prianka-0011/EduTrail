namespace EduTrail.Application.QuestionCatalog
{
    public interface IQuestionCatalogReader
    {
     
          Task<QuestionCatalogParentDto> GetCatalogAsync(Guid courseOfferingId);

         Task<QuestionFiles?> GetQuestionFilesAsync(
                Guid QuestionId,
                Guid CourseOfferingId);
    }
}
