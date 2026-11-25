using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;

namespace EduTrail.Infrastructure.Questions.Generators.Helpers
{
    // Shared by bst-traversal and testbst (identical generate()).
    public static class BstHelper
    {
        private sealed class Node
        {
            public int Val;
            public Node? Left;
            public Node? Right;
        }

        public static GeneratedVariant Build(IRandomSource rng)
        {
            int rootVal = rng.NextInt(20, 35);
            var pool = Enumerable.Range(1, 50).Where(v => v != rootVal).ToList();
            var rest = rng.Sample(pool, 6);
            var nodes = new List<int> { rootVal };
            nodes.AddRange(rest);

            Node? root = null;
            foreach (var v in nodes) root = Insert(root, v);

            var traversal = new List<string>();
            Inorder(root, traversal);
            int height = Height(root);

            var inTree = new HashSet<int>(nodes);
            var target = rng.Choice(Enumerable.Range(1, 50).Where(v => !inTree.Contains(v)).ToList());
            int insertParent = FindParent(root!, target);

            var traversalOpts = new List<string>(traversal);
            rng.Shuffle(traversalOpts);

            var wrong = rng.Sample(nodes.Where(n => n != insertParent).ToList(), 3);
            var choices = wrong.Select(w => w.ToString()).ToList();
            choices.Add(insertParent.ToString());
            rng.Shuffle(choices);

            var @params = new JsonObject
            {
                ["nodes"] = new JsonArray(nodes.Select(n => (JsonNode)n).ToArray()),
                ["traversal_opts"] = new JsonArray(traversalOpts.Select(s => (JsonNode)s!).ToArray()),
                ["target"] = target,
                ["choices"] = new JsonArray(choices.Select(s => (JsonNode)s!).ToArray()),
                ["max_node"] = nodes.Count - 1
            };

            var correct = new JsonObject
            {
                ["traversal"] = new JsonArray(traversal.Select(s => (JsonNode)s!).ToArray()),
                ["height"] = height,
                ["insert_parent"] = insertParent.ToString()
            };

            return new GeneratedVariant(@params, correct);
        }

        private static Node Insert(Node? node, int val)
        {
            if (node is null) return new Node { Val = val };
            if (val < node.Val) node.Left = Insert(node.Left, val);
            else node.Right = Insert(node.Right, val);
            return node;
        }

        private static void Inorder(Node? node, List<string> acc)
        {
            if (node is null) return;
            Inorder(node.Left, acc);
            acc.Add(node.Val.ToString());
            Inorder(node.Right, acc);
        }

        private static int Height(Node? node)
            => node is null ? -1 : 1 + Math.Max(Height(node.Left), Height(node.Right));

        private static int FindParent(Node node, int val)
        {
            if (val < node.Val)
                return node.Left is null ? node.Val : FindParent(node.Left, val);
            return node.Right is null ? node.Val : FindParent(node.Right, val);
        }
    }
}
