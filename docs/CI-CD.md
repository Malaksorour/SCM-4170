# CI/CD Pipeline

The project uses a local Git post-commit hook to trigger the CI/CD pipeline automatically.

The pipeline performs:
1. .NET build and unit tests.
2. Docker image builds for Service A and Service B.
3. Kubernetes deployment updates.
4. Rolling restart and rollout verification.

Pipeline logs are saved in the logs directory.
