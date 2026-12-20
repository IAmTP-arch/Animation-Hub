$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
  throw "Could not find C# compiler at $csc"
}

$outExe = Join-Path $root "AnimationHub.exe"
$src = Join-Path $root "launcher\AnimationHubLauncher.cs"

$resources = @(
  "/resource:`"$(Join-Path $root 'index.html')`",index.html",
  "/resource:`"$(Join-Path $root 'styles.css')`",styles.css",
  "/resource:`"$(Join-Path $root 'js\skins.js')`",js/skins.js",
  "/resource:`"$(Join-Path $root 'js\emotes.js')`",js/emotes.js",
  "/resource:`"$(Join-Path $root 'js\audio.js')`",js/audio.js",
  "/resource:`"$(Join-Path $root 'js\renderer.js')`",js/renderer.js",
  "/resource:`"$(Join-Path $root 'js\app.js')`",js/app.js"
)

& $csc /nologo /target:winexe /optimize+ /out:$outExe @resources $src

if ($LASTEXITCODE -ne 0) {
  throw "Build failed with exit code $LASTEXITCODE"
}

$sizeKB = [math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Built $outExe ($sizeKB KB)"
