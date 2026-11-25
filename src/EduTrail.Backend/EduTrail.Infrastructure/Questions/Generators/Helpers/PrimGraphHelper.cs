using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators.Helpers
{
    // Shared by prim-edge-select / prim-edge-order / prim-mst-weight.
    // Ported from their identical _random_connected_graph() + _prims().
    public static class PrimGraphHelper
    {
        public static readonly string[] Nodes = { "A", "B", "C", "D", "E" };

        public record Edge(string U, string V, int W);

        public static (List<Edge> Graph, List<Edge> Mst) Build(IRandomSource rng)
        {
            var allPairs = new List<(string u, string v)>();
            for (int i = 0; i < Nodes.Length; i++)
                for (int j = i + 1; j < Nodes.Length; j++)
                    allPairs.Add((Nodes[i], Nodes[j]));

            var weights = rng.Sample(Enumerable.Range(1, 10).ToList(), allPairs.Count);
            var edgePool = allPairs.Select((p, k) => new Edge(p.u, p.v, weights[k])).ToList();
            rng.Shuffle(edgePool);

            var parent = Nodes.ToDictionary(n => n, n => n);
            string Find(string x)
            {
                while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; }
                return x;
            }

            var spanning = new List<Edge>();
            var extra = new List<Edge>();
            foreach (var e in edgePool)
            {
                if (Find(e.U) != Find(e.V)) { parent[Find(e.U)] = Find(e.V); spanning.Add(e); }
                else extra.Add(e);
            }

            var chosen = spanning.Concat(extra.Take(3))
                .OrderBy(e => e.U, StringComparer.Ordinal)
                .ThenBy(e => e.V, StringComparer.Ordinal)
                .ToList();

            return (chosen, Prims(chosen));
        }

        private static List<Edge> Prims(List<Edge> edges)
        {
            var adj = Nodes.ToDictionary(n => n, _ => new List<(string v, int w)>());
            foreach (var e in edges)
            {
                adj[e.U].Add((e.V, e.W));
                adj[e.V].Add((e.U, e.W));
            }

            var visited = new HashSet<string> { "A" };
            var mst = new List<Edge>();
            while (visited.Count < Nodes.Length)
            {
                Edge? best = null;
                foreach (var u in visited)
                    foreach (var (v, w) in adj[u])
                        if (!visited.Contains(v) && (best is null || w < best.W))
                            best = new Edge(u, v, w);
                if (best is null) break;
                mst.Add(best);
                visited.Add(best.V);
            }
            return mst;
        }

        public static JsonArray NodesArray() => new(Nodes.Select(n => (JsonNode)n!).ToArray());

        public static JsonArray EdgesArray(List<Edge> graph)
            => new(graph.Select(e => (JsonNode)new JsonArray(e.U, e.V, e.W)).ToArray());
    }
}
