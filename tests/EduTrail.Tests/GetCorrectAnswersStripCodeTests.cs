using System.Text.Json;
using EduTrail.Application.QuestionCatalog;
using Xunit;

namespace EduTrail.Tests;

// Code questions must never expose their grading test cases. GetCorrectAnswersQuery
// strips any pl-code-editor answers-name from the stored correct answers, using the
// question's template (now loaded from the DB).
public class GetCorrectAnswersStripCodeTests
{
    private sealed class FakeReader : IQuestionCatalogReader
    {
        public QuestionRecord? Record;
        public Task<List<QuestionCatalogItemDto>> GetCatalogAsync() => Task.FromResult(new List<QuestionCatalogItemDto>());
        public Task<QuestionRecord?> GetQuestionAsync(string slug) => Task.FromResult(Record);
    }

    private sealed class FakeStore : IQuestionInstanceStore
    {
        private readonly StoredQuestionInstance _instance;
        public FakeStore(StoredQuestionInstance instance) => _instance = instance;
        public StoredQuestionInstance Save(string slug, JsonElement @params, JsonElement correctAnswers) => _instance;
        public StoredQuestionInstance? Get(Guid id) => _instance;
    }

    [Fact]
    public async Task GetCorrectAnswers_RemovesCodeEditorAnswerNames()
    {
        var correct = JsonSerializer.Deserialize<JsonElement>("""{ "code": [{"input":"1","expected":"2"}], "height": 2 }""");
        var instance = new StoredQuestionInstance { Id = Guid.NewGuid(), Slug = "q", CorrectAnswers = correct };

        var reader = new FakeReader
        {
            Record = new QuestionRecord("q", Guid.NewGuid(), "Q", "T", new List<string>(), null, null, true,
                @"<pl-code-editor answers-name=""code"" language=""cpp""></pl-code-editor><pl-number-input answers-name=""height""></pl-number-input>",
                "q")
        };

        var handler = new GetCorrectAnswersQuery.Handler(new FakeStore(instance), reader);
        var result = await handler.Handle(new GetCorrectAnswersQuery { InstanceId = instance.Id }, default);

        Assert.True(result.HasValue);
        Assert.False(result!.Value.TryGetProperty("code", out _));          // hidden
        Assert.True(result!.Value.TryGetProperty("height", out _));          // kept
    }

    [Fact]
    public async Task GetCorrectAnswers_ReturnsNull_WhenShowCorrectAnswerIsFalse()
    {
        var correct = JsonSerializer.Deserialize<JsonElement>("""{ "height": 2 }""");
        var instance = new StoredQuestionInstance { Id = Guid.NewGuid(), Slug = "q", CorrectAnswers = correct };

        var reader = new FakeReader
        {
            Record = new QuestionRecord("q", Guid.NewGuid(), "Q", "T", new List<string>(), null, null,
                ShowCorrectAnswer: false,
                @"<pl-number-input answers-name=""height""></pl-number-input>", "q")
        };

        var handler = new GetCorrectAnswersQuery.Handler(new FakeStore(instance), reader);
        var result = await handler.Handle(new GetCorrectAnswersQuery { InstanceId = instance.Id }, default);

        Assert.False(result.HasValue); // fail closed: answers never revealed when disabled
    }
}
