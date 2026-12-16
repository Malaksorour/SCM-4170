$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot
Set-Location $Root

$env:Path += ";C:\Program Files\Docker\Docker\resources\bin"

$LogDir = Join-Path $Root "logs"
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null

$LogFile = Join-Path $LogDir ("ci-" + (Get-Date -Format "yyyyMMdd-HHmmss") + ".log")

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Command
    )

    Write-Host "`n========== $Name ==========" -ForegroundColor Cyan
    & $Command

    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE"
    }

    Write-Host "$Name completed successfully." -ForegroundColor Green
}

$ExitCode = 0
Start-Transcript -Path $LogFile

try {
    Invoke-Step "Build and Test" {
        dotnet test .\SCM-4170.slnx
    }

    Invoke-Step "Build Service B Docker Image" {
        docker build -f .\ServiceB\Dockerfile -t scm-4170-service-b:latest .
    }

    Invoke-Step "Build Service A Docker Image" {
        docker build -f .\ServiceA\Dockerfile -t scm-4170-service-a:latest .
    }

    Invoke-Step "Apply Kubernetes Namespace" {
        kubectl apply -f .\k8s\namespace.yaml
    }

    Invoke-Step "Deploy Service B" {
        kubectl apply -f .\k8s\service-b.yaml
    }

    Invoke-Step "Deploy Service A" {
        kubectl apply -f .\k8s\service-a.yaml
    }

    Invoke-Step "Restart Kubernetes Deployments" {
        kubectl rollout restart deployment/service-b -n scm-4170
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

        kubectl rollout restart deployment/service-a -n scm-4170
    }

    Invoke-Step "Verify Kubernetes Rollouts" {
        kubectl rollout status deployment/service-b -n scm-4170
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

        kubectl rollout status deployment/service-a -n scm-4170
    }

    Write-Host "`nCI/CD pipeline completed successfully!" -ForegroundColor Green
}
catch {
    Write-Host "`nPIPELINE FAILED: $_" -ForegroundColor Red
    $ExitCode = 1
}
finally {
    Stop-Transcript
}

Write-Host "Log saved to: $LogFile"
exit $ExitCode
