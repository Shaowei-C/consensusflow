# ConsensusFlow 一鍵啟動腳本

# 0. 清理舊進程 (防止 Port 占用)
$targetPorts = @(5123, 5124, 5173)
Write-Host "正在檢查並清理舊進程..." -ForegroundColor Yellow
foreach ($p in $targetPorts) {
    $conn = Get-NetTCPConnection -LocalPort $p -ErrorAction SilentlyContinue
    if ($conn) {
        $pidsToKill = $conn.OwningProcess | Select-Object -Unique
        foreach ($tPid in $pidsToKill) {
            if ($tPid -ne $pid) { # 避免關閉自己
                Write-Host "正在關閉佔用 Port $p 的進程 (PID: $tPid)..." -ForegroundColor Gray
                Stop-Process -Id $tPid -Force -ErrorAction SilentlyContinue
            }
        }
    }
}

# 1. 啟動後端 API (Port: 5123)
Write-Host "正在啟動 Backend API..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'd:/2. WorkShop/WEB_CORE/consensusflow/src/ConsensusFlow.Api'; dotnet run --launch-profile http"

# 2. 啟動門戶網站 Portal (Port: 5124)
Write-Host "正在啟動 Portal..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'd:/2. WorkShop/WEB_CORE/consensusflow/src/ConsensusFlow.Portal'; dotnet run --launch-profile http"

# 3. 啟動前端編輯器 Client (Port: 5173)
Write-Host "正在啟動 Frontend Client..." -ForegroundColor Cyan
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'd:/2. WorkShop/WEB_CORE/consensusflow/src/ConsensusFlow.Client'; npm run dev"

Write-Host "`n所有服務已嘗試啟動！" -ForegroundColor Green
Write-Host "------------------------------------"
Write-Host "API:    http://localhost:5123"
Write-Host "Portal: http://localhost:5124"
Write-Host "Client: http://localhost:5173"
Write-Host "------------------------------------"