# Gera o BasicCrm.exe, instala em %LOCALAPPDATA%\Programs\BasicCrm, cria o atalho na área de trabalho
# e agenda o backup de hora em hora (ele só roda quando o programa está fechado e já passou o intervalo
# configurado na tela). Os dados ficam onde sempre estiveram, em %LOCALAPPDATA%\BasicCrm.
#
#   ./install.ps1              instala ou atualiza
#   ./install.ps1 -Uninstall   remove programa, atalho e agendamento (os dados ficam)
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\BasicCrm'
$exePath = Join-Path $installDir 'BasicCrm.exe'
$shortcutPath = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Basic CRM.lnk'
$taskName = 'Basic CRM - backup'

function Stop-InstalledApp {
    $running = Get-Process -Name BasicCrm -ErrorAction SilentlyContinue | Where-Object Path -eq $exePath
    if ($running) {
        Write-Host 'Fechando o Basic CRM aberto...'
        $running | Stop-Process -Force
        $running | Wait-Process -Timeout 10 -ErrorAction SilentlyContinue
    }
}

if ($Uninstall) {
    Stop-InstalledApp
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false -ErrorAction SilentlyContinue
    Remove-Item $shortcutPath -ErrorAction SilentlyContinue
    Remove-Item $installDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Basic CRM removido. Os dados continuam em $env:LOCALAPPDATA\BasicCrm."
    return
}

Write-Host 'Gerando o executável...'
dotnet publish "$PSScriptRoot\src\BasicCrm.Host" -p:PublishProfile=win-x64 --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o executável.' }

Stop-InstalledApp
New-Item -ItemType Directory -Force $installDir | Out-Null
Copy-Item "$PSScriptRoot\artifacts\publish\BasicCrm.exe" $exePath -Force

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = $installDir
$shortcut.IconLocation = "$exePath,0"
$shortcut.Description = 'Basic CRM'
$shortcut.Save()

$action = New-ScheduledTaskAction -Execute $exePath -Argument '--backup' -WorkingDirectory $installDir
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Hours 1)
$settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit (New-TimeSpan -Minutes 30) -MultipleInstances IgnoreNew
$principal = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Interactive -RunLevel Limited
Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal `
    -Description 'Backup automático do Basic CRM quando o programa está fechado.' -Force | Out-Null

Write-Host "Pronto. Atalho 'Basic CRM' na área de trabalho; backup agendado de hora em hora."
