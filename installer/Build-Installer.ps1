param(
    [string]$Version = '0.1.0',
    [string]$Compiler = 'ISCC.exe',
    [string]$DotNet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path (Join-Path $root 'bin') ([Guid]::NewGuid().ToString('N'))
& $DotNet publish (Join-Path $root 'Better-controller.csproj') -c Release -r win-x64 --self-contained true "-p:Version=$Version" -p:DebugType=None -o $publishDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$assets = Get-Content (Join-Path $root 'obj/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
$noticeDir = New-Item -ItemType Directory -Path (Join-Path $publishDir 'licenses')
foreach ($library in $assets.libraries.Values) {
    if ($library.type -ne 'package' -or $library.path -notmatch '^sdl3-cs\.windows/') {
        continue
    }

    $packageFolder = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $library.path } |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    foreach ($notice in $library.files | Where-Object { $_ -match '(^|/)(license(\.txt)?|third-party-notices\.txt)$' }) {
        $noticeName = ($library.path + '/' + $notice) -replace '[/\\]', '-'
        Copy-Item -LiteralPath (Join-Path $packageFolder $notice) -Destination (Join-Path $noticeDir.FullName $noticeName)
    }
}
foreach ($framework in (Get-Content (Join-Path $publishDir 'Better-controller.runtimeconfig.json') -Raw |
    ConvertFrom-Json).runtimeOptions.includedFrameworks) {
    $runtimePath = "$($framework.name.ToLowerInvariant()).runtime.win-x64/$($framework.version)"
    $packageFolder = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $runtimePath } |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    foreach ($notice in (Get-ChildItem -LiteralPath $packageFolder -File | Where-Object { $_.Name -match '^(license(\.txt)?|third-party-notices\.txt)$' })) {
        Copy-Item -LiteralPath $notice.FullName -Destination (Join-Path $noticeDir.FullName "$($framework.name)-$($notice.Name)")
    }
}

& $Compiler /Qp "/DAppVersion=$Version" "/DPublishDir=$publishDir" (Join-Path $PSScriptRoot 'Better-controller.iss')
exit $LASTEXITCODE
