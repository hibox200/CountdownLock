$ErrorActionPreference = 'Stop'

$taskName = 'CountdownLock'
$exeFile = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.exe' |
    Where-Object { $_.Name -notlike 'unins*.exe' } |
    Select-Object -First 1
if ($null -eq $exeFile) { throw 'Application executable not found.' }
$exePath = $exeFile.FullName
$identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name

$action = New-ScheduledTaskAction -Execute $exePath -WorkingDirectory $PSScriptRoot
$principal = New-ScheduledTaskPrincipal -UserId $identity -LogonType Interactive -RunLevel Limited
$settings = New-ScheduledTaskSettingsSet -MultipleInstances Parallel -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)

$logonTrigger = New-ScheduledTaskTrigger -AtLogOn
$logonTrigger.UserId = $identity

$triggerClass = Get-CimClass -ClassName MSFT_TaskSessionStateChangeTrigger -Namespace 'Root/Microsoft/Windows/TaskScheduler'
$unlockTrigger = New-CimInstance -CimClass $triggerClass -ClientOnly
$unlockTrigger.Enabled = $true
$unlockTrigger.StateChange = 8
$unlockTrigger.UserId = $identity

Register-ScheduledTask -TaskName $taskName -Action $action -Trigger @($logonTrigger, $unlockTrigger) -Principal $principal -Settings $settings -Description 'CountdownLock auto start on logon and session unlock' -Force | Out-Null
