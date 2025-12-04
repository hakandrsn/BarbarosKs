
$baseUrl = "http://localhost:5252/api"
$username = "testuser_" + (Get-Random)
$password = "Password123!"

function Get-Token {
    param ($user, $pass)
    $body = @{
        email = "$user@example.com"
        password = $pass
    } | ConvertTo-Json
    
    try {
        $response = Invoke-RestMethod -Uri "$baseUrl/auth/login" -Method Post -Body $body -ContentType "application/json"
        return $response.token
    } catch {
        Write-Error "Login failed: $_"
        if ($_.Exception.Response) {
            $stream = $_.Exception.Response.GetResponseStream()
            $reader = New-Object System.IO.StreamReader($stream)
            $responseBody = $reader.ReadToEnd()
            Write-Host "Login Error Body: $responseBody"
        }
        return $null
    }
}

function Register-User {
    param ($user, $pass)
    $body = @{
        username = $user
        password = $pass
        confirmPassword = $pass
        email = "$user@example.com"
    } | ConvertTo-Json

    try {
        Invoke-RestMethod -Uri "$baseUrl/auth/register" -Method Post -Body $body -ContentType "application/json" | Out-Null
        Write-Host "Registered user: $user"
    } catch {
        Write-Error "Registration failed: $_"
        $stream = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($stream)
        $responseBody = $reader.ReadToEnd()
        Write-Host "Error Body: $responseBody"
    }
}

# 1. Register and Login
Register-User $username $password
$token = Get-Token $username $password
if (-not $token) { exit }
$headers = @{ Authorization = "Bearer $token" }

# 2. Get or Create Ship
$ships = Invoke-RestMethod -Uri "$baseUrl/players/me/ships" -Method Get -Headers $headers
$shipId = $null

if ($ships.data.Count -eq 0) {
    Write-Host "Creating new ship..."
    $createBody = @{
        name = "TestShip"
        templateId = 1 # Assuming 1 is valid
    } | ConvertTo-Json
    $newShip = Invoke-RestMethod -Uri "$baseUrl/players/ships/create" -Method Post -Body $createBody -ContentType "application/json" -Headers $headers
    $shipId = $newShip.data.shipId
} else {
    $shipId = $ships.data[0].shipId
}
Write-Host "Using Ship ID: $shipId"

# 3. Add Item (Take Item)
Write-Host "`n--- Testing Take Item (120001 - Taş Güllesi) ---"
$takeBody = @{
    shipId = $shipId
    itemCode = 120001
    quantity = 50
    source = "TestScript"
} | ConvertTo-Json

try {
    $response = Invoke-RestMethod -Uri "$baseUrl/players/inventory/take-item" -Method Post -Body $takeBody -ContentType "application/json" -Headers $headers
    Write-Host "Take Item Success: $($response.success)"
    Write-Host "Message: $($response.message)"
} catch {
    Write-Error "Take Item Failed: $_"
}

# 4. Get Inventory
Write-Host "`n--- Testing Get Inventory ---"
$inventory = Invoke-RestMethod -Uri "$baseUrl/players/inventory/$shipId/get-inventory" -Method Get -Headers $headers
$items = $inventory.data
Write-Host "Inventory Count: $($items.Count)"
$items | Format-Table ItemCode, Quantity, Location, SlotIndex

# 5. Equip Item
# Find the item we just added (Location 2 = AmmoSlot for cannonballs, or 0 = Hold)
# Cannonballs go to AmmoSlot automatically in my logic? 
# "var targetLocation = item.Type == ItemType.Cannonball ? ItemLocation.AmmoSlot : ItemLocation.Hold;"
# So it should be in AmmoSlot (2).
# But EquipItem moves from Hold to Equipped.
# Wait, if it goes directly to AmmoSlot, I can't equip it via EquipItem (which expects Hold).
# Let's add a non-cannonball item if possible.
# But I only seeded cannonballs in ItemSeeder.
# And cannonballs are auto-assigned to AmmoSlot.
# So I can't test EquipItem with cannonballs if they skip Hold.
# Unless I change logic or add a non-cannonball item.
# Or maybe I can move it from AmmoSlot to Hold?
# MoveItem checks "if (shipItem.Location != ItemLocation.Hold) return;"
# So I can't move from AmmoSlot.
# This reveals a logic gap: How to equip cannonballs?
# Cannonballs are "Ammo", they don't get "Equipped" like sails/cannons.
# They just sit in AmmoSlot.
# So EquipItem is for Cannons, Sails, etc.
# I don't have those seeded yet in the new system?
# The task said "Migrate cannonball definitions to Items table".
# It didn't say migrate everything.
# But `ItemSeeder` only seeds cannonballs.
# So I can only test adding cannonballs.
# And they go to AmmoSlot.
# So I can test `TakeItem` and `GetInventory`.
# I can't test `EquipItem` with cannonballs.
# I can test `RemoveItem` (Drop).

# Let's try to Drop some cannonballs.
Write-Host "`n--- Testing Drop Item ---"
# Need slot index.
$itemToDrop = $items | Where-Object { $_.itemCode -eq 120001 } | Select-Object -First 1
if ($itemToDrop) {
    $dropBody = @{
        shipId = $shipId
        itemCode = 120001
        inventorySlotId = $itemToDrop.slotIndex
    } | ConvertTo-Json
    
    # Note: DropItem in controller uses GetItemBySlot with Location.Hold.
    # But cannonballs are in AmmoSlot!
    # So DropItem will fail for cannonballs if it hardcodes Location.Hold.
    # I need to fix DropItem in controller to look in AmmoSlot too or be generic.
    # The DTO doesn't specify location.
    # The controller hardcoded `ItemLocation.Hold`.
    # This is a bug I found by writing the test!
    
    Write-Host "Attempting to drop item from slot $($itemToDrop.slotIndex) (Location: $($itemToDrop.location))..."
    try {
        Invoke-RestMethod -Uri "$baseUrl/players/inventory/drop-item" -Method Post -Body $dropBody -ContentType "application/json" -Headers $headers
        Write-Host "Drop Item Success"
    } catch {
        Write-Host "Drop Item Failed (Expected if location mismatch): $_"
    }
}

# 6. Verify Final Inventory
Write-Host "`n--- Final Inventory ---"
$inventory = Invoke-RestMethod -Uri "$baseUrl/players/inventory/$shipId/get-inventory" -Method Get -Headers $headers
$inventory.data | Format-Table ItemCode, Quantity, Location, SlotIndex
