#requires -Version 5.1
<#
    Build LunaShell XP using the C# compiler that ships with the .NET Framework.
    No SDK, NuGet packages, network connection or administrator rights are needed.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw "找不到 .NET Framework 4.x 编译器: $csc" }
$dist = Join-Path $root 'dist'
$obj = Join-Path $root 'obj'
New-Item -ItemType Directory -Force -Path $dist, $obj | Out-Null
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
$outExe = Join-Path $dist 'LunaShellXP.exe'
$rsp = Join-Path $obj 'build.rsp'
$icon = Join-Path $root 'assets\lunashell.ico'
$lines = @(
    '/nologo'
    '/target:winexe'
    '/platform:x64'
    '/optimize+'
    '/codepage:65001'
    '/utf8output'
    '/warn:4'
    "/out:`"$outExe`""
    '/r:System.dll'
    '/r:System.Core.dll'
    '/r:System.Drawing.dll'
    '/r:System.Windows.Forms.dll'
    '/r:Microsoft.VisualBasic.dll'
    '/r:Microsoft.CSharp.dll'
    "/win32manifest:`"$(Join-Path $root 'src\app.manifest')`""
)
if (Test-Path -LiteralPath $icon) { $lines += "/win32icon:`"$icon`"" }
# Embed the original Windows XP reference assets (Bliss wallpaper, start button sprite,
# shell icons) as managed resources so the built executable is self-contained.
$xproot = Join-Path $root 'assets\xp'
if (Test-Path -LiteralPath $xproot) {
    $xpAssets = @(Get-ChildItem -LiteralPath $xproot -Recurse -File | Sort-Object FullName)
    foreach ($a in $xpAssets) {
        $rel = $a.FullName.Substring($xproot.Length + 1).Replace('\', '.')
        $lines += "/resource:`"$($a.FullName)`",LunaShell.xp.$rel"
    }
    Write-Host "Embedding $($xpAssets.Count) XP assets..."
}
foreach ($s in $sources) { $lines += "`"$s`"" }
Set-Content -LiteralPath $rsp -Value $lines -Encoding UTF8
Write-Host "Compiling $($sources.Count) source files..."
& $csc "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "编译失败 (csc exit code $LASTEXITCODE)" }
Write-Host "Build succeeded: $outExe"
Get-Item -LiteralPath $outExe | Select-Object FullName, Length, LastWriteTime | Format-List
