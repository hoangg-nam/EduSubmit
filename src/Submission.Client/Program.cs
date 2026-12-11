
using System.Net.Http.Json;
using Contracts.Events;
using Microsoft.AspNetCore.SignalR.Client;

var apiUrl = args.ElementAtOrDefault(0)
    ?? "http://localhost:5107";

var notificationUrl = args.ElementAtOrDefault(1)
    ?? "http://localhost:5201";

Console.WriteLine("=== EDUSUBMIT STUDENT CLIENT ===");
Console.WriteLine();

Console.Write("Nhap ma sinh vien: ");
var studentId = Console.ReadLine()?.Trim();

if (string.IsNullOrWhiteSpace(studentId))
{
    Console.WriteLine("Ma sinh vien khong duoc de trong.");
    return;
}

// Ket noi SignalR truoc khi nop bai de khong bo lo thong bao.
await using var hubConnection = new HubConnectionBuilder()
    .WithUrl($"{notificationUrl}/hubs/notifications")
    .WithAutomaticReconnect()
    .Build();

// Dang ky nhan ket qua cham bai.
hubConnection.On<GradingCompleted>(
    "GradingCompleted",
    result =>
    {
        Console.WriteLine();
        Console.WriteLine("==================================");
        Console.WriteLine("       KET QUA CHAM BAI MOI");
        Console.WriteLine("==================================");
        Console.WriteLine($"Ma bai nop : {result.SubmissionId}");
        Console.WriteLine($"Ma sinh vien: {result.StudentId}");
        Console.WriteLine($"Diem       : {result.Score}/{result.MaxScore}");
        Console.WriteLine($"Trang thai : {result.Status}");
        Console.WriteLine($"Nhan xet   : {result.Feedback}");
        Console.WriteLine($"Thoi gian  : {result.GradedAt}");
        Console.WriteLine("==================================");
        Console.WriteLine();
    });

hubConnection.On<string>(
    "JoinedStudentGroup",
    joinedStudentId =>
    {
        Console.WriteLine(
            $"Da dang ky nhan thong bao cho sinh vien: {joinedStudentId}");
    });

try
{
    Console.WriteLine("Dang ket noi Notification Service...");

    await hubConnection.StartAsync();

    Console.WriteLine("Ket noi SignalR thanh cong!");

    await hubConnection.InvokeAsync(
        "JoinStudentGroup",
        studentId);

    Console.WriteLine();
}
catch (Exception ex)
{
    Console.WriteLine($"Khong the ket noi SignalR: {ex.Message}");
    return;
}

// Ket noi REST API.
using var httpClient = new HttpClient
{
    BaseAddress = new Uri(apiUrl.TrimEnd('/') + "/")
};

try
{
    Console.WriteLine("=== DANH SACH BAI TAP ===");

    var assignments =
        await httpClient.GetFromJsonAsync<List<AssignmentDto>>(
            "assignments");

    if (assignments is null || assignments.Count == 0)
    {
        Console.WriteLine("Khong co bai tap nao.");
        return;
    }

    foreach (var assignment in assignments)
    {
        Console.WriteLine(
            $"{assignment.Id}. {assignment.Title} - {assignment.Description}");
    }

    Console.WriteLine();
    Console.Write("Nhap ID bai tap muon nop: ");

    if (!int.TryParse(Console.ReadLine(), out var assignmentId))
    {
        Console.WriteLine("ID bai tap khong hop le.");
        return;
    }

    if (!assignments.Any(x => x.Id == assignmentId))
    {
        Console.WriteLine("Khong tim thay bai tap.");
        return;
    }

    Console.Write("Nhap Repository URL: ");
    var repositoryUrl = Console.ReadLine()?.Trim();

    if (string.IsNullOrWhiteSpace(repositoryUrl))
    {
        Console.WriteLine("Repository URL khong duoc de trong.");
        return;
    }

    var request = new
    {
        StudentId = studentId,
        RepositoryUrl = repositoryUrl
    };

    Console.WriteLine();
    Console.WriteLine("Dang gui bai nop...");

    var response = await httpClient.PostAsJsonAsync(
        $"assignments/{assignmentId}/submissions",
        request);

    var responseContent =
        await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine(
            $"Nop bai that bai: {(int)response.StatusCode}");

        Console.WriteLine(responseContent);
        return;
    }

    Console.WriteLine("Nop bai thanh cong!");
    Console.WriteLine(responseContent);
    Console.WriteLine();

    Console.WriteLine("Dang cho ket qua cham bai...");
    Console.WriteLine("Nhan Enter de thoat sau khi nhan duoc thong bao.");
    Console.ReadLine();
}
catch (Exception ex)
{
    Console.WriteLine($"Loi: {ex.Message}");
}
finally
{
    if (hubConnection.State == HubConnectionState.Connected)
    {
        await hubConnection.InvokeAsync(
            "LeaveStudentGroup",
            studentId);
    }
}

public record AssignmentDto(
    int Id,
    string Title,
    string Description
);
