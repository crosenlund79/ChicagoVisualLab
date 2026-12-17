<#
.SYNOPSIS
  Runs one of the lab's editor methods in batch mode, only when no other Unity project is busy on this machine.
.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Tools/lab.ps1 Chicago.Lab.EditorTools.FigureBaker.Bake
  Exit codes: 0 done, 1 failed, 3 not run (another Unity is working, or the project is open).
#>
param([Parameter(Mandatory = $true)][string]$Method, [int]$TimeoutMinutes = 30)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $root '.frogbox/scripts/FrogBox.Common.ps1')

# An idle Editor is left alone; one that is importing, compiling or building has the machine to itself.
$others = @(Get-Process -Name Unity -ErrorAction SilentlyContinue)
if ($others.Count) {
    $before = ($others | Measure-Object CPU -Sum).Sum
    Start-Sleep -Seconds 4
    $others | ForEach-Object { $_.Refresh() }
    $load = (($others | Measure-Object CPU -Sum).Sum - $before) / 4
    Write-Host ("Other Unity processes: {0}, using {1:N2} cores" -f $others.Count, $load)
    if ($load -gt 1.5) { Write-Host 'NOT RUN: another Unity project is working.'; exit 3 }
}
if (Test-UnityProjectOpen $root) { Write-Host 'NOT RUN: the lab is open in the Editor.'; exit 3 }

$editor = Find-UnityEditor (Get-UnityProjectInfo $root).UnityVersion $null
if (-not $editor.Path) { Write-Host 'NOT RUN: the Unity version is not installed.'; exit 3 }
$logs = Join-Path $root 'Logs/lab'
New-Item -ItemType Directory -Force $logs | Out-Null
$log = Join-Path $logs ("{0}-{1}.log" -f $Method.Split('.')[-1], (Get-Date -Format 'HHmmss'))
$watch = [Diagnostics.Stopwatch]::StartNew()
$code = Invoke-UnityBatch $editor.Path @('-batchmode', '-quit', '-projectPath', $root, '-executeMethod', $Method, '-logFile', $log) $TimeoutMinutes
Write-Host ("{0}: exit {1} after {2:N1} min ({3})" -f $Method, $code, $watch.Elapsed.TotalMinutes, $log)
Get-Content $log | Select-String -Pattern '\[Lab\]|error CS|Exception|Shader error' | Select-Object -First 40 | ForEach-Object { $_.Line }
exit $(if ($code -eq 0) { 0 } else { 1 })
