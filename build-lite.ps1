param([string]$Output=(Join-Path (Split-Path $PSScriptRoot -Parent) 'lite-1.1.0'))
$ErrorActionPreference='Stop'
& "$PSScriptRoot\src\build-lite-native.ps1" -Output $Output