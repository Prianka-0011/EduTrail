using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/uptree-path-compression/server.py.
    // Same as unionv5 but also exposes max_node for the prompt text.
    public sealed class UptreePathCompressionGenerator : IQuestionGenerator
    {
        public string Key => "uptree-path-compression";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var (parent, operations) = UpTreeHelper.Build(rng);
            var @params = new JsonObject
            {
                ["operations"] = operations,
                ["max_node"] = UpTreeHelper.N - 1
            };
            var correct = new JsonObject();
            for (int i = 0; i < parent.Length; i++) correct[$"p{i}"] = parent[i];
            return new GeneratedVariant(@params, correct);
        }
    }
}
