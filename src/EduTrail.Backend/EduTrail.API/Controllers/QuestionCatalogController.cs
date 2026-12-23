using System.Text.Json;
using EduTrail.Application.QuestionCatalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MediatR;

namespace EduTrail.API.Controllers
{
    // Read-only catalog of PrairieLearn-style questions discovered on disk.
    // GET api/QuestionCatalog
    [Route("api/[controller]")]
    [ApiController]
    public class QuestionCatalogController : BaseController
    {
        public QuestionCatalogController(IMediator mediator) : base(mediator) { }

        [Authorize]
        [HttpGet]
       public async Task<ActionResult<QuestionCatalogParentDto>> GetCatalog(Guid courseOfferingId)
        {
            if (courseOfferingId == Guid.Empty)
                return BadRequest("CourseOfferingId is required.");

            var result = await _mediator.Send(new GetQuestionCatalogQuery
            {
                CourseOfferingId = courseOfferingId
            });

            return Ok(result);
        }
        [Authorize]
        [HttpPost("{id:guid}/instances")]
        public async Task<ActionResult<QuestionInstanceDto>> CreateInstance(
            [FromRoute] Guid id,
            [FromQuery] Guid courseOfferingId)
        {
            var result = await _mediator.Send(
                new CreateQuestionInstanceCommand
                {
                    Id = id,
                    CourseOfferingId = courseOfferingId
                });

            if (result is null)
            {
                return NotFound($"Question '{id}' not found.");
            }

            return Ok(result);
        }

        
        [Authorize]
        [EnableRateLimiting("code-exec")]
        [HttpPost("questions/{questionId:guid}/instances/{instanceId:guid}/submit")]
        public async Task<ActionResult<SubmissionResultDto>> Submit(
            Guid questionId,
            Guid instanceId,
            [FromQuery] Guid courseOfferingId,
            [FromBody] JsonElement body)
        {
            var answers = body.TryGetProperty("answers", out var a) ? a : body;

            var result = await _mediator.Send(new SubmitAnswerCommand
            {
                QuestionId = questionId,
                InstanceId = instanceId,
                CourseOfferingId = courseOfferingId,
                Answers = answers
            });

            return result is null
                ? NotFound("Question instance not found.")
                : Ok(result);
        }                             

        [Authorize]
        [EnableRateLimiting("code-exec")]
        [HttpPost("run-code")]
        public async Task<ActionResult<RunCodeResult>> RunCode([FromBody] RunCodeCommand command)
        {
            try
            {
                return Ok(await _mediator.Send(command));
            }
            catch (CodeRunLimitExceededException ex)
            {
                return StatusCode(429, ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(502, "Code runner unavailable: " + ex.Message);
            }
        }

        // Create a new file-based question (Add Question). Instructor-only; the role
        // check is enforced in the handler since roles aren't carried in the JWT.
        [Authorize]
        [HttpPost]
        public async Task<ActionResult> Create([FromBody] CreateCatalogQuestionCommand command)
        {
            var result = await _mediator.Send(command);
            if (result.Forbidden) return Forbid();
            if (result.Error is not null) return BadRequest(result.Error);
            return Ok(new { slug = result.Slug });
        }

        // Delete a file-based question (Browse page). Instructor-only; enforced in the handler.
        [Authorize]
        [HttpDelete("{slug}")]
        public async Task<ActionResult> Delete(string slug)
        {
            var outcome = await _mediator.Send(new DeleteCatalogQuestionCommand { Slug = slug });
            return outcome switch
            {
                DeleteCatalogQuestionOutcome.Deleted => NoContent(),
                DeleteCatalogQuestionOutcome.Forbidden => Forbid(),
                _ => NotFound($"Question '{slug}' not found.")
            };
        }

        [Authorize]
        [HttpPut("{id:guid}/schedule")]
        public async Task<ActionResult> SetSchedule(
            [FromRoute] Guid id,
            [FromQuery] Guid courseOfferingId,
           
            [FromBody] SetQuestionScheduleCommand command)
        {
            command.QuestionId = id;
            command.CourseOfferingId = courseOfferingId;
            

            var outcome = await _mediator.Send(command);

            return outcome switch
            {
                SetQuestionScheduleOutcome.Updated => NoContent(),
                SetQuestionScheduleOutcome.Forbidden => Forbid(),
                SetQuestionScheduleOutcome.Invalid =>
                    BadRequest("Week and day must be 1 or greater, or null to clear."),
                _ => NotFound("Question not found.")
            };
        }

        // Return the correct answers for an instance ("Show Correct Answer").
        [Authorize]
        [HttpGet("instances/{id:guid}/correct")]
        public async Task<ActionResult<JsonElement>> GetCorrect(Guid id)
        {
            var result = await _mediator.Send(new GetCorrectAnswersQuery { InstanceId = id });
            return result is null ? NotFound("Instance not found.") : Ok(result.Value);
        }
    }
}
