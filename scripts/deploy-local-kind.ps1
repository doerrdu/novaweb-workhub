param(
    [string]$VersionTag = "1.0.1-local"
)

$ErrorActionPreference = "Stop"
$ImageName = "novaweb-workhub:$VersionTag"

Write-Host "1/5 Baue Multi-Stage Docker-Image ($ImageName)..." -ForegroundColor Cyan
docker build --build-arg APP_VERSION=$VersionTag -t $ImageName .

$prevErrorAction = $ErrorActionPreference
$ErrorActionPreference = "Continue"
$existingClusters = kind get clusters 2>$null
$ErrorActionPreference = $prevErrorAction
if ($existingClusters -notcontains "workhub") {
    Write-Host "2/5 Erstelle lokalen Multi-Node-Kubernetes-Cluster 'workhub' mit kind..." -ForegroundColor Cyan
    kind create cluster --name workhub --config k8s/kind-cluster.yaml
} else {
    Write-Host "2/5 Lokaler kind-Cluster 'workhub' existiert bereits." -ForegroundColor Cyan
}

Write-Host "3/5 Lade Image ($ImageName) in den kind-Cluster..." -ForegroundColor Cyan
kind load docker-image $ImageName --name workhub

Write-Host "4/5 Rolle Anwendung in STAGING (Port 30080) und PRODUCTION (Port 30081, 3 Replikate) aus..." -ForegroundColor Cyan
kubectl apply -k k8s/overlays/staging
kubectl set image deployment/workhub-web workhub-web=$ImageName -n workhub-staging
kubectl set env deployment/workhub-web APP_VERSION=$VersionTag -n workhub-staging
kubectl rollout status deployment/workhub-web -n workhub-staging --timeout=120s

kubectl apply -k k8s/overlays/production
kubectl set image deployment/workhub-web workhub-web=$ImageName -n workhub-production
kubectl set env deployment/workhub-web APP_VERSION=$VersionTag -n workhub-production
kubectl rollout status deployment/workhub-web -n workhub-production --timeout=120s

Write-Host "5/5 Führe Smoke-Tests gegen beide Umgebungen aus..." -ForegroundColor Cyan
& "$PSScriptRoot/smoke-test.ps1" -BaseUrl "http://localhost:30080" -ExpectedEnvironment "STAGING"
& "$PSScriptRoot/smoke-test.ps1" -BaseUrl "http://localhost:30081" -ExpectedEnvironment "PRODUCTION"

Write-Host "`nFertig! Öffne im Browser:" -ForegroundColor Green
Write-Host "  -> STAGING:    http://localhost:30080"
Write-Host "  -> PRODUCTION: http://localhost:30081"
Write-Host "`nAktive Pods im Production-Cluster:" -ForegroundColor Yellow
kubectl get pods -n workhub-production -o wide
