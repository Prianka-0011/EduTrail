using System.Text.Json.Nodes;
using EduTrail.Application.QuestionCatalog.Generation;
using EduTrail.Infrastructure.Questions.Generators;
using Xunit;

namespace EduTrail.Tests;

public class AlgorithmicGeneratorTests
{
    private static IRandomSource Rng(int seed) => new SeededRandomSource(seed);

    private static HashSet<string> UnorderedPairs(JsonArray edges)
    {
        var set = new HashSet<string>();
        foreach (var e in edges)
        {
            var arr = e!.AsArray();
            var a = arr[0]!.GetValue<string>();
            var b = arr[1]!.GetValue<string>();
            set.Add(string.CompareOrdinal(a, b) <= 0 ? $"{a}-{b}" : $"{b}-{a}");
        }
        return set;
    }

    [Fact]
    public void PrimEdgeSelect_Returns4MstEdges_AllFromGraph()
    {
        var v = new PrimEdgeSelectGenerator().Generate(Rng(1));
        var graph = UnorderedPairs(v.Params["edges"]!.AsArray());
        var mst = v.CorrectAnswers["mst_edges"]!.AsArray();

        Assert.Equal(4, mst.Count);
        foreach (var e in mst)
        {
            var arr = e!.AsArray();
            var a = arr[0]!.GetValue<string>();
            var b = arr[1]!.GetValue<string>();
            var key = string.CompareOrdinal(a, b) <= 0 ? $"{a}-{b}" : $"{b}-{a}";
            Assert.Contains(key, graph);
        }
    }

    [Fact]
    public void PrimEdgeOrder_OptionsArePermutationOfOrderedMst()
    {
        var v = new PrimEdgeOrderGenerator().Generate(Rng(3));
        var order = v.CorrectAnswers["mst_order"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        var opts = v.Params["edge_opts"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();

        Assert.Equal(4, order.Count);
        Assert.Equal(order.OrderBy(s => s), opts.OrderBy(s => s)); // same multiset
    }

    [Fact]
    public void PrimMstWeight_ChoicesContainCorrectWeight()
    {
        var v = new PrimMstWeightGenerator().Generate(Rng(5));
        var weight = v.CorrectAnswers["mst_weight"]!.GetValue<string>();
        var choices = v.Params["choices"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();

        Assert.True(int.TryParse(weight, out _));
        Assert.Equal(4, choices.Count);
        Assert.Contains(weight, choices);
    }

    [Theory]
    [InlineData(2, 2)]    // n*log2(n): 2*1
    [InlineData(4, 8)]    // 4*2
    [InlineData(8, 24)]   // 8*3
    [InlineData(16, 64)]  // 16*4
    [InlineData(32, 160)] // 32*5
    public void MergeSort_ResultMatchesKnownNLogN(int n, int expected)
    {
        // Drive the generator until it produces x == n, then assert the stored answer
        // equals the independently-known value (not Math.Log2 compared against itself).
        for (int seed = 0; seed < 200; seed++)
        {
            var v = new MergeSortGenerator().Generate(Rng(seed));
            if (v.Params["x"]!.GetValue<int>() != n) continue;
            Assert.Equal(expected, v.CorrectAnswers["result"]!.GetValue<int>());
            return;
        }
        Assert.Fail($"Generator never produced x={n} in 200 seeds.");
    }

    [Fact]
    public void BubbleSort_SequenceIsCanonicalAndOptionsArePermutation()
    {
        var v = new BubbleSortSequenceGenerator().Generate(Rng(4));
        var seq = v.CorrectAnswers["sequence"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        var opts = v.Params["options"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();

        Assert.Equal(7, seq.Count);
        Assert.Equal("def bubble_sort(arr):", seq[0]);
        Assert.Equal("    return arr", seq[^1]);
        Assert.Equal(seq.OrderBy(s => s), opts.OrderBy(s => s));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(7)]
    public void BstTraversal_InorderIsSortedAndParentInChoices(int seed)
    {
        var v = new BstTraversalGenerator().Generate(Rng(seed));
        var traversal = v.CorrectAnswers["traversal"]!.AsArray().Select(n => int.Parse(n!.GetValue<string>())).ToList();
        var choices = v.Params["choices"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
        var parent = v.CorrectAnswers["insert_parent"]!.GetValue<string>();

        Assert.Equal(7, traversal.Count);
        Assert.Equal(traversal.OrderBy(x => x), traversal); // BST in-order == sorted ascending
        Assert.Equal(4, choices.Count);
        Assert.Contains(parent, choices);
        Assert.True(v.CorrectAnswers["height"]!.GetValue<int>() >= 0);
    }

    [Fact]
    public void TestBst_InorderIsSorted()
    {
        var v = new TestBstGenerator().Generate(Rng(8));
        var traversal = v.CorrectAnswers["traversal"]!.AsArray().Select(n => int.Parse(n!.GetValue<string>())).ToList();
        Assert.Equal(traversal.OrderBy(x => x), traversal);
    }

    public static IEnumerable<object[]> UpTreeGenerators()
    {
        yield return new object[] { new UnionV5Generator() };
        yield return new object[] { new UptreePathCompressionGenerator() };
        yield return new object[] { new UptreeV5Generator() };
    }

    [Theory]
    [MemberData(nameof(UpTreeGenerators))]
    public void UpTree_ParentArrayIsAcyclicForest(IQuestionGenerator gen)
    {
        var v = gen.Generate(Rng(9));
        var parent = new int[6];
        for (int i = 0; i < 6; i++)
            parent[i] = v.CorrectAnswers[$"p{i}"]!.GetValue<int>();

        for (int i = 0; i < 6; i++)
        {
            Assert.True(parent[i] == -1 || (parent[i] >= 0 && parent[i] < 6));
            // follow to root within <=6 hops (no cycle)
            int x = i, hops = 0;
            while (parent[x] != -1) { x = parent[x]; Assert.True(++hops <= 6); }
        }

        Assert.Contains("find(", v.Params["operations"]!.GetValue<string>());
    }
}
