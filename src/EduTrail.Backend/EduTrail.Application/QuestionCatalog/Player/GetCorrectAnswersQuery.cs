using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using MediatR;

namespace EduTrail.Application.QuestionCatalog
{
    // Returns the stored correct answers for an instance (for "Show Correct Answer").
    // Code questions (pl-code-editor) are stripped: their "correct answers" are the
    // grading test cases, which must never be exposed to the student (grading oracle).
    public class GetCorrectAnswersQuery : IRequest<JsonElement?>
    {
        public Guid InstanceId { get; set; }

        public class Handler : IRequestHandler<GetCorrectAnswersQuery, JsonElement?>
        {
            private static readonly Regex CodeEditorName = new(
                @"<pl-code-editor\b[^>]*\banswers-name\s*=\s*""([^""]+)""",
                RegexOptions.Compiled | RegexOptions.IgnoreCase);

            private readonly IQuestionInstanceStore _store;
            private readonly IQuestionCatalogReader _reader;

            public Handler(IQuestionInstanceStore store, IQuestionCatalogReader reader)
            {
                _store = store;
                _reader = reader;
            }

            public async Task<JsonElement?> Handle(GetCorrectAnswersQuery request, CancellationToken cancellationToken)
            {
                var instance = _store.Get(request.InstanceId);
                if (instance is null) return null;

                var record = await _reader.GetQuestionAsync(instance.Slug);

                // Fail closed: never reveal answers for a question whose author disabled it.
                if (record is null || !record.ShowCorrectAnswer) return null;

                var codeNames = CodeEditorName.Matches(record.Template)
                    .Select(m => m.Groups[1].Value)
                    .ToHashSet();

                // Nothing to hide — return as-is.
                if (codeNames.Count == 0 || instance.CorrectAnswers.ValueKind != JsonValueKind.Object)
                    return instance.CorrectAnswers;

                var node = JsonNode.Parse(instance.CorrectAnswers.GetRawText())!.AsObject();
                foreach (var name in codeNames)
                    node.Remove(name);

                return JsonSerializer.Deserialize<JsonElement>(node.ToJsonString());
            }
        }
    }
}
