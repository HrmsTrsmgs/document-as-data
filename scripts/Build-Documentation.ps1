#Requires -Version 7.4
<#
.SYNOPSIS
利用者向けガイドと公開APIの静的サイトを生成します。
#>

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet tool restore
    dotnet build src/DocumentAsData.CodeGeneration/DocumentAsData.CodeGeneration.csproj --configuration Release --disable-build-servers -p:CopyLocalLockFileAssemblies=true -p:TreatWarningsAsErrors=true
    dotnet tool run docfx -- docfx.json --warningsAsErrors

    # DocFXの生成元パスを含む管理ファイルは、サイトの閲覧に不要です。
    Remove-Item -LiteralPath 'artifacts/docfx/site/manifest.json'
}
finally {
    Pop-Location
}
