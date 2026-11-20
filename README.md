# EduSubmit – Distributed Assignment Submission and Grading System

## 1. Introduction

EduSubmit is a distributed system that allows students to submit assignments, automatically grade submissions, store grading results, and receive real-time notifications.

The system is developed as a distributed application using independent services that communicate through REST APIs, RabbitMQ, and SignalR.

## 2. Technologies

- Programming Language: C#
- Platform: .NET 10
- Backend: ASP.NET Core Minimal API
- Communication: REST API, RabbitMQ, SignalR
- Database: PostgreSQL
- Containerization: Docker and Docker Compose
- Version Control: Git and GitHub

## 3. System Architecture

The system consists of the following components:

- **Submission.Api:** Receives student submissions and manages submission requests.
- **Submission.Client:** Provides an interface for students to interact with the system.
- **Grading.Worker:** Processes grading requests and evaluates submitted assignments.
- **Notification.Service:** Sends real-time grading notifications to students.
- **Contracts:** Contains shared event and message definitions.

### Communication Flow

1. Student Client sends an HTTP request to Submission API.
2. Submission API stores the submission and publishes a grading request to RabbitMQ.
3. Grading Worker consumes the grading request.
4. Grading Worker evaluates the submission and stores the result.
5. Grading Worker publishes a grading completion event.
6. Notification Service receives the event and sends a real-time notification through SignalR.

PostgreSQL is used for persistent data storage.

## 4. Project Structure

```text
EduSubmit/
├── src/
│   ├── Submission.Api/
│   ├── Submission.Client/
│   ├── Grading.Worker/
│   └── Notification.Service/
│
├── shared/
│   └── Contracts/
│       └── Events/
│           ├── SubmissionCreated.cs
│           └── GradingCompleted.cs
│
├── EduSubmit.sln
├── README.md
└── .gitignore
```

## 5. Main Features

- View available assignments.
- Submit assignments.
- Automatically grade submitted assignments.
- Store scores and feedback.
- Track submission status.
- Receive real-time grading notifications.
- View submission history and grading results.

## 6. Development Roadmap

- Week 1: Project initialization and architecture design.
- Week 2: Database and Submission REST API.
- Week 3: RabbitMQ integration and Grading Worker.
- Week 4: Notification Service and SignalR Client.
- Week 5: Docker deployment and system testing.
- Week 6: Documentation, evaluation, and final report.

## 7. Requirements

- .NET 10 SDK
- Git
- Docker Desktop (for deployment)

## 8. Build the Project

Run the following command from the solution directory:

```bash
dotnet build
```

## 9. Project Status

Currently in Week 1: Project initialization and architecture design.
