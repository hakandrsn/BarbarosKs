param (
    [string]$ShipId = "YOUR_SHIP_ID_HERE",
    [int]$ItemCode = 101,
    [int]$Quantity = 10,
    [string]$Source = "TestScript",
    [string]$Reason = "Manual Verification"
)

$baseUrl = "http://localhost:5252"
$endpoint = "$baseUrl/api/inventory/add"

$body = @{
    ShipId = $ShipId
    ItemCode = $ItemCode
    Quantity = $Quantity
    Source = $Source
    Reason = $Reason
} | ConvertTo-Json

Write-Host "Sending request to $endpoint"
Write-Host "Body: $body"

try {
    $response = Invoke-RestMethod -Uri $endpoint -Method Post -Body $body -ContentType "application/json" -ErrorAction Stop
    Write-Host "Success!" -ForegroundColor Green
    Write-Host ($response | ConvertTo-Json -Depth 5)
}
catch {
    Write-Host "Error!" -ForegroundColor Red
    Write-Host $_.Exception.Message
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response Body: $responseBody"
    }
}
