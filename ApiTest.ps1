$baseUrl = "http://localhost:5252"
$email = "abysmall@abysmall.com"
$password = "abysmall"
$targetShipId = "65fac332-49c9-4ec0-999d-26e8d58b7be2"


# 1. Login
$loginUrl = "$baseUrl/api/auth/login"
$loginBody = @{
    email = $email
    password = $password
} | ConvertTo-Json

Write-Host "Attempting login to $loginUrl..."
try {
    $loginResponse = Invoke-RestMethod -Uri $loginUrl -Method Post -Body $loginBody -ContentType "application/json"
    
    if ($loginResponse.success) {
        $token = $loginResponse.data.token
        Write-Host "Login Successful! Token received."
        # Write-Host "Token: $token"
    } else {
        Write-Error "Login failed: $($loginResponse.message)"
        exit
    }
} catch {
    Write-Error "Login request failed: $_"
    exit
}

$headers = @{
    Authorization = "Bearer $token"
}

# 2. Get Ships
$shipsUrl = "$baseUrl/api/players/me/ships"
Write-Host "`nGetting ships from $shipsUrl..."
try {
    $shipsResponse = Invoke-RestMethod -Uri $shipsUrl -Method Get -Headers $headers
    
    if ($shipsResponse.success) {
        $ships = $shipsResponse.data
        Write-Host "Found $($ships.Count) ships."
        $ships | Format-Table ShipName, Level, ShipId
        
        if ($targetShipId) {
            $shipId = $targetShipId
            Write-Host "Using specific ShipId: $shipId"
        } else {
            $shipId = $ships[0].shipId
            Write-Host "Using first found ShipId: $shipId"
        }
    } else {
        Write-Error "Failed to get ships: $($shipsResponse.message)"
        exit
    }
} catch {
    $e = $_.Exception
    if ($e.Response) {
        $reader = New-Object System.IO.StreamReader($e.Response.GetResponseStream())
        $errBody = $reader.ReadToEnd()
        Write-Error "Get ships request failed: $($e.Message)"
        Write-Error "Error Body: $errBody"
    } else {
        Write-Error "Get ships request failed: $_"
    }
    exit
}

# 3. Connect (if ship exists)
if ($shipId) {
    $connectUrl = "$baseUrl/api/connection/request"
    $connectBody = @{
        shipId = $shipId
    } | ConvertTo-Json
    
    Write-Host "`nRequesting connection for ShipId: $shipId..."
    try {
        $connectResponse = Invoke-RestMethod -Uri $connectUrl -Method Post -Body $connectBody -ContentType "application/json" -Headers $headers
        
        if ($connectResponse.success) {
            Write-Host "Connection Successful!"
            Write-Host "Server: $($connectResponse.data.serverHost):$($connectResponse.data.serverPort)"
            Write-Host "SessionId: $($connectResponse.data.sessionId)"
        } else {
            Write-Error "Connection failed: $($connectResponse.message)"
        }
    } catch {
         Write-Error "Connection request failed: $_"
    }
}
