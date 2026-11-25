using System.Text.Json;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Domain.Entities;
using EduTrail.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduTrail.Infrastructure.Services
{
    public record SeedSummary(int Created, int AlreadyPresent, List<string> SkippedNoGenerator);

    // One-time import of the legacy questions/<slug>/ folders into CatalogQuestions.
    // Idempotent by slug; a folder is only imported when a generator with Key == slug
    // is registered (otherwise it could never produce a variant).
    public class QuestionSeeder
    {
        private readonly AppDbContext _db;
        private readonly IQuestionGeneratorRegistry _registry;

        public QuestionSeeder(AppDbContext db, IQuestionGeneratorRegistry registry)
        {
            _db = db;
            _registry = registry;
        }

        public async Task<SeedSummary> SeedAsync(string questionsPath)
        {
            int created = 0, present = 0;
            var skipped = new List<string>();

            if (string.IsNullOrWhiteSpace(questionsPath) || !Directory.Exists(questionsPath))
                return new SeedSummary(0, 0, skipped);

            foreach (var dir in Directory.GetDirectories(questionsPath))
            {
                var slug = Path.GetFileName(dir);
                var infoPath = Path.Combine(dir, "info.json");
                var htmlPath = Path.Combine(dir, "question.html");
                if (!File.Exists(infoPath) || !File.Exists(htmlPath)) continue;

                if (_registry.Resolve(slug) is null)
                {
                    skipped.Add(slug);
                    continue;
                }

                if (await _db.CatalogQuestions.AnyAsync(q => q.Slug == slug))
                {
                    present++;
                    continue;
                }

                Info info;
                try { info = ParseInfo(await File.ReadAllTextAsync(infoPath)); }
                catch (JsonException) { skipped.Add(slug); continue; }

                _db.CatalogQuestions.Add(new CatalogQuestion
                {
                    Id = Guid.NewGuid(),
                    Slug = slug,
                    Uuid = info.Uuid ?? Guid.NewGuid(),
                    Title = string.IsNullOrWhiteSpace(info.Title) ? slug : info.Title!,
                    Topic = info.Topic ?? string.Empty,
                    Tags = JsonSerializer.Serialize(info.Tags ?? new List<string>()),
                    Week = info.Week,
                    Day = info.Day,
                    ShowCorrectAnswer = info.ShowCorrectAnswer ?? true,
                    Template = await File.ReadAllTextAsync(htmlPath),
                    GeneratorKey = slug,
                    IsActive = true
                });
                created++;
            }

            if (created > 0) await _db.SaveChangesAsync();
            return new SeedSummary(created, present, skipped);
        }

        // Locates the questions directory: an absolute configured path is used as-is;
        // a relative one is searched for by walking up from the app base dir and cwd.
        public static string? ResolvePath(string? configured)
        {
            if (string.IsNullOrWhiteSpace(configured)) configured = "questions";
            if (Path.IsPathRooted(configured))
                return Directory.Exists(configured) ? configured : null;

            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var d = new DirectoryInfo(start);
                while (d is not null)
                {
                    var candidate = Path.Combine(d.FullName, configured);
                    if (Directory.Exists(candidate)) return candidate;
                    d = d.Parent;
                }
            }
            return null;
        }

        private static Info ParseInfo(string json)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string? GetStr(string k) => root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            int? GetInt(string k) => root.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : null;

            var tags = new List<string>();
            if (root.TryGetProperty("tags", out var t) && t.ValueKind == JsonValueKind.Array)
                tags = t.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();

            Guid? uuid = Guid.TryParse(GetStr("uuid"), out var g) ? g : null;
            bool? show = root.TryGetProperty("showCorrectAnswer", out var s) && (s.ValueKind == JsonValueKind.True || s.ValueKind == JsonValueKind.False)
                ? s.GetBoolean() : null;

            return new Info(uuid, GetStr("title"), GetStr("topic"), tags, GetInt("week"), GetInt("day"), show);
        }

        private record Info(Guid? Uuid, string? Title, string? Topic, List<string>? Tags, int? Week, int? Day, bool? ShowCorrectAnswer);
    }
}
