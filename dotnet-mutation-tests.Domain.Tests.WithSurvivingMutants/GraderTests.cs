using DotnetMutationTests.Domain;

namespace DotnetMutationTests.Domain.Tests.WithSurvivingMutants;

public class GraderTests
{
    [Fact]
    public void ToLetterGrade_HighScore_ReturnsA()
    {
        Assert.Equal('A', Grader.ToLetterGrade(95));
    }

    [Fact]
    public void ToLetterGrade_LowScore_ReturnsF()
    {
        Assert.Equal('F', Grader.ToLetterGrade(50));
    }

    [Fact]
    public void ToLetterGrade_OutOfRange_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Grader.ToLetterGrade(-5));
        Assert.Throws<ArgumentOutOfRangeException>(() => Grader.ToLetterGrade(150));
    }
}
