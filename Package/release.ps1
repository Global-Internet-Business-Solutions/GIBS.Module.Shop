param(
    [Parameter(Mandatory = $true)][string]$TargetFramework,
    [Parameter(Mandatory = $true)][string]$ProjectName
)

$ErrorActionPreference = 'Stop'
if ($ProjectName -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]*$') {
    throw 'Invalid package project name.'
}

$nuget = Join-Path $PSScriptRoot '..\..\oqtane.framework\Oqtane.Package\nuget.exe'
$destination = Join-Path $PSScriptRoot '..\..\oqtane.framework\Oqtane.Server\Packages'
$staging = Join-Path ([IO.Path]::GetTempPath()) ('shop-package-' + [guid]::NewGuid().ToString('N'))

try {
    New-Item -ItemType Directory -Path $staging | Out-Null
    Push-Location $PSScriptRoot
    try {
        & $nuget pack "$ProjectName.nuspec" -Properties "targetframework=$TargetFramework;projectname=$ProjectName" -OutputDirectory $staging -NonInteractive
        if ($LASTEXITCODE -ne 0) { throw "NuGet pack failed with exit code $LASTEXITCODE." }
    }
    finally { Pop-Location }

    $packages = @(Get-ChildItem -LiteralPath $staging -Filter '*.nupkg' -File)
    if ($packages.Count -ne 1) { throw 'NuGet did not produce exactly one release package.' }
    if (-not (Test-Path -LiteralPath $destination -PathType Container)) { throw "Package deployment directory not found: $destination" }
    Copy-Item -LiteralPath $packages[0].FullName -Destination (Join-Path $PSScriptRoot $packages[0].Name) -Force
    Copy-Item -LiteralPath $packages[0].FullName -Destination (Join-Path $destination $packages[0].Name) -Force
    Write-Output "Created and deployed $($packages[0].Name)"
}
finally {
    if (Test-Path -LiteralPath $staging) {
        Get-ChildItem -LiteralPath $staging -File -Force | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
        Remove-Item -LiteralPath $staging -Force
    }
}
