using System.Text.Json;
using EduTrail.Application.QuestionCatalog;
using HandlebarsDotNet;

namespace EduTrail.Infrastructure.Services
{
    // Handlebars.Net implementation of IQuestionTemplateRenderer.
    //
    // Current question templates are flat — they only ever reference {{params.<key>}}
    // (the surface the old ParamSubstitution regex matched). So we flatten the top-level
    // params into a string map before rendering:
    //   - string/number/bool -> their textual value
    //   - array/object       -> compact JSON (e.g. ["2","4"])
    //   - null / missing     -> empty
    // Handlebars' default {{ }} HTML escaping then turns the JSON quotes into &quot;,
    // which is exactly what the frontend expects inside attr="...".
    public class HandlebarsTemplateRenderer : IQuestionTemplateRenderer
    {
        private readonly IHandlebars _handlebars = Handlebars.Create();

        public string Render(string template, JsonElement @params)
        {
            var context = new Dictionary<string, object?>
            {
                ["params"] = Flatten(@params)
            };

            var compiled = _handlebars.Compile(template);
            return compiled(context);
        }

        private static Dictionary<string, string> Flatten(JsonElement @params)
        {
            var map = new Dictionary<string, string>();
            if (@params.ValueKind != JsonValueKind.Object)
                return map;

            foreach (var prop in @params.EnumerateObject())
                map[prop.Name] = prop.Value.ValueKind switch
                {
                    JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                    JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False
                        => prop.Value.GetRawText(),
                    JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
                    // Array / Object -> compact JSON; default {{ }} escaping handles quotes.
                    _ => JsonSerializer.Serialize(prop.Value)
                };

            return map;
        }
    }
}
