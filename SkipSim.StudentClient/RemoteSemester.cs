using SkipSim.Core;

namespace SkipSim.StudentClient;

/// <summary>
///     A semester played against the teacher services: the student decides locally, each lesson is a request
///     to its subject's teacher, and the student only learns what the teachers tell.
/// </summary>
public sealed class RemoteSemester(Student student, TeacherClient teachers)
{
    /// <summary>Identifies the semester to the services: teachers keep a rule per semester, History keys records by it.</summary>
    public Guid Id { get; } = Guid.NewGuid();

    public Student Student => student;

    // The next day starts only after every teacher has answered (and so recorded) the previous one, which is
    // what lets a teacher read "yesterday" from History.
    public async Task<DayResult> PlayDayAsync(CancellationToken cancellationToken)
    {
        var day = student.DaysPlayed;
        var attending = student.DecideToday();
        var lessons = await Task.WhenAll(Subjects.All.Select(subject =>
            teachers.AttendAsync(Id, day, subject, attending[(int)subject], cancellationToken)));
        return student.RecordDay(lessons);
    }
}
