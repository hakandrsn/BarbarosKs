$ErrorActionPreference = "Stop"

Write-Host "Starting WebAPI to perform cleanup..."
$apiProcess = Start-Process -FilePath "dotnet" -ArgumentList "run --project BarbarosKs.WebAPI\BarbarosKs.WebAPI.csproj" -PassThru -NoNewWindow

# Wait for API to start (simple sleep for now, could be better with a health check loop)
Write-Host "Waiting for API to initialize (15 seconds)..."
Start-Sleep -Seconds 15

try {
    Write-Host "Calling Cleanup Endpoint..."
    $response = Invoke-RestMethod -Uri "http://localhost:5252/api/system/cleanup-inventory" -Method Post
    Write-Host "Cleanup Result: $($response | ConvertTo-Json -Depth 5)"
}
catch {
    Write-Host "Error calling cleanup endpoint: $_"
    # Don't exit, try to kill process anyway
}

Write-Host "Stopping WebAPI..."
Stop-Process -Id $apiProcess.Id -Force
Start-Sleep -Seconds 2

Write-Host "Applying Database Migration..."
dotnet ef database update --project BarbarosKs.Infrastructure

Write-Host "Done!"
