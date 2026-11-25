namespace EduTrail.Application.QuestionCatalog.Generation
{
    // Randomness used by question generators. Abstracted so generators are
    // deterministic under test (seed a source) and read like their Python originals.
    public interface IRandomSource
    {
        // Uniform integer in [minInclusive, maxInclusive].
        int NextInt(int minInclusive, int maxInclusive);

        // Uniform double in [0, 1).
        double NextDouble();

        // A single random element of items.
        T Choice<T>(IReadOnlyList<T> items);

        // `count` distinct elements of items (no repeats), order randomized.
        List<T> Sample<T>(IReadOnlyList<T> items, int count);

        // Fisher-Yates shuffle in place.
        void Shuffle<T>(IList<T> items);
    }
}
