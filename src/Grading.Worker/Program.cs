
using Grading.Worker;
using Grading.Worker.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<GradingCompletedPublisher>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();
