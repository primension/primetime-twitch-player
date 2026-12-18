#requires -Version 5.1
<#
.SYNOPSIS
Builds Primetime Twitch Player into .\dist using the C# compiler that ships with .NET Framework 4.x.

.DESCRIPTION
The app has no installer and no third-party runtime besides the Microsoft Edge WebView2 Runtime,
which is already part of Windows 10/11. The WebView2 SDK is downloaded once from NuGet and cached
in .\.build\packages.
#>
param(
    [switch]$Clean,
    [string]$OutDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$exeName = 'PrimetimeTwitchPlayer.exe'
$webView2Version = '1.0.4402.50'
$buildDir = Join-Path $root '.build'
$packagesDir = Join-Path $buildDir 'packages'
$pkgDir = Join-Path $packagesDir 'webview2'
$distDir = if ($OutDir) { [System.IO.Path]::GetFullPath($OutDir) } else { Join-Path $root 'dist' }

if ($Clean) {
    if (Test-Path (Join-Path $buildDir 'obj')) { Remove-Item (Join-Path $buildDir 'obj') -Recurse -Force }
    if (Test-Path $distDir) { Remove-Item $distDir -Recurse -Force }
}

$coreDll = Join-Path $pkgDir 'lib\net462\Microsoft.Web.WebView2.Core.dll'
if (-not (Test-Path $coreDll)) {
    Write-Host "Downloading Microsoft.Web.WebView2 $webView2Version from NuGet..."
    New-Item -ItemType Directory -Force -Path $packagesDir | Out-Null
    $nupkg = Join-Path $packagesDir "microsoft.web.webview2.$webView2Version.nupkg"
    $zip = Join-Path $packagesDir "microsoft.web.webview2.$webView2Version.zip"
    Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$webView2Version/microsoft.web.webview2.$webView2Version.nupkg" -OutFile $nupkg -TimeoutSec 120
    Copy-Item $nupkg $zip -Force
    if (Test-Path $pkgDir) { Remove-Item $pkgDir -Recurse -Force }
    Expand-Archive -Path $zip -DestinationPath $pkgDir -Force
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc. This build script requires 64-bit Windows with .NET Framework 4.x."
}

$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$winFormsDll = Join-Path $pkgDir 'lib\net462\Microsoft.Web.WebView2.WinForms.dll'
$loaderDll = Join-Path $pkgDir 'runtimes\win-x64\native\WebView2Loader.dll'
if (-not (Test-Path $loaderDll)) { $loaderDll = Join-Path $pkgDir 'lib\net462\WebView2Loader.dll' }

New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$legacyExe = Join-Path $distDir 'TwitchBorderless.exe'
if (Test-Path $legacyExe) { Remove-Item $legacyExe -Force }

$sources = Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName }
$references = @(
    (Join-Path $fx 'System.dll'),
    (Join-Path $fx 'System.Core.dll'),
    (Join-Path $fx 'System.Drawing.dll'),
    (Join-Path $fx 'System.Net.Http.dll'),
    (Join-Path $fx 'System.Web.Extensions.dll'),
    (Join-Path $fx 'System.Windows.Forms.dll'),
    $coreDll,
    $winFormsDll
)

$compilerArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/codepage:65001',
    '/utf8output',
    ('/out:' + (Join-Path $distDir $exeName)),
    ('/win32manifest:' + (Join-Path $root 'src\app.manifest')),
    ('/win32icon:' + (Join-Path $root 'assets\app.ico'))
)
foreach ($r in $references) { $compilerArgs += ('/r:' + $r) }
foreach ($s in $sources) { $compilerArgs += $s }

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

Copy-Item $coreDll (Join-Path $distDir 'Microsoft.Web.WebView2.Core.dll') -Force
Copy-Item $winFormsDll (Join-Path $distDir 'Microsoft.Web.WebView2.WinForms.dll') -Force
Copy-Item $loaderDll (Join-Path $distDir 'WebView2Loader.dll') -Force

$exe = Get-Item (Join-Path $distDir $exeName)
$total = (Get-ChildItem $distDir -File | Measure-Object Length -Sum).Sum
Write-Host ("Built {0} ({1:N0} bytes); dist total {2:N0} bytes with {3} files." -f $exe.FullName, $exe.Length, $total, (Get-ChildItem $distDir -File).Count)
