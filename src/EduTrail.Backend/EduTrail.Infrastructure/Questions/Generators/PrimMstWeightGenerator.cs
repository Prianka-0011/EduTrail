using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/prim-mst-weight/server.py.
    public sealed class PrimMstWeightGenerator : IQuestionGenerator
    {
        public string Key => "prim-mst-weight";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var (graph, mst) = PrimGraphHelper.Build(rng);
            int mstWeight = mst.Sum(e => e.W);

            var distractors = new[]
            {
                mstWeight + rng.NextInt(1, 3),
                mstWeight - rng.NextInt(1, 3),
                mstWeight + rng.NextInt(4, 7)
            };
            var choices = new List<string> { mstWeight.ToString() };
            choices.AddRange(distractors.Select(d => d.ToString()));
            rng.Shuffle(choices);

            var @params = new JsonObject
            {
                ["nodes"] = PrimGraphHelper.NodesArray(),
                ["edges"] = PrimGraphHelper.EdgesArray(graph),
                ["choices"] = new JsonArray(choices.Select(s => (JsonNode)s!).ToArray())
            };
            var correct = new JsonObject { ["mst_weight"] = mstWeight.ToString() };
            return new GeneratedVariant(@params, correct);
        }
    }
}
