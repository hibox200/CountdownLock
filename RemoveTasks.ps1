$ErrorActionPreference = 'SilentlyContinue'

$exeFile = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.exe' |
    Where-Object { $_.Name -notlike 'unins*.exe' } |
    Select-Object -First 1
if ($null -ne $exeFile) {
    Get-Process -Name $exeFile.BaseName | Stop-Process -Force
}
Unregister-ScheduledTask -TaskName 'CountdownLock' -Confirm:$false
