$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (-not (Test-Path $csc)) {
  throw "Could not find C# compiler at $csc"
}

$outExe = Join-Path $root "AnimationHub-Game.exe"
$sources = @(
  (Join-Path $root "src\ModernControls.cs"),
  (Join-Path $root "src\Skins.cs"),
  (Join-Path $root "src\Emotes.cs"),
  (Join-Path $root "src\Audio.cs"),
  (Join-Path $root "src\Renderer.cs"),
  (Join-Path $root "src\MainForm.cs"),
  (Join-Path $root "src\Program.cs")
)

& $csc /nologo /target:winexe /optimize+ `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /out:$outExe @sources

if ($LASTEXITCODE -ne 0) {
  throw "Build failed with exit code $LASTEXITCODE"
}

$sizeKB = [math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Built standalone native game: $outExe ($sizeKB KB)"
