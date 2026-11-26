using EduTrail.Application.QuestionCatalog.Generation;
using MediatR;

namespace EduTrail.Application.QuestionCatalog
{
    // One selectable generator in the Add Question form.
    public record GeneratorInfoDto(string Key, string Description);

    // Lists the generators currently registered in the backend, so the Add Question
    // form can offer them as a dropdown instead of a free-text key.
    public class GetGeneratorsQuery : IRequest<List<GeneratorInfoDto>>
    {
        public class Handler : IRequestHandler<GetGeneratorsQuery, List<GeneratorInfoDto>>
        {
            private readonly IQuestionGeneratorRegistry _registry;

            public Handler(IQuestionGeneratorRegistry registry) => _registry = registry;

            public Task<List<GeneratorInfoDto>> Handle(GetGeneratorsQuery request, CancellationToken cancellationToken)
            {
                var list = _registry.Keys
                    .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
                    .Select(k => new GeneratorInfoDto(k, GeneratorDescriptions.For(k)))
                    .ToList();
                return Task.FromResult(list);
            }
        }
    }
}
