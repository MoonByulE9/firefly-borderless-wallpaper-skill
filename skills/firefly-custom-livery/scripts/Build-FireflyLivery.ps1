<#
.SYNOPSIS
    Compile and run a custom NIO firefly livery C# script alongside FireflyLiveryCore.cs.
.EXAMPLE
    .\Build-FireflyLivery.ps1 -SourceCs .\MyLivery.cs -EntryType MyFireflyLivery
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$SourceCs,

    [string]$EntryType = 'MyFireflyLivery',

    [string]$CoreCs = '',

    [string[]]$ExtraArgs = @()
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($CoreCs)) {
    $CoreCs = Join-Path $PSScriptRoot '..\resources\FireflyLiveryCore.cs'
}
$corePath = (Resolve-Path $CoreCs).Path
$srcPath  = (Resolve-Path $SourceCs).Path

Add-Type -Path @($corePath, $srcPath) -ReferencedAssemblies System.Drawing
$allArgs = @()
if ($ExtraArgs) {
    foreach ($item in $ExtraArgs) {
        if ($item -and $item.Contains(',') -and -not (Test-Path -LiteralPath $item)) {
            $allArgs += $item.Split(',')
        } else {
            $allArgs += $item
        }
    }
}
if ($args) { $allArgs += ($args | ForEach-Object { [string]$_ }) }
$targetType = $EntryType -as [type]
if (-not $targetType) { throw "EntryType '$EntryType' not found after compilation." }
$mainMethod = $targetType.GetMethod('Main', [System.Reflection.BindingFlags]'Public,NonPublic,Static')
if (-not $mainMethod) { throw "Static Main method not found on '$EntryType'." }
if ($mainMethod.GetParameters().Length -eq 0) {
    $null = $mainMethod.Invoke($null, $null)
} else {
    $null = $mainMethod.Invoke($null, @(,[string[]]$allArgs))
}
