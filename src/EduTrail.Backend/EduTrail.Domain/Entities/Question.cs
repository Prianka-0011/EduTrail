using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EduTrail.Domain.Interfaces;
namespace EduTrail.Domain.Entities
{
    public class Question : IAuditable
    {
        [Key]
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Topic { get; set; } = string.Empty;

        public string Slug { get; set; } = string.Empty;

        public List<string> Tags { get; set; } = new();

        public string QuestionHtml { get; set; } = string.Empty;
        public bool ShowCorrectAnswer { get; set; }

        public string ServerPy { get; set; } = string.Empty;
        public int? Week { get; set; }
        public int? Day { get; set; }
        public Guid ?CourseOfferingId { get; set; }
        [ForeignKey("CourseOfferingId")]
        public CourseOffering ?CourseOffering{ get; set; }
        // Audit fields
        public DateTimeOffset? CreatedDate { get; set; }
        public Guid? CreatedById { get; set; }
        public DateTimeOffset? UpdatedDate { get; set; }
        public Guid? UpdatedById { get; set; }
    }

}