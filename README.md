# SCM-4170 | Distributed Enrolment Management System

A distributed microservices-based enrolment management system built with **ASP.NET Core, REST APIs, gRPC, SOAP, WebSockets, Docker, and Kubernetes**.

The system manages course enrolments and seat capacity through two independent services that communicate using gRPC.

## Project Overview

This project demonstrates distributed systems concepts through a two-service architecture:

- **Service A – Enrolment Service:** Manages enrolment transactions and exposes REST, SOAP, and WebSocket endpoints.
- **Service B – Seat Capacity Service:** Manages resource capacities and handles seat reservations, adjustments, releases, and availability requests through gRPC.

## Architecture

```text
                  Client Applications
                          |
              REST / SOAP / WebSocket
                          |
                 +----------------+
                 |    Service A   |
                 | Enrolment      |
                 | Service        |
                 +----------------+
                          |
                         gRPC
                          |
                 +----------------+
                 |    Service B   |
                 | Seat Capacity  |
                 | Service        |
                 +----------------+
```

## Technologies

| Technology | Purpose |
|---|---|
| C# / .NET 10 | Backend development |
| ASP.NET Core | REST API hosting |
| REST / JSON | Transaction management |
| Protocol Buffers | gRPC contracts |
| gRPC | Inter-service communication |
| SOAP 1.1 / WSDL | Availability service |
| WebSockets | Real-time notifications |
| JWT | Authentication and authorization |
| xUnit | Automated unit testing |
| Docker | Containerization |
| Kubernetes | Container orchestration |
| PowerShell | Local CI/CD automation |
| Git / GitHub | Version control |

## Main Features

### 1. REST API – Enrolment Management
- Create, retrieve, update, and delete enrolment transactions.
- JSON request and response handling.
- Input validation and appropriate HTTP status codes.
- Prevent duplicate active enrolments.
- Enforce a maximum of five seats per enrolment.

### 2. gRPC – Seat Capacity Management
- Retrieve resource availability.
- Reserve seats.
- Adjust existing reservations.
- Release reserved seats.
- Reject invalid requests and insufficient capacity.
- Prevent duplicate releases.

### 3. SOAP – Availability Service
- SOAP 1.1 endpoint with WSDL.
- Read-only availability queries.
- Availability information retrieved through Service B.
- SOAP Fault handling for invalid resource IDs.

### 4. WebSockets – Real-Time Notifications
- Persistent WebSocket connections.
- Resource-based subscriptions.
- Subscription acknowledgements and error responses.
- Notifications after transaction creation, updates, and cancellation.

### 5. JWT Authentication and Authorization
- Signed JWT access tokens.
- Signature, issuer, audience, and expiration validation.
- Role-based authorization.
- Admin-only update and delete operations.
- JWT authentication for WebSocket connections.

### 6. Docker and Kubernetes
- Separate Docker images for both services.
- Kubernetes Deployments and Services.
- Dedicated Kubernetes namespace: `scm-4170`.
- Kubernetes Secret for JWT configuration.
- Rolling deployment updates and rollout verification.

### 7. Testing and CI/CD
- xUnit unit tests for seat capacity business rules.
- Automated build and test execution.
- Docker image builds.
- Kubernetes deployment updates.
- Local Git post-commit CI/CD automation.
- Pipeline logs saved in the `logs` directory.

## Initial Resource Capacities

| Resource ID | Total Capacity |
|---|---:|
| 4170-R1 | 4190 |
| 4170-R2 | 4195 |
| 4170-R3 | 4200 |

## Getting Started

### Prerequisites
- .NET SDK 10.0
- Docker Desktop
- Kubernetes enabled in Docker Desktop
- kubectl
- Git

### Clone the Repository

```bash
git clone https://github.com/Malaksorour/SCM-4170.git
cd SCM-4170
```

### Build the Solution

```bash
dotnet build SCM-4170.slnx
```

### Run Tests

```bash
dotnet test SCM-4170.slnx
```

### Run the Services Locally

Start Service B:

```bash
dotnet run --project ServiceB
```

Start Service A in another terminal:

```bash
dotnet run --project ServiceA
```

Configure the required JWT secret and Service B URL through environment variables before running the services.

## Docker Deployment

Build Service B:

```bash
docker build -f ServiceB/Dockerfile -t scm-4170-service-b .
```

Build Service A:

```bash
docker build -f ServiceA/Dockerfile -t scm-4170-service-a .
```

## Kubernetes Deployment

Apply the namespace:

```bash
kubectl apply -f k8s/namespace.yaml
```

Create the JWT Kubernetes Secret using your runtime secret:

```bash
kubectl create secret generic scm-4170-jwt `
  --namespace scm-4170 `
  --from-literal=SCM_JWT_SECRET="$env:SCM_JWT_SECRET"
```

Deploy the services:

```bash
kubectl apply -f k8s/service-b.yaml
kubectl apply -f k8s/service-a.yaml
```

Check the running Pods:

```bash
kubectl get pods -n scm-4170
```

## CI/CD Pipeline

The project includes a local Git post-commit hook that automatically executes:

1. Build and automated tests.
2. Docker image builds.
3. Kubernetes resource application.
4. Deployment restarts.
5. Rollout verification.

Run the pipeline manually:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\ci.ps1
```

Pipeline execution logs are stored in the `logs` directory.

## Testing Results

The automated unit test suite currently includes nine tests covering:

- Valid seat reservations.
- Maximum seat validation.
- Duplicate reservation prevention.
- Invalid resource handling.
- Reservation adjustments.
- Invalid adjustment rejection.
- Seat release.
- Duplicate release prevention.
- Unknown transaction handling.

**Latest recorded result: 9 tests passed, 0 failed.**

The Kubernetes deployment was also verified through authenticated REST requests, including a successful enrolment transaction and an availability update from 4190 to 4187 seats.

## Project Structure

```text
SCM-4170/
│
├── ServiceA/                 # Enrolment Service
│   ├── Controllers/
│   ├── Data/
│   ├── Models/
│   ├── Security/
│   ├── Services/
│   └── Dockerfile
│
├── ServiceB/                 # Seat Capacity Service
│   ├── Data/
│   ├── Protos/
│   ├── Services/
│   └── Dockerfile
│
├── tests/
│   └── SCM4170.Tests/        # Unit tests
│
├── k8s/                      # Kubernetes manifests
├── docs/                     # Documentation and evidence
├── scripts/                  # CI/CD automation
├── logs/                     # Pipeline logs
│
└── SCM-4170.slnx
```

## Security Notes

- JWT secrets must be supplied through environment variables or Kubernetes Secrets.
- Do not commit access tokens, passwords, or secret values.
- Demo credentials are for local development only.

## Repository

GitHub: https://github.com/Malaksorour/SCM-4170

---

**Course:** SCM-4170  
**Project:** Distributed Enrolment Management System  
**Architecture:** Two-Service Distributed System  
**Status:** Implemented and tested locally with Docker and Kubernetes.
