using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators.Helpers;

namespace EduTrail.Infrastructure.Questions.Generators
{
    // Ported from questions/prim-edge-order/server.py.
    public sealed class PrimEdgeOrderGenerator : IQuestionGenerator
    {
        public string Key => "prim-edge-order";

        public GeneratedVariant Generate(IRandomSource rng)
        {
            var (graph, mst) = PrimGraphHelper.Build(rng);

            var mstOrder = mst.Select(e => $"{e.U}-{e.V} ({e.W})").ToList();
            var shuffled = new List<string>(mstOrder);
            rng.Shuffle(shuffled);

            var @params = new JsonObject
            {
                ["nodes"] = PrimGraphHelper.NodesArray(),
                ["edges"] = PrimGraphHelper.EdgesArray(graph),
                ["edge_opts"] = new JsonArray(shuffled.Select(s => (JsonNode)s!).ToArray())
            };
            var correct = new JsonObject
            {
                ["mst_order"] = new JsonArray(mstOrder.Select(s => (JsonNode)s!).ToArray())
            };
            return new GeneratedVariant(@params, correct);
        }
    }
}
