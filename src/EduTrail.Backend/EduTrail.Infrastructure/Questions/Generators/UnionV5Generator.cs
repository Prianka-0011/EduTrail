using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/unionv5/server.py.
    public sealed class UnionV5Generator : IQuestionGenerator
    {
        public string Key => "unionv5";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var (parent, operations) = UpTreeHelper.Build(rng);
            var @params = new JsonObject { ["operations"] = operations };
            var correct = new JsonObject();
            for (int i = 0; i < parent.Length; i++) correct[$"p{i}"] = parent[i];
            return new GeneratedVariant(@params, correct);
        }
    }
}
