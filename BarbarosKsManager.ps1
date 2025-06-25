# BarbarosKs MMO Yönetim Script'i

param (
    [Parameter(Position=0)]
    [ValidateSet('start', 'stop', 'status', 'restart')]
    [string]$Command = 'status',

    [Parameter()]
    [ValidateSet('all', 'gameserver', 'webapi')]
    [string]$Service = 'all',

    [switch]$NoBrowser
)

$webApiPath = Join-Path $PSScriptRoot "BarbarosKs.WebAPI"
$gameServerPath = Join-Path $PSScriptRoot "BarbarosKs.GameServer"

$webApiProcess = $null
$gameServerProcess = $null

# Process durumlarını kontrol etme fonksiyonu
function Get-ServiceStatus {
    $webApiRunning = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*BarbarosKs.WebAPI.dll*" }
    $gameServerRunning = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*BarbarosKs.GameServer.dll*" }

    return @{
        WebApi = if ($webApiRunning) { $true } else { $false }
        GameServer = if ($gameServerRunning) { $true } else { $false }
    }
}

# Servisleri başlatma fonksiyonu
function Start-Services {
    param (
        [string]$ServiceType
    )

    $status = Get-ServiceStatus

    if ($ServiceType -eq "all" -or $ServiceType -eq "webapi") {
        if (-not $status.WebApi) {
            Write-Host "WebAPI başlatılıyor..." -ForegroundColor Yellow
            $script:webApiProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $webApiPath -PassThru -WindowStyle Minimized

            if (-not $NoBrowser) {
                Start-Sleep -Seconds 5
                Start-Process "http://localhost:5000/swagger"
            }

            Write-Host "WebAPI başlatıldı. (PID: $($webApiProcess.Id))" -ForegroundColor Green
        } else {
            Write-Host "WebAPI zaten çalışıyor." -ForegroundColor Cyan
        }
    }

    if ($ServiceType -eq "all" -or $ServiceType -eq "gameserver") {
        if (-not $status.GameServer) {
            Write-Host "Game Server başlatılıyor..." -ForegroundColor Yellow
            $script:gameServerProcess = Start-Process -FilePath "dotnet" -ArgumentList "run" -WorkingDirectory $gameServerPath -PassThru -WindowStyle Minimized
            Write-Host "Game Server başlatıldı. (PID: $($gameServerProcess.Id))" -ForegroundColor Green
        } else {
            Write-Host "Game Server zaten çalışıyor." -ForegroundColor Cyan
        }
    }
}

# Servisleri durdurma fonksiyonu
function Stop-Services {
    param (
        [string]$ServiceType
    )

    if ($ServiceType -eq "all" -or $ServiceType -eq "webapi") {
        $webApiRunning = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*BarbarosKs.WebAPI.dll*" }
        if ($webApiRunning) {
            Write-Host "WebAPI durduruluyor..." -ForegroundColor Yellow
            $webApiRunning | Stop-Process -Force
            Write-Host "WebAPI durduruldu." -ForegroundColor Green
        } else {
            Write-Host "WebAPI zaten durdurulmuş." -ForegroundColor Cyan
        }
    }

    if ($ServiceType -eq "all" -or $ServiceType -eq "gameserver") {
        $gameServerRunning = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*BarbarosKs.GameServer.dll*" }
        if ($gameServerRunning) {
            Write-Host "Game Server durduruluyor..." -ForegroundColor Yellow
            $gameServerRunning | Stop-Process -Force
            Write-Host "Game Server durduruldu." -ForegroundColor Green
        } else {
            Write-Host "Game Server zaten durdurulmuş." -ForegroundColor Cyan
        }
    }
}

# Servis durumlarını görüntüleme fonksiyonu
function Show-Status {
    $status = Get-ServiceStatus

    Write-Host "\n============= BarbarosKs MMO Durum ===============" -ForegroundColor Cyan

    if ($status.WebApi) {
        Write-Host "WebAPI: " -NoNewline
        Write-Host "ÇALIŞIYOR" -ForegroundColor Green
        Write-Host "Erişim URL: http://localhost:5000/swagger"
    } else {
        Write-Host "WebAPI: " -NoNewline
        Write-Host "DURDURULDU" -ForegroundColor Red
    }

    if ($status.GameServer) {
        Write-Host "Game Server: " -NoNewline
        Write-Host "ÇALIŞIYOR" -ForegroundColor Green
        Write-Host "Port: 8081"
    } else {
        Write-Host "Game Server: " -NoNewline
        Write-Host "DURDURULDU" -ForegroundColor Red
    }

    Write-Host "================================================" -ForegroundColor Cyan
}

# Ana komut işleme mantığı
switch ($Command) {
    "start" {
        Write-Host "Servisler başlatılıyor..." -ForegroundColor Cyan
        Start-Services -ServiceType $Service
        Show-Status
    }
    "stop" {
        Write-Host "Servisler durduruluyor..." -ForegroundColor Cyan
        Stop-Services -ServiceType $Service
        Show-Status
    }
    "restart" {
        Write-Host "Servisler yeniden başlatılıyor..." -ForegroundColor Cyan
        Stop-Services -ServiceType $Service
        Start-Sleep -Seconds 2
        Start-Services -ServiceType $Service
        Show-Status
    }
    "status" {
        Show-Status
    }
}
