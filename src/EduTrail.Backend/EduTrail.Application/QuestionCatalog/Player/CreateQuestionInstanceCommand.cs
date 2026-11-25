using System.Text.Json;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Application.Shared;
using MediatR;

namespace EduTrail.Application.QuestionCatalog
{
    // Generates a new instance of a question: loads the DB record, runs its compiled
    // generator, stores the correct answers server-side, and returns the rendered HTML.
    public class CreateQuestionInstanceCommand : IRequest<QuestionInstanceDto?>
    {
        public string Slug { get; set; } = string.Empty;

        public class Handler : IRequestHandler<CreateQuestionInstanceCommand, QuestionInstanceDto?>
        {
            private readonly IQuestionCatalogReader _reader;
            private readonly IQuestionGeneratorRegistry _generators;
            private readonly IQuestionTemplateRenderer _renderer;
            private readonly IQuestionInstanceStore _store;
            private readonly IQuestionScoreStore _scores;
            private readonly ICurrentUserService _currentUser;

            public Handler(
                IQuestionCatalogReader reader,
                IQuestionGeneratorRegistry generators,
                IQuestionTemplateRenderer renderer,
                IQuestionInstanceStore store,
                IQuestionScoreStore scores,
                ICurrentUserService currentUser)
            {
                _reader = reader;
                _generators = generators;
                _renderer = renderer;
                _store = store;
                _scores = scores;
                _currentUser = currentUser;
            }

            public async Task<QuestionInstanceDto?> Handle(CreateQuestionInstanceCommand request, CancellationToken cancellationToken)
            {
                var record = await _reader.GetQuestionAsync(request.Slug);
                if (record is null) return null;

                var generator = _generators.Resolve(record.GeneratorKey);
                if (generator is null) return null;

                var variant = generator.Generate(new SeededRandomSource());
                var @params = JsonSerializer.SerializeToElement(variant.Params);
                var correctAnswers = JsonSerializer.SerializeToElement(variant.CorrectAnswers);

                var instance = _store.Save(request.Slug, @params, correctAnswers);
                var renderedHtml = _renderer.Render(record.Template, @params);

                // Surface the user's previous best for this question so the player can show it.
                var bestScore = await _scores.GetBestScoreAsync(
                    _currentUser.GetUserId(), request.Slug, cancellationToken);

                return new QuestionInstanceDto(instance.Id, renderedHtml, @params, record.ShowCorrectAnswer, bestScore);
            }
        }
    }
}
