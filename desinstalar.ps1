# Quita la tarea de inicio y los archivos que creo SpacedeskViewerFix.
$ErrorActionPreference = 'Stop'
$dir  = Join-Path $env:ProgramFiles 'SpacedeskViewerFix'
$exe  = Join-Path $dir 'SpacedeskViewerFix.exe'
$task = 'Spacedesk Viewer Fix'
try {
    if (Test-Path -LiteralPath $exe) {
        Start-Process -FilePath $exe -ArgumentList '/salir' -Wait
        Start-Sleep -Milliseconds 1200
    }
    cmd /c "schtasks /Delete /TN `"$task`" /F >nul 2>&1"
    Get-Process -Name 'SpacedeskViewerFix' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $exe } | Stop-Process -Force
    Start-Sleep -Milliseconds 500
    foreach ($f in 'SpacedeskViewerFix.exe', 'SpacedeskViewerFix.cs', 'registro.txt', 'registro-anterior.txt') {
        $p = Join-Path $dir $f
        if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force }
    }
    if ((Test-Path -LiteralPath $dir) -and -not (Get-ChildItem -LiteralPath $dir -Force)) { Remove-Item -LiteralPath $dir }
    Write-Host 'SpacedeskViewerFix se ha desinstalado.' -ForegroundColor Green
    exit 0
} catch {
    Write-Host ('ERROR: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
