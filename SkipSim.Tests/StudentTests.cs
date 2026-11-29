using SkipSim.Core;
using SkipSim.Tests.Fakes;

namespace SkipSim.Tests;

public class StudentTests
{
    [Fact]
    public void RecordDay_CountsPleasureAndHistoryWithoutAnyTeachers()
    {
        var student = new Student(new ScriptedStrategy(Decisions.SkipOnly(Subject.Physics)));
        var attended = student.DecideToday();

        var lessons = attended.Select(wasThere => LessonResult.Resolve(wasThere, asked: false)).ToArray();
        var day = student.RecordDay(lessons);

        Assert.Equal(0, day.Day);
        Assert.Equal(2, day.TotalPleasure); // one skip + pirozhok
        Assert.Equal(1, student.DaysPlayed);
        Assert.False(student.Expelled);
    }

    [Fact]
    public void RecordDay_RejectsAWrongNumberOfLessons()
    {
        var student = new Student(new ScriptedStrategy(Decisions.All(attend: true)));

        Assert.Throws<ArgumentException>(() => student.RecordDay([Lessons.Quiet]));
    }

    [Fact]
    public void AfterExpulsion_TheStudentNeitherDecidesNorRecords()
    {
        var strategy = new ScriptedStrategy(Decisions.All(attend: false));
        var student = new Student(strategy);
        var caught = Enumerable.Repeat(LessonResult.Resolve(attended: false, asked: true), Subjects.Count).ToArray();

        student.RecordDay(caught);

        Assert.True(student.IsOver);
        Assert.Throws<InvalidOperationException>(() => student.DecideToday());
        Assert.Throws<InvalidOperationException>(() => student.RecordDay(caught));
        Assert.Equal(0, strategy.Calls);
    }

    [Theory]
    [InlineData(true, true, true, false)]
    [InlineData(true, false, false, false)]
    [InlineData(false, false, null, false)]
    [InlineData(false, true, null, true)]
    public void Resolve_TellsTheStudentOnlyWhatTheyCanKnow(bool attended, bool asked, bool? wasAsked, bool caught)
    {
        Assert.Equal(new LessonResult(attended, wasAsked, caught), LessonResult.Resolve(attended, asked));
    }
}
