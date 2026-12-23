using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Domain.Entities;
using EduTrail.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduTrail.Infrastructure.Services
{
    public class QuestionCatalogReader : IQuestionCatalogReader, IQuestionCatalogWriter
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public QuestionCatalogReader(IConfiguration configuration, AppDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        public async Task<QuestionCatalogParentDto> GetCatalogAsync(Guid courseOfferingId)
        {
            var courseOffereingName = await _context.CourseOfferings.Include(c=>c.Course).Include(c=>c.Term)
                .AsNoTracking()
                .Where(q => q.Id == courseOfferingId).FirstOrDefaultAsync();
            if (courseOffereingName == null)
            {
                throw new ArgumentNullException(nameof(courseOffereingName));
            }

            var items = await _context.Questions
                .AsNoTracking()
                .Where(q => q.CourseOfferingId == courseOfferingId)
                .Select(q => new QuestionCatalogItemDto
                {
                    QuestionId = q.Id,
                    CourseOfferingId = q.CourseOfferingId?? Guid.NewGuid(),
                    Slug = q.Slug,
                    Title = q.Title,
                    Topic = q.Topic,
                    Tags = q.Tags,
                    Week = q.Week,
                    Day = q.Day
                })
                .ToListAsync();

            var orderedItems = items
                .OrderBy(i => i.Title)
                .ToList();

            return new QuestionCatalogParentDto
            {
                CourseOfferingName = courseOffereingName.Course.CourseName+"-"+courseOffereingName.Term.Name+"("+courseOffereingName.Term.Year+")",
                DetailList = orderedItems
            };
        }

        public async Task<QuestionFiles?> GetQuestionFilesAsync(
            Guid questionId,
            Guid courseOfferingId)
        {
            
                var question = await _context.Questions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(q =>
                        q.CourseOfferingId == courseOfferingId &&
                        q.Id == questionId);

                if (question is null)
                    return null;

                return new QuestionFiles(
                    question.ServerPy,
                    question.QuestionHtml);
            }

        public async Task<string?> CreateQuestionAsync(QuestionDraft draft)
        {
            var baseSlug = Slugify(draft.Title);

            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = "question";

            var slug = baseSlug;
            var counter = 2;

            while (await _context.Questions.AnyAsync(
                q => q.CourseOfferingId == draft.CourseOfferingId &&
                    q.Slug == slug))
            {
                slug = $"{baseSlug}-{counter++}";
            }

            var question = new Question
            {
                Id = Guid.NewGuid(),
                // CourseOfferingId = draft.CourseOfferingId,
                CourseOfferingId = Guid.Parse("01a1a9f0-6cac-7f6b-9f29-cdc80e119491"),
                Title = draft.Title,
                Topic = draft.Topic,
                Slug = slug,
                Tags = draft.Tags,
                QuestionHtml = draft.QuestionHtml,
                ServerPy = draft.ServerPy,
                CreatedDate = DateTimeOffset.UtcNow
            };

            _context.Questions.Add(question);

            await _context.SaveChangesAsync();

            return question.Slug;
        }


        private static string Slugify(string title) =>
            Regex.Replace(title.ToLowerInvariant().Trim(), "[^a-z0-9]+", "-").Trim('-');

        public async Task<bool> SetScheduleAsync(
            Guid questionId,
            Guid courseOfferingId,
            int? week,
            int? day)
        {
            if (questionId == Guid.Empty || courseOfferingId == Guid.Empty)
                return false;

            var question = await _context.Questions
                .FirstOrDefaultAsync(q =>
                    q.Id == questionId &&
                    q.CourseOfferingId == courseOfferingId);

            if (question == null)
                return false;

            question.Week = week;
            question.Day = day;

            await _context.SaveChangesAsync();

            return true;
        }

        public bool DeleteQuestion(string slug)
        {
            // Reject anything other than a simple slug before touching the filesystem.
            if (string.IsNullOrWhiteSpace(slug) || !Regex.IsMatch(slug, "^[a-z0-9-]+$"))
                return false;

            var questionsPath = ResolveQuestionsPath();
            if (questionsPath is null) return false;

            var root = Path.GetFullPath(questionsPath);
            var dir = Path.GetFullPath(Path.Combine(root, slug));

            // Containment check: the resolved path must be strictly inside the questions root.
            var rootWithSep = root.EndsWith(Path.DirectorySeparatorChar) ? root : root + Path.DirectorySeparatorChar;
            if (!dir.StartsWith(rootWithSep, StringComparison.Ordinal))
                return false;

            if (!Directory.Exists(dir)) return false;

            Directory.Delete(dir, recursive: true);
            return true;
        }

        private string? ResolveQuestionsPath()
        {
            var configured = _configuration["QuestionCatalog:QuestionsPath"];
            if (string.IsNullOrWhiteSpace(configured)) configured = "questions";

            if (Path.IsPathRooted(configured))
                return Directory.Exists(configured) ? configured : null;

            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                while (dir is not null)
                {
                    var candidate = Path.Combine(dir.FullName, configured);
                    if (Directory.Exists(candidate)) return candidate;
                    dir = dir.Parent;
                }
            }

            return null;
        }

        // Shape of a question's info.json; only the fields the catalog needs.
        private sealed class InfoJson
        {
            public string? Title { get; set; }
            public string? Topic { get; set; }
            public List<string>? Tags { get; set; }
            public int? Week { get; set; }
            public int? Day { get; set; }
        }
    }
}
