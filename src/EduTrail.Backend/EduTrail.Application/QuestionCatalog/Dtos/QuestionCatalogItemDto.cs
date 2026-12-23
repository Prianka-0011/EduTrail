namespace EduTrail.Application.QuestionCatalog
{
    public class QuestionCatalogParentDto
    {
        public QuestionCatalogItemDto Details { get; set; } 
        public string CourseOfferingName { get; set; } = string.Empty;
        public List<QuestionCatalogItemDto> DetailList { get; set; } = new();
        
    }
    public class QuestionCatalogItemDto
    {
        public string Slug { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public Guid QuestionId { get; set; }
        public Guid CourseOfferingId { get; set; }
        public List<string> Tags { get; set; } = new();

        // Optional scheduling metadata, read from info.json. Used to group questions
        // into a Week -> Day -> Questions tree. Null means the question is unscheduled.
        public int? Week { get; set; }
        public int? Day { get; set; }
    }
}
