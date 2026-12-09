#Requires -Version 5.1
[CmdletBinding()]
param([switch]$Package)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The Windows x64 .NET Framework compiler was not found.'
}

$wpf = Join-Path $framework 'WPF'
$references = @(
    'PresentationCore.dll'
    'PresentationFramework.dll'
    'WindowsBase.dll'
    'UIAutomationClient.dll'
    'UIAutomationTypes.dll'
) | ForEach-Object { '/reference:' + (Join-Path $wpf $_) }
$references += @(
    '/reference:System.Xaml.dll'
    '/reference:System.Windows.Forms.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.Xml.Linq.dll'
)

$assets = Join-Path $PSScriptRoot 'assets'
$icon = Join-Path $assets 'LiveCaptionsAPlus.ico'
$logo = Join-Path $assets 'LiveCaptionsAPlus.png'
$output = Join-Path $PSScriptRoot 'dist'
[void][IO.Directory]::CreateDirectory($output)
$binary = Join-Path $output 'LiveCaptionsAPlus.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File |
    Sort-Object Name | ForEach-Object FullName)
$options = @(
    '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/warn:4', '/warnaserror+', '/utf8output', '/codepage:65001'
    ('/out:' + $binary)
    ('/win32icon:' + $icon)
    ('/resource:' + $logo + ',LiveCaptionsAPlus.png')
)

& $compiler @options @references @sources
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed with exit code $LASTEXITCODE." }
Write-Output $binary

if ($Package) {
    $version = (Get-Item -LiteralPath $binary).VersionInfo.ProductVersion
    $archive = Join-Path $output "LiveCaptionsAPlus-v$version-win-x64.zip"
    $docs = @((Join-Path $PSScriptRoot 'README.md'), (Join-Path $PSScriptRoot 'README.en.md'))
    Compress-Archive -LiteralPath (@($binary, $assets) + $docs) -DestinationPath $archive -CompressionLevel Optimal -Force

    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    $checksum = $archive + '.sha256'
    Set-Content -LiteralPath $checksum -Value ($hash + '  ' + [IO.Path]::GetFileName($archive)) -Encoding Ascii
    Write-Output $archive
    Write-Output $checksum
}
