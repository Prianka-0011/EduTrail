using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Application.Shared;
using EduTrail.Infrastructure.Data;
using EduTrail.Infrastructure.Questions.Generators;
using EduTrail.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EduTrail.Tests;

public class QuestionSeederTests
{
    private sealed class FakeCurrentUser : ICurrentUserService
    {
        public Guid GetUserId() => Guid.Empty;
    }

    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"seed-{Guid.NewGuid()}")
                .Options,
            new AuditInterceptor(new FakeCurrentUser()));

    private static string MakeQuestionsDir(params string[] slugs)
    {
        var root = Path.Combine(Path.GetTempPath(), "edutrail-seed-" + Guid.NewGuid().ToString("N"));
        foreach (var slug in slugs)
        {
            var dir = Directory.CreateDirectory(Path.Combine(root, slug)).FullName;
            File.WriteAllText(Path.Combine(dir, "info.json"),
                $$"""{ "uuid": "{{Guid.NewGuid()}}", "title": "{{slug}} title", "topic": "T", "tags": ["x"], "week": 1, "day": 1, "showCorrectAnswer": true }""");
            File.WriteAllText(Path.Combine(dir, "question.html"), $"<p>{slug} template</p>");
        }
        return root;
    }

    [Fact]
    public async Task Seeder_SkipsSlugsWithoutGenerator()
    {
        var root = MakeQuestionsDir("sum-two-numbers", "ghost-question");
        try
        {
            using var db = NewDb();
            var registry = new QuestionGeneratorRegistry(new IQuestionGenerator[] { new SumTwoNumbersGenerator() });
            var seeder = new QuestionSeeder(db, registry);

            var summary = await seeder.SeedAsync(root);

            Assert.Equal(1, summary.Created);
            Assert.Contains("ghost-question", summary.SkippedNoGenerator);
            Assert.True(await db.CatalogQuestions.AnyAsync(q => q.Slug == "sum-two-numbers"));
            Assert.False(await db.CatalogQuestions.AnyAsync(q => q.Slug == "ghost-question"));

            var seeded = await db.CatalogQuestions.FirstAsync(q => q.Slug == "sum-two-numbers");
            Assert.Equal("<p>sum-two-numbers template</p>", seeded.Template);
            Assert.Equal("sum-two-numbers title", seeded.Title);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Seeder_IsIdempotentBySlug()
    {
        var root = MakeQuestionsDir("sum-two-numbers");
        try
        {
            using var db = NewDb();
            var registry = new QuestionGeneratorRegistry(new IQuestionGenerator[] { new SumTwoNumbersGenerator() });
            var seeder = new QuestionSeeder(db, registry);

            await seeder.SeedAsync(root);
            var second = await seeder.SeedAsync(root);

            Assert.Equal(0, second.Created);
            Assert.Equal(1, await db.CatalogQuestions.CountAsync(q => q.Slug == "sum-two-numbers"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
