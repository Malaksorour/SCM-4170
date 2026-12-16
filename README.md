# SCM-4170 | Distributed Enrolment Management System

A distributed microservices-based enrolment management system built with **ASP.NET Core, REST APIs, gRPC, SOAP 1.1, WebSockets, JWT, Docker, and Kubernetes**.

The system manages course enrolment transactions and seat capacity through two independent services communicating using gRPC.

## Project Overview

The project demonstrates distributed systems concepts through a two-service architecture:

- **Service A – Enrolment Service:** Manages enrolment transactions and exposes REST, SOAP, and WebSocket endpoints. It also handles JWT authentication and authorization.
- **Service B – Seat Capacity Service:** Manages resource capacities and processes seat reservations, adjustments, releases, and availability requests through gRPC.

## Architecture

```text
                 Client Applications
                         |
              REST / SOAP / WebSocket
                         |
                +----------------+
                |    Service A   |
                |   Enrolment    |
                |    Service     |
                +----------------+
                         |
                        gRPC
                         |
                +----------------+
                |    Service B   |
                |  Seat Capacity |
                |    Service     |
                +----------------+
```

## Technologies

| Technology | Purpose |
|---|---|
| C# / .NET 10 | Backend development |
| ASP.NET Core | REST API hosting |
| REST / JSON | Enrolment transaction management |
| Protocol Buffers | gRPC contracts |
| gRPC | Inter-service communication |
| SOAP 1.1 / WSDL | Availability queries |
| WebSockets | Real-time notifications |
| JWT | Authentication and authorization |
| xUnit | Automated unit testing |
| Docker | Containerization |
| Kubernetes | Container orchestration |
| PowerShell | Local CI/CD automation |
| Git / GitHub | Version control |

## Main Features

### 1. REST – Enrolment Management
- Create, retrieve, update, and delete enrolment transactions.
- JSON request and response handling.
- Input validation and appropriate HTTP status codes.
- Prevent duplicate active enrolments for the same team and course.
- Enforce a maximum of five seats per enrolment.
- Communicate with Service B before confirming capacity-related changes.

### 2. gRPC – Seat Capacity Management
- Retrieve resource availability.
- Reserve seats.
- Adjust existing reservations.
- Release reserved seats.
- Reject invalid requests and insufficient capacity.
- Prevent duplicate releases.
- Preserve capacity state when a reservation operation is rejected.

### 3. SOAP 1.1 – Availability Service
- SOAP 1.1 endpoint with WSDL.
- Read-only availability queries.
- Retrieve availability through Service B using gRPC.
- Return SOAP Fault responses for invalid resource IDs.

### 4. WebSockets – Real-Time Notifications
- Persistent WebSocket connections.
- Resource-based subscriptions.
- Subscription acknowledgements and error responses.
- Notifications after transaction creation, updates, and cancellation.
- Notifications include transaction and resource information and remaining capacity.

### 5. JWT – Authentication and Authorization
- Signed JWT access tokens.
- Signature, issuer, audience, and expiration validation.
- Role-based authorization.
- Admin-only update and delete operations.
- JWT authentication for WebSocket connections.
- Runtime-only JWT secret configuration.

### 6. Docker and Kubernetes
- Separate Docker images for Service A and Service B.
- Kubernetes Deployments and Services.
- Dedicated Kubernetes namespace: `scm-4170`.
- Kubernetes Secret for JWT configuration.
- Rolling deployment updates and rollout verification.

### 7. Testing and CI/CD
- Nine xUnit unit tests covering seat capacity business rules.
- Automated solution testing.
- Docker image builds.
- Kubernetes resource application and deployment restarts.
- Rollout verification.
- Local Git post-commit hook that triggers the CI/CD script.
- Pipeline execution logs saved in the `logs` directory.

## Initial Resource Capacities

| Resource ID | Total Capacity |
|---|---:|
| 4170-R1 | 4190 |
| 4170-R2 | 4195 |
| 4170-R3 | 4200 |

## Business Rules

- Maximum of five seats per enrolment.
- One active enrolment per team per course.
- Reservations must reference an existing resource.
- Capacity changes must be validated before transaction updates are confirmed.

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

```powershell
dotnet build .\SCM-4170.slnx
```

### Run Automated Tests

```powershell
dotnet test .\SCM-4170.slnx
```

### Run the Services Locally

Configure the required `SCM_JWT_SECRET` environment variable before starting Service A.

Start Service B:

```powershell
dotnet run --project .\ServiceB
```

Start Service A in another terminal:

```powershell
dotnet run --project .\ServiceA
```

Configure `CAPACITY_SERVICE_URL` if Service B is running at a different address.

## Docker Deployment

Create a Docker network:

