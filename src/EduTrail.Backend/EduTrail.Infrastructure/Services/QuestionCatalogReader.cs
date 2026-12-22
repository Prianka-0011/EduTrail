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
            Guid id,
            Guid courseOfferingId)
        {
            // var scourseOfferingId = courseOfferingId;
            // if (string.IsNullOrWhiteSpace(slug) ||
            //         !Regex.IsMatch(slug, "^[a-z0-9-]+$"))
            //         return null;

                var question = await _context.Questions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(q =>
                        q.CourseOfferingId == courseOfferingId &&
                        q.Id == id);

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
                CourseOfferingId = Guid.Parse("019fe520-c566-70f2-a4da-8754f8711033"),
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

        // public async Task<string?> CreateQuestionAsync(QuestionDraft draft)
        // {
        //     var questionsPath = ResolveQuestionsPath();
        //     if (questionsPath is null) return null;

        //     // Derive a filesystem-safe slug from the title; slugify only yields [a-z0-9-],
        //     // so the resulting path can't escape the questions directory.
        //     var baseSlug = Slugify(draft.Title);
        //     if (string.IsNullOrEmpty(baseSlug)) baseSlug = "question";

        //     var slug = baseSlug;
        //     var counter = 2;
        //     while (Directory.Exists(Path.Combine(questionsPath, slug)))
        //         slug = $"{baseSlug}-{counter++}";

        //     var dir = Path.Combine(questionsPath, slug);
        //     Directory.CreateDirectory(dir);

        //     var info = new
        //     {
        //         uuid = Guid.NewGuid().ToString(),
        //         title = draft.Title,
        //         topic = draft.Topic,
        //         tags = draft.Tags,
        //         type = "v3",
        //         showCorrectAnswer = true
        //     };

        //     var jsonOpts = new JsonSerializerOptions { WriteIndented = true };
        //     await File.WriteAllTextAsync(Path.Combine(dir, "info.json"), JsonSerializer.Serialize(info, jsonOpts));
        //     await File.WriteAllTextAsync(Path.Combine(dir, "question.html"), draft.QuestionHtml);
        //     await File.WriteAllTextAsync(Path.Combine(dir, "server.py"), draft.ServerPy);

        //     return slug;
        // }

        private static string Slugify(string title) =>
            Regex.Replace(title.ToLowerInvariant().Trim(), "[^a-z0-9]+", "-").Trim('-');

        public async Task<bool> SetScheduleAsync(string slug, int? week, int? day)
        {
            // Reject anything other than a simple slug before touching the filesystem.
            if (string.IsNullOrWhiteSpace(slug) || !Regex.IsMatch(slug, "^[a-z0-9-]+$"))
                return false;

            var questionsPath = ResolveQuestionsPath();
            if (questionsPath is null) return false;

            var infoPath = Path.Combine(questionsPath, slug, "info.json");
            if (!File.Exists(infoPath)) return false;

            System.Text.Json.Nodes.JsonObject obj;
            try
            {
                var json = await File.ReadAllTextAsync(infoPath);
                obj = System.Text.Json.Nodes.JsonNode.Parse(json) as System.Text.Json.Nodes.JsonObject
                      ?? new System.Text.Json.Nodes.JsonObject();
            }
            catch (JsonException)
            {
                return false;
            }

            // Set the value, or remove the key entirely when clearing (null => unassigned).
            if (week is null) obj.Remove("week"); else obj["week"] = week.Value;
            if (day is null) obj.Remove("day"); else obj["day"] = day.Value;

            var jsonOpts = new JsonSerializerOptions { WriteIndented = true };
            await File.WriteAllTextAsync(infoPath, obj.ToJsonString(jsonOpts));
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

        // Finds the questions directory. An absolute QuestionCatalog:QuestionsPath is used as-is;
        // a relative one (default "questions") is searched for by walking up from the app's
        // output directory and the current working directory, so it resolves whether the API is
        // launched from the repo root or elsewhere.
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
