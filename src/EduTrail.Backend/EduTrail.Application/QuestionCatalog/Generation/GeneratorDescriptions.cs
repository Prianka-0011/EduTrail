namespace EduTrail.Application.QuestionCatalog.Generation
{
    // One-line, human-readable descriptions of what each generator produces, keyed by
    // generator key (slug). Shown in the Add Question form's generator dropdown.
    // A key without an entry falls back to the key itself.
    public static class GeneratorDescriptions
    {
        // Each line reads "what randomizes → the correct answer", because a generator
        // produces both the variant (params) and its answer together.
        public static readonly IReadOnlyDictionary<string, string> ByKey =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["add"] = "Random x (1–10) → answer 2·x.",
                ["double-a-number"] = "Random x (1–10) → answer 2·x.",
                ["triple-a-number"] = "Random x (1–10) → answer 3·x.",
                ["modular-arithmetic"] = "Random a, b (5–15) and prime m → answer (a × b) mod m.",
                ["sum-two-numbers"] = "Random integer pairs (1–99) → code prints their sum.",
                ["file-read-write"] = "Random lists of N integers → code files them, rereads, prints sum and max.",
                ["prime-number"] = "Fixed options with 7 correct, shuffled each attempt → pick the prime.",
                ["multiple-choice"] = "Random prime + 3 random non-prime distractors, shuffled → pick the prime.",
                ["bubble-sort-sequence"] = "Bubble-sort code lines shuffled → reorder to the correct sequence.",
                ["order-block"] = "Binary-search steps shuffled → reorder to the correct sequence.",
                ["order-blocks"] = "Binary-search steps shuffled → reorder to the correct sequence.",
                ["ordering-blocks-v2"] = "Binary-search steps shuffled → reorder to the correct sequence.",
                ["merge-sort"] = "Random power-of-two n (2–32) → answer n·log₂n.",
                ["bst-traversal"] = "Random 7-node BST → answers: in-order traversal, height, insertion parent.",
                ["testbst"] = "Random 7-node BST → answer: in-order traversal.",
                ["prim-edge-select"] = "Random weighted 5-node graph → answer: the MST edge set (Prim's).",
                ["prim-edge-order"] = "Random weighted 5-node graph → answer: MST edges in Prim's add order.",
                ["prim-mst-weight"] = "Random weighted 5-node graph → answer: total MST weight (multiple choice).",
                ["unionv5"] = "Random union sequence on 6 nodes → answer: parent array after path-compressed finds.",
                ["uptree-v5"] = "Random union sequence on 6 nodes → answer: parent array after path-compressed finds.",
                ["uptree-path-compression"] = "Random union sequence on 6 nodes → answer: parent array after path-compressed finds.",
            };

        public static string For(string key) => ByKey.TryGetValue(key, out var d) ? d : key;
    }
}
