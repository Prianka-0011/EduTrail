namespace EduTrail.Application.QuestionCatalog.Generation
{
    // System.Random-backed IRandomSource. Pass a seed for reproducible variants
    // (used in tests); omit it for a time-seeded source in production.
    public sealed class SeededRandomSource : IRandomSource
    {
        private readonly Random _random;

        public SeededRandomSource(int? seed = null)
            => _random = seed is null ? new Random() : new Random(seed.Value);

        public int NextInt(int minInclusive, int maxInclusive)
            => _random.Next(minInclusive, maxInclusive + 1);

        public double NextDouble() => _random.NextDouble();

        public T Choice<T>(IReadOnlyList<T> items)
        {
            if (items.Count == 0) throw new ArgumentException("Cannot choose from an empty list.", nameof(items));
            return items[_random.Next(items.Count)];
        }

        public List<T> Sample<T>(IReadOnlyList<T> items, int count)
        {
            if (count < 0 || count > items.Count)
                throw new ArgumentOutOfRangeException(nameof(count), "count must be between 0 and items.Count.");

            var copy = new List<T>(items);
            Shuffle(copy);
            return copy.GetRange(0, count);
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
