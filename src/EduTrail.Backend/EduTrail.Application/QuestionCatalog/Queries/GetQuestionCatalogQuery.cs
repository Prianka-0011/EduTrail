using MediatR;

namespace EduTrail.Application.QuestionCatalog
{
    // Returns the list of questions discovered on disk. Read-only; no database involved.
    public class GetQuestionCatalogQuery : IRequest<QuestionCatalogParentDto>
    {
        public Guid CourseOfferingId { get; set; }
        public class Handler : IRequestHandler<GetQuestionCatalogQuery, QuestionCatalogParentDto>
        {
            private readonly IQuestionCatalogReader _reader;

            public Handler(IQuestionCatalogReader reader)
            {
                _reader = reader;
            }

            public Task<QuestionCatalogParentDto> Handle(GetQuestionCatalogQuery request, CancellationToken cancellationToken)
            {
                return _reader.GetCatalogAsync(request.CourseOfferingId);
            }
        }
    }
}
