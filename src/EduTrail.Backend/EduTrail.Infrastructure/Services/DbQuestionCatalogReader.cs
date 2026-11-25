using System.Text.Json;
using System.Text.RegularExpressions;
using EduTrail.Application.QuestionCatalog;
using EduTrail.Domain.Entities;
using EduTrail.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EduTrail.Infrastructure.Services
{
    // Database-backed catalog reader + writer. Replaces the file-scanning reader:
    // questions are rows in CatalogQuestions.
    public class DbQuestionCatalogReader : IQuestionCatalogReader, IQuestionCatalogWriter
    {
        private static readonly Regex SlugPattern = new("^[a-z0-9-]+$", RegexOptions.Compiled);

        private readonly AppDbContext _db;

        public DbQuestionCatalogReader(AppDbContext db) => _db = db;

        public async Task<List<QuestionCatalogItemDto>> GetCatalogAsync()
        {
            var rows = await _db.CatalogQuestions
                .AsNoTracking()
                .Where(q => q.IsActive)
                .ToListAsync();

            return rows
                .Select(q => new QuestionCatalogItemDto
                {
                    Slug = q.Slug,
                    Title = string.IsNullOrWhiteSpace(q.Title) ? q.Slug : q.Title,
                    Topic = q.Topic,
                    Tags = DeserializeTags(q.Tags),
                    Week = q.Week,
                    Day = q.Day
                })
                .OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public async Task<QuestionRecord?> GetQuestionAsync(string slug)
        {
            var row = await FindAsync(slug);
            if (row is null) return null;

            return new QuestionRecord(
                row.Slug,
                row.Uuid,
                row.Title,
                row.Topic,
                DeserializeTags(row.Tags),
                row.Week,
                row.Day,
                row.ShowCorrectAnswer,
                row.Template,
                string.IsNullOrWhiteSpace(row.GeneratorKey) ? row.Slug : row.GeneratorKey);
        }

        // Temporary shim so not-yet-migrated player consumers keep building.
        // ServerPy is always empty; only the template is used.
        public async Task<QuestionFiles?> GetQuestionFilesAsync(string slug)
        {
            var row = await FindAsync(slug);
            return row is null ? null : new QuestionFiles(string.Empty, row.Template);
        }

        public async Task<string?> CreateQuestionAsync(QuestionDraft draft)
        {
            var baseSlug = Slugify(draft.Title);
            if (string.IsNullOrEmpty(baseSlug)) baseSlug = "question";

            var slug = baseSlug;
            var counter = 2;
            while (await _db.CatalogQuestions.AnyAsync(q => q.Slug == slug))
                slug = $"{baseSlug}-{counter++}";

            _db.CatalogQuestions.Add(new CatalogQuestion
            {
                Id = Guid.NewGuid(),
                Slug = slug,
                Uuid = Guid.NewGuid(),
                Title = draft.Title,
                Topic = draft.Topic,
                Tags = JsonSerializer.Serialize(draft.Tags ?? new List<string>()),
                Template = draft.Template,
                GeneratorKey = draft.GeneratorKey,
                ShowCorrectAnswer = true,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            return slug;
        }

        public async Task<bool> DeleteQuestionAsync(string slug)
        {
            var row = await FindAsync(slug);
            if (row is null) return false;
            _db.CatalogQuestions.Remove(row);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SetScheduleAsync(string slug, int? week, int? day)
        {
            var row = await FindAsync(slug);
            if (row is null) return false;
            row.Week = week;
            row.Day = day;
            await _db.SaveChangesAsync();
            return true;
        }

        private Task<CatalogQuestion?> FindAsync(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug) || !SlugPattern.IsMatch(slug))
                return Task.FromResult<CatalogQuestion?>(null);
            return _db.CatalogQuestions.FirstOrDefaultAsync(q => q.Slug == slug);
        }

        private static List<string> DeserializeTags(string tags)
        {
            if (string.IsNullOrWhiteSpace(tags)) return new List<string>();
            try { return JsonSerializer.Deserialize<List<string>>(tags) ?? new List<string>(); }
            catch (JsonException) { return new List<string>(); }
        }

        private static string Slugify(string title) =>
            Regex.Replace(title.ToLowerInvariant().Trim(), "[^a-z0-9]+", "-").Trim('-');
    }
}
