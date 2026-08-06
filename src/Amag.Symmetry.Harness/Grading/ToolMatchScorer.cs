namespace Amag.Symmetry.Harness.Grading;

public static class ToolMatchScorer
{
    /// <summary>1.0 if the exact expected tool set was called (regardless of order/extras beyond it), 0.0 otherwise.</summary>
    public static double Score(IReadOnlyList<string> expectedTools, IReadOnlyList<string> actualToolsCalled)
    {
        if (expectedTools.Count == 0)
        {
            // Questions like Q16 (no tool answers this) are graded on answer quality only.
            return 1.0;
        }

        var actualSet = actualToolsCalled.ToHashSet(StringComparer.Ordinal);
        return expectedTools.All(actualSet.Contains) ? 1.0 : 0.0;
    }
}
