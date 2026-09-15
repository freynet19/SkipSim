namespace SkipSim.Core;

public class SemesterConfig
{
    public int Days => 100;

    public int ClassesPerDay => Enum.GetValues<Subject>().Length;
}