
using Microsoft.AspNetCore.SignalR;

namespace Notification.Service.Hubs;

public class NotificationHub : Hub
{
    public async Task JoinStudentGroup(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
        {
            throw new HubException("StudentId is required.");
        }

        var groupName = $"student:{studentId.Trim()}";

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            groupName);

        await Clients.Caller.SendAsync(
            "JoinedStudentGroup",
            studentId.Trim());
    }

    public async Task LeaveStudentGroup(string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return;
        }

        var groupName = $"student:{studentId.Trim()}";

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId,
            groupName);
    }
}
