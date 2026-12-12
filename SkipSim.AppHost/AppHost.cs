using SkipSim.Contracts;
using SkipSim.Core;

var builder = DistributedApplication.CreateBuilder(args);

// The broker between teachers and History. Runs in Docker; the management UI shows the queue and its messages.
var messaging = builder.AddRabbitMQ(ServiceNames.Messaging)
    .WithManagementPlugin();

var history = builder.AddProject<Projects.SkipSim_History>(ServiceNames.History)
    .WithHttpHealthCheck("/health")
    .WithReference(messaging)
    .WaitFor(messaging);

var student = builder.AddProject<Projects.SkipSim_StudentClient>("student");

// The same Teacher project runs six times, once per subject; each instance gets its own port.
foreach (var subject in Subjects.All)
{
    var teacher = builder.AddProject<Projects.SkipSim_Teacher>(ServiceNames.Teacher(subject), options => options.ExcludeLaunchProfile = true)
        .WithHttpEndpoint()
        .WithHttpHealthCheck("/health")
        .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
        .WithEnvironment("Teacher__Subject", subject.ToString())
        .WithReference(messaging)
        .WithReference(history)
        .WaitFor(messaging)
        .WaitFor(history);

    student.WithReference(teacher).WaitFor(teacher);
}

builder.Build().Run();
