namespace DotnetMutationTests.Domain;

/// <summary>
/// Boundary-condition example: every threshold below is a relational-operator
/// mutant target (>= to > , > to &lt;, etc.).
/// </summary>
public static class Grader
{
    public static char ToLetterGrade(int score)
    {
        if (score < 0 || score > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 0 and 100.");
        }

        if (score >= 90) return 'A';
        if (score >= 80) return 'B';
        if (score >= 70) return 'C';
        if (score >= 60) return 'D';
        return 'F';
    }
}
