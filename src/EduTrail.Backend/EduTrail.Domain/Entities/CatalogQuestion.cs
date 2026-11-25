using System.ComponentModel.DataAnnotations;
using EduTrail.Domain.Interfaces;

namespace EduTrail.Domain.Entities
{
    // A PrairieLearn-style catalog question, stored in the database. Replaces the former
    // on-disk folder (info.json / question.html / server.py): the Handlebars template and
    // metadata live here; variant generation is a compiled IQuestionGenerator keyed by
    // GeneratorKey (defaults to Slug). Named CatalogQuestion to avoid colliding with the
    // existing authoring Question entity.
    public class CatalogQuestion : IAuditable
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        [MaxLength(200)]
        public string Slug { get; set; } = string.Empty;

        public Guid Uuid { get; set; }

        [MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Topic { get; set; } = string.Empty;

        // JSON array of tag strings, e.g. ["cpp","io"].
        public string Tags { get; set; } = "[]";

        // Optional Week -> Day scheduling (null = unscheduled).
        public int? Week { get; set; }
        public int? Day { get; set; }

        public bool ShowCorrectAnswer { get; set; } = true;

        // Handlebars template (mapped to a text column — no length limit).
        public string Template { get; set; } = string.Empty;

        [MaxLength(200)]
        public string GeneratorKey { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        // Audit fields (set by AuditInterceptor).
        public DateTimeOffset? CreatedDate { get; set; }
        public Guid? CreatedById { get; set; }
        public DateTimeOffset? UpdatedDate { get; set; }
        public Guid? UpdatedById { get; set; }
    }
}
