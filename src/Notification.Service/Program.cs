
using Notification.Service.Hubs;
using Notification.Service.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Dang ky SignalR.
builder.Services.AddSignalR();

// Dang ky RabbitMQ Consumer.
builder.Services.AddHostedService<GradingCompletedConsumer>();

var app = builder.Build();

app.MapGet("/", () =>
    "EduSubmit Notification Service is running.");

app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
