using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators.Helpers
{
    // Shared by unionv5 / uptree-v5 / uptree-path-compression.
    // Ported from their identical union-find-with-path-compression generate().
    public static class UpTreeHelper
    {
        public const int N = 6;

        public static (int[] Parent, string Operations) Build(IRandomSource rng)
        {
            var parent = Enumerable.Repeat(-1, N).ToArray();
            var ops = new List<string>();
            int attempts = 0;

            while (ops.Count < 5 && attempts < 200)
            {
                int x = rng.NextInt(0, N - 1);
                int y = rng.NextInt(0, N - 1);
                if (x != y && Sentinel(parent, x) != Sentinel(parent, y))
                {
                    DoUnion(parent, x, y);
                    ops.Add($"union({x},{y})");
                }
                attempts++;
            }

            var nonRoots = Enumerable.Range(0, N).Where(i => parent[i] != -1).ToList();
            int findNode = nonRoots.Count > 0 ? rng.Choice(nonRoots) : rng.NextInt(0, N - 1);
            FindCompress(parent, findNode);

            return (parent, string.Join(" ", ops) + $" find({findNode})");
        }

        private static int Sentinel(int[] parent, int x)
        {
            while (parent[x] != -1) x = parent[x];
            return x;
        }

        private static int FindCompress(int[] parent, int x)
        {
            int root = Sentinel(parent, x);
            while (parent[x] != -1)
            {
                int next = parent[x];
                parent[x] = root;
                x = next;
            }
            return root;
        }

        private static void DoUnion(int[] parent, int x, int y)
        {
            int sx = FindCompress(parent, x);
            int sy = FindCompress(parent, y);
            if (sx != sy) parent[sx] = sy;
        }
    }
}
