using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/prim-edge-select/server.py.
    public sealed class PrimEdgeSelectGenerator : IQuestionGenerator
    {
        public string Key => "prim-edge-select";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var (graph, mst) = PrimGraphHelper.Build(rng);

            var @params = new JsonObject
            {
                ["nodes"] = PrimGraphHelper.NodesArray(),
                ["edges"] = PrimGraphHelper.EdgesArray(graph)
            };
            var correct = new JsonObject
            {
                ["mst_edges"] = new JsonArray(mst.Select(e => (JsonNode)new JsonArray(e.U, e.V)).ToArray())
            };
            return new GeneratedVariant(@params, correct);
        }
    }
}
