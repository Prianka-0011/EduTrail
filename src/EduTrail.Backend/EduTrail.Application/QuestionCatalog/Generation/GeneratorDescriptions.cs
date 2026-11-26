namespace EduTrail.Application.QuestionCatalog.Generation
{
    // One-line, human-readable descriptions of what each generator produces, keyed by
    // generator key (slug). Shown in the Add Question form's generator dropdown.
    // A key without an entry falls back to the key itself.
    public static class GeneratorDescriptions
    {
        public static readonly IReadOnlyDictionary<string, string> ByKey =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["add"] = "Double a number: given x, the answer is 2·x.",
                ["double-a-number"] = "Double a number: given x, the answer is 2·x.",
                ["modular-arithmetic"] = "(a × b) mod m, with small primes.",
                ["sum-two-numbers"] = "Code: read two integers from stdin and print their sum.",
                ["file-read-write"] = "Code: write N integers to a file, read them back, print sum and max.",
                ["prime-number"] = "Multiple choice: pick the prime among four options.",
                ["multiple-choice"] = "Multiple choice: pick the prime among non-primes.",
                ["bubble-sort-sequence"] = "Order blocks: arrange the bubble-sort code lines.",
                ["order-block"] = "Order blocks: arrange the binary-search steps.",
                ["order-blocks"] = "Order blocks: arrange the binary-search steps.",
                ["ordering-blocks-v2"] = "Order blocks: arrange the binary-search steps.",
                ["merge-sort"] = "Numeric: merge-sort cost n·log₂n for a power-of-two n.",
                ["bst-traversal"] = "BST: in-order traversal, tree height, and insertion parent.",
                ["testbst"] = "BST: in-order traversal of a random tree.",
                ["prim-edge-select"] = "Graph: select the MST edges using Prim's algorithm.",
                ["prim-edge-order"] = "Graph: order the MST edges as Prim's algorithm adds them.",
                ["prim-mst-weight"] = "Graph: total weight of the MST (multiple choice).",
                ["unionv5"] = "Up-tree: parent array after unions with path compression.",
                ["uptree-v5"] = "Up-tree: parent array after unions with path compression.",
                ["uptree-path-compression"] = "Up-tree: parent array after unions with path compression.",
            };

        public static string For(string key) => ByKey.TryGetValue(key, out var d) ? d : key;
    }
}
