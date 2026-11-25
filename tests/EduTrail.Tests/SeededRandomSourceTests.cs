using EduTrail.Application.QuestionCatalog.Generation;
using Xunit;

namespace EduTrail.Tests;

public class SeededRandomSourceTests
{
    [Fact]
    public void NextIntRespectsInclusiveBounds()
    {
        var rng = new SeededRandomSource(1);
        for (int i = 0; i < 1000; i++)
        {
            var v = rng.NextInt(5, 15);
            Assert.InRange(v, 5, 15);
        }
        Assert.Equal(7, rng.NextInt(7, 7)); // min == max
    }

    [Fact]
    public void SameSeedProducesSameSequence()
    {
        var a = new SeededRandomSource(42);
        var b = new SeededRandomSource(42);
        var pool = new[] { "a", "b", "c", "d", "e" };

        for (int i = 0; i < 20; i++)
            Assert.Equal(a.NextInt(0, 100), b.NextInt(0, 100));

        Assert.Equal(a.Choice(pool), b.Choice(pool));

        var la = pool.ToList();
        var lb = pool.ToList();
        a.Shuffle(la);
        b.Shuffle(lb);
        Assert.Equal(la, lb);
    }

    [Fact]
    public void SampleReturnsDistinctItemsOfCount()
    {
        var rng = new SeededRandomSource(7);
        var pool = Enumerable.Range(1, 10).ToList();

        var sample = rng.Sample(pool, 3);

        Assert.Equal(3, sample.Count);
        Assert.Equal(3, sample.Distinct().Count());
        Assert.All(sample, x => Assert.Contains(x, pool));
    }
}
