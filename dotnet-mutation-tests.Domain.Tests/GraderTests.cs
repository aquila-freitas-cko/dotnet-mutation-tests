using DotnetMutationTests.Domain;

namespace DotnetMutationTests.Domain.Tests;

public class GraderTests
{
    [Theory]
    [InlineData(59, 'F')]
    [InlineData(60, 'D')]
    [InlineData(69, 'D')]
    [InlineData(70, 'C')]
    [InlineData(79, 'C')]
    [InlineData(80, 'B')]
    [InlineData(89, 'B')]
    [InlineData(90, 'A')]
    [InlineData(100, 'A')]
    [InlineData(0, 'F')]
    public void ToLetterGrade_ReturnsExpectedGradeAtEveryBoundary(int score, char expectedGrade)
    {
        Assert.Equal(expectedGrade, Grader.ToLetterGrade(score));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void ToLetterGrade_OutOfRange_ThrowsArgumentOutOfRangeExceptionWithCorrectMessage(int score)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => Grader.ToLetterGrade(score));
        Assert.Contains("Score must be between 0 and 100.", ex.Message);
    }
}
