# Полная проверка репозитория: сборка, тесты, --smoke, --render. Любой сбой даёт ненулевой код возврата.
# Использование: .\check.ps1 [-Restore] [-Incremental] [-SkipTests] [-SkipRender]
#   -Restore      выполнить restore (первый запуск или нет локальной ленты пакетов); без флага везде --no-restore
#   -Incremental  не пересобирать с нуля (по умолчанию --no-incremental, это самая долгая часть, около минуты)
#   -SkipTests    пропустить dotnet test (около полутора минут)
#   -SkipRender   пропустить --smoke и --render
param([switch]$Restore, [switch]$Incremental, [switch]$SkipTests, [switch]$SkipRender)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Step([string]$name, [scriptblock]$action) {
    Write-Host "== $name"
    & $action
    if ($LASTEXITCODE -ne 0) { Write-Host "СБОЙ: $name (код $LASTEXITCODE)"; exit 1 }
}

[string[]]$restoreFlag = if ($Restore) { @() } else { @('--no-restore') }
[string[]]$buildFlag = if ($Incremental) { @() } else { @('--no-incremental') }
if ($Restore) { Step 'restore' { dotnet restore NardyEngine.sln } }
Step 'build' { dotnet build NardyEngine.sln @restoreFlag -m:1 @buildFlag }

if ($SkipTests) { Write-Host '== test: пропущено (-SkipTests)' }
else {
    # Тесты — по проектам, а не по решению: параллельные сборщики тестов на решении ловят гонку таймаута 60 с в UI-тестах.
    Step 'test: Nardy.Tests' { dotnet test tests/Nardy.Tests/Nardy.Tests.csproj @restoreFlag --no-build -m:1 }
    Step 'test: Nardy.App.Tests' { dotnet test tests/Nardy.App.Tests/Nardy.App.Tests.csproj @restoreFlag --no-build -m:1 }
}

if ($SkipRender) { Write-Host '== smoke/render: пропущено (-SkipRender)' }
else {
    $exe = Join-Path $PSScriptRoot 'src/Nardy.App.Desktop/bin/Debug/net8.0/Nardy.App.Desktop.exe'
    New-Item -ItemType Directory -Force -Path artifacts | Out-Null
    # Desktop собран как WinExe: Start-Process -Wait нужен, чтобы получить настоящий код возврата.
    Write-Host '== smoke'
    $smoke = Start-Process $exe -ArgumentList '--smoke' -Wait -PassThru -NoNewWindow
    if ($smoke.ExitCode -ne 0) { Write-Host "СБОЙ: --smoke (код $($smoke.ExitCode))"; exit 1 }
    Write-Host '== render'
    $png = Join-Path $PSScriptRoot 'artifacts/check.png'
    $render = Start-Process $exe -ArgumentList '--render', $png -Wait -PassThru -NoNewWindow
    if ($render.ExitCode -ne 0 -or -not (Test-Path $png)) { Write-Host "СБОЙ: --render (код $($render.ExitCode))"; exit 1 }
}
Write-Host 'ПРОВЕРКА ПРОЙДЕНА'