```powershell
docker network create scm-4170-network
```

Build Service B:

```powershell
docker build -f .\ServiceB\Dockerfile -t scm-4170-service-b .
```

Build Service A:

```powershell
docker build -f .\ServiceA\Dockerfile -t scm-4170-service-a .
```

Run Service B:

```powershell
docker run -d --name service-b `
  --network scm-4170-network `
  -p 5064:8080 `
  scm-4170-service-b
```

Run Service A:

```powershell
docker run -d --name service-a `
  --network scm-4170-network `
  -p 5224:8080 `
  -e "CAPACITY_SERVICE_URL=http://service-b:8080" `
  -e "SCM_JWT_SECRET=$env:SCM_JWT_SECRET" `
  scm-4170-service-a
```

## Kubernetes Deployment

Ensure the Docker Desktop Kubernetes cluster is running and the JWT secret is available in the environment.

Apply the namespace:

```powershell
kubectl apply -f .\k8s\namespace.yaml
```

Create the Kubernetes Secret:

```powershell
kubectl create secret generic scm-4170-jwt `
  --namespace scm-4170 `
  --from-literal=SCM_JWT_SECRET="$env:SCM_JWT_SECRET"
```

Deploy both services:

```powershell
kubectl apply -f .\k8s\service-b.yaml
kubectl apply -f .\k8s\service-a.yaml
```

Check the running Pods:

```powershell
kubectl get pods -n scm-4170
```

Check deployment status:

```powershell
kubectl rollout status deployment/service-b -n scm-4170
kubectl rollout status deployment/service-a -n scm-4170
```

## CI/CD Pipeline

The project includes a local Git post-commit hook that automatically executes `scripts/ci.ps1` after a successful commit.

The pipeline performs:

1. .NET build and automated tests.
2. Docker image builds for both services.
3. Kubernetes resource application.
4. Deployment restarts.
5. Rollout verification.

Run the pipeline manually:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\ci.ps1
```

To enable the post-commit hook in a fresh clone, create `.git/hooks/post-commit` with:

```sh
#!/bin/sh
REPO_DIR="$(git rev-parse --show-toplevel)"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$REPO_DIR/scripts/ci.ps1"
```

Pipeline logs are saved in the `logs` directory, which is excluded from Git.

## Testing Results

### Automated Unit Tests

The xUnit test suite currently includes nine tests covering:

- Valid seat reservations.
- Maximum seat validation.
- Duplicate reservation prevention.
- Invalid resource handling.
- Reservation adjustments.
- Invalid adjustment rejection.
- Seat release.
- Duplicate release prevention.
- Unknown transaction handling.

**Latest recorded result: 9 passed, 0 failed.**

### Additional Manual Verification

The following scenarios were also manually verified during development:

- REST authentication and authorization, including unauthorized and forbidden responses.
- SOAP availability response and invalid-resource SOAP Fault.
- WebSocket subscription acknowledgement and invalid subscription handling.
- WebSocket notifications for create, update, and cancel operations.
- Docker-based REST enrolment and capacity reservation.
- Kubernetes-based authenticated REST requests and Service A-to-Service B gRPC communication.
- Kubernetes rolling deployment and rollout verification.

Supporting SOAP and WebSocket screenshots are available in the `docs` directory.

## Project Structure

```text
SCM-4170/
|
|-- ServiceA/
|   |-- Data/
|   |-- Models/
|   |-- Security/
|   |-- Services/
|   |-- Soap/
|   |   |-- Models/
|   |   |-- Services/
|   |-- Dockerfile
|   |-- Program.cs
|
|-- ServiceB/
|   |-- Data/
|   |-- Protos/
|   |-- Services/
|   |-- Dockerfile
|   |-- Program.cs
|
|-- tests/
|   |-- SCM4170.Tests/
|
|-- k8s/
|   |-- namespace.yaml
|   |-- service-a.yaml
|   |-- service-b.yaml
|
|-- docs/
|   |-- CI-CD.md
|   |-- SOAP evidence
|   |-- WebSocket evidence
|
|-- scripts/
|   |-- ci.ps1
|
|-- assignment-config.json
|-- SCM-4170.slnx
|-- README.md
```

## Security Notes

- JWT secrets must be supplied through environment variables or Kubernetes Secrets.
- Do not commit access tokens, passwords, or secret values.
- Demo credentials are for local development only.
- SOAP and gRPC endpoints are intended for internal development communication.

## Repository

GitHub: https://github.com/Malaksorour/SCM-4170

---

**Course:** SCM-4170  
**Project:** Distributed Enrolment Management System  
**Architecture:** Two-Service Distributed System  
**Status:** Implemented and tested locally with Docker and Kubernetes.