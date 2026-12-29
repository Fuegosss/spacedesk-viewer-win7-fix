# Instala SpacedeskViewerFix: compila el programa con el compilador incluido en Windows y crea la tarea de inicio.
$ErrorActionPreference = 'Stop'
$dir  = Join-Path $env:ProgramFiles 'SpacedeskViewerFix'
$exe  = Join-Path $dir 'SpacedeskViewerFix.exe'
$task = 'Spacedesk Viewer Fix'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

function Stop-SpacedeskViewerFix {
    if (Test-Path -LiteralPath $exe) {
        Start-Process -FilePath $exe -ArgumentList '/salir' -Wait
        Start-Sleep -Milliseconds 1200
    }
    Get-Process -Name 'SpacedeskViewerFix' -ErrorAction SilentlyContinue |
        Where-Object { $_.Path -eq $exe } | Stop-Process -Force
    Start-Sleep -Milliseconds 300
}

try {
    $csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
             "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") |
           Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $csc) { throw 'No se encontro .NET Framework 4 en este equipo.' }

    Write-Host '1/4  Cerrando una version anterior, si existe...'
    Stop-SpacedeskViewerFix

    Write-Host '2/4  Creando el programa...'
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    $src = Join-Path $dir 'SpacedeskViewerFix.cs'
    Copy-Item -LiteralPath (Join-Path $here 'SpacedeskViewerFix.cs') -Destination $src -Force
    $out = & $csc /nologo /target:winexe /optimize+ "/out:$exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll $src
    if ($LASTEXITCODE -ne 0) { throw ("Error al compilar:`r`n" + ($out -join "`r`n")) }

    Write-Host '3/4  Creando la tarea de inicio automatico...'
    $xml = [IO.File]::ReadAllText((Join-Path $here "tarea.xml")).Replace('__EXE__', [Security.SecurityElement]::Escape($exe))
    if (Get-Command Register-ScheduledTask -ErrorAction SilentlyContinue) {
        Register-ScheduledTask -TaskName $task -Xml $xml -Force | Out-Null
    } else {
        # Windows 7 no tiene esos comandos: se usa schtasks.
        $tmp = Join-Path $dir "tarea.xml"
        [IO.File]::WriteAllText($tmp, $xml, [Text.Encoding]::Unicode)
        cmd /c "schtasks /Create /TN `"$task`" /XML `"$tmp`" /F >nul 2>&1"
        $code = $LASTEXITCODE
        Remove-Item -LiteralPath $tmp -Force
        if ($code -ne 0) { throw "No se pudo crear la tarea de inicio." }
    }

    Write-Host '4/4  Iniciando...'
    cmd /c "schtasks /Run /TN `"$task`" >nul 2>&1"
    $ok = $false
    foreach ($i in 1..10) {
        Start-Sleep -Milliseconds 500
        if (Get-Process -Name 'SpacedeskViewerFix' -ErrorAction SilentlyContinue) { $ok = $true; break }
    }
    if (-not $ok) { throw 'La tarea se creo, pero el programa no arranco. Reinicia el equipo y revisa si aparece el icono del escudo.' }

    Write-Host ''
    Write-Host 'LISTO. SpacedeskViewerFix esta funcionando y arrancara solo con Windows.' -ForegroundColor Green
    Write-Host "Registro: $dir\registro.txt"
    exit 0
} catch {
    Write-Host ''
    Write-Host ('ERROR: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
