# NovaWeb WorkHub – DevOps & CI/CD Demo-Projekt (.NET 10)

Dieses Repository bildet den praktischen Referenz-Prototypen für **Aufgabe 1** (*„Implementierung von DevOps für eine Webanwendung“*) im Kurs **DLBSEPDOCD01_D**. Es implementiert die Webanwendung **WorkHub** des fiktiven Fallunternehmens *NovaWeb Solutions GmbH* inklusive automatisierter Tests, Multi-Stage-Containerisierung, Kubernetes-Manifesten (`staging` & `production`) und einer mehrstufigen GitHub-Actions-CI/CD-Pipeline.

---

## Projektstruktur

```text
Demo-Projekt/
├── .github/workflows/ci-cd.yml     # 4-stufige CI/CD-Pipeline (CI -> Trivy/GHCR -> Staging -> Approval -> Prod)
├── k8s/
│   ├── kind-cluster.yaml           # Lokaler 3-Node-Kubernetes-Cluster (Ports 30080 & 30081)
│   ├── base/                       # Deklarative Basismanifeste (RollingUpdate, Health-Probes, Non-Root)
│   └── overlays/                   # Umgebungstrennung via Kustomize (staging: 1 Pod, production: 3 Pods)
├── scripts/
│   ├── deploy-local-kind.ps1       # 1-Klick-Deployment in lokales Kubernetes (für Browser-Screenshots)
│   ├── smoke-test.ps1              # PowerShell-Smoke-Test gegen /health/* und /api/info
│   └── smoke-test.sh               # Bash-Smoke-Test für GitHub Actions
├── src/NovaWeb.WorkHub.Web/        # ASP.NET Core 10 Webanwendung + Dashboard + HealthChecks
├── tests/NovaWeb.WorkHub.Tests/    # NUnit Unit-Tests & WebApplicationFactory Integrationstests
├── Directory.Build.props           # Zentrale Build-Qualitätsregeln (Roslyn Analyzers, WarningsAsErrors)
├── Dockerfile                      # Gehärtetes Multi-Stage-Dockerfile (.NET 10 Alpine, Non-Root-User)
└── docker-compose.yml              # Optionale Schnellvorschau ohne Kubernetes
```