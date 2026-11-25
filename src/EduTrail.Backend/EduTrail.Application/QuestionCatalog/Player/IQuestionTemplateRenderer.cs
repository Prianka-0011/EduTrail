using System.Text.Json;

namespace EduTrail.Application.QuestionCatalog
{
    // Renders a question's Handlebars template against the generated variant params.
    // Replaces the old regex-based ParamSubstitution. Must preserve its value contract:
    // scalars render as text; arrays/objects render as compact JSON; inside attr="..."
    // the JSON quotes become &quot; (supplied by default HTML escaping).
    public interface IQuestionTemplateRenderer
    {
        string Render(string template, JsonElement @params);
    }
}
