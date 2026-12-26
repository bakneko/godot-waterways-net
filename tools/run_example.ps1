param(
    [string]$GodotBin = "godot",
    [string]$Scene = "example/river_example.tscn",
    [int]$QuitAfter = 0,
    [switch]$Headless,
    [switch]$KeepTemp
)

# 在外部临时目录创建宿主工程运行插件自带的 example/ 场景。
# 插件仓库根不放 project.godot / .csproj：若放进任何工程 addons/ 下，Godot 编辑器会因检测到子目录 project.godot 而忽略整个插件目录。

$ErrorActionPreference = "Stop"
$pluginRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$tempDir = Join-Path $env:TEMP ("godot-waterways-example-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
$destPlugin = Join-Path $tempDir "addons/godot-waterways"

Write-Host "[run_example] Plugin root : $pluginRoot"
Write-Host "[run_example] Temp host   : $tempDir"

New-Item -ItemType Directory -Path $destPlugin -Force | Out-Null

# 纯 .NET 镜像复制插件文件（跳过 .git / .godot / bin / obj），避免 robocopy 参数与返回码差异。
$skipDirs = @(".git", ".godot", "bin", "obj")
$files = Get-ChildItem -LiteralPath $pluginRoot -Recurse -File | Where-Object {
    $rel = $_.FullName.Substring($pluginRoot.Length).TrimStart("\", "/")
    $parts = $rel.Split([char[]]@("\", "/"))
    -not ($parts | Where-Object { $skipDirs -contains $_ })
}
foreach ($f in $files) {
    $rel = $f.FullName.Substring($pluginRoot.Length).TrimStart("\", "/")
    $target = Join-Path $destPlugin $rel
    New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
    Copy-Item -LiteralPath $f.FullName -Destination $target -Force
}
Write-Host ("[run_example] Copied files: " + $files.Count)

$projectGodot = @"
config_version=5

[application]
config/name="Godot Waterways Example"
run/main_scene="res://addons/godot-waterways/$Scene"
config/features=PackedStringArray("4.8", "C#", "Forward Plus")

[display]
window/size/viewport_width=1600
window/size/viewport_height=900
window/stretch/mode="canvas_items"
window/stretch/aspect="expand"

[dotnet]
project/assembly_name="GodotWaterwaysExample"

[rendering]
renderer/rendering_method="forward_plus"
"@
Set-Content -LiteralPath (Join-Path $tempDir "project.godot") -Value $projectGodot -Encoding UTF8

$csproj = @"
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <RootNamespace>Bakneko.Waterways</RootNamespace>
    <LangVersion>12</LangVersion>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>8.0</AnalysisLevel>
  </PropertyGroup>
</Project>
"@
$csprojPath = Join-Path $tempDir "GodotWaterwaysExample.csproj"
Set-Content -LiteralPath $csprojPath -Value $csproj -Encoding UTF8

try {
    # PowerShell 5.1 在 ErrorActionPreference=Stop 时会把外部程序 stderr 输出误判为异常，这里改为手动检查退出码。
    $ErrorActionPreference = "Continue"
    $env:GODOT_SILENCE_ROOT_WARNING = "1"

    Write-Host "[run_example] Initial C# build ..."
    & dotnet build $csprojPath 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "initial dotnet build failed with exit code $LASTEXITCODE" }

    Write-Host "[run_example] Importing temp host resources ..."
    & $GodotBin --path $tempDir --import 2>&1 | Out-Null
    $global:LASTEXITCODE = 0

    Write-Host "[run_example] Rebuilding C# after import ..."
    & dotnet build $csprojPath 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "rebuild failed with exit code $LASTEXITCODE" }

    $godotArgs = @("--path", $tempDir)
    if ($Headless) { $godotArgs += "--headless" }
    $godotArgs += "res://addons/godot-waterways/$Scene"
    if ($QuitAfter -gt 0) {
        $godotArgs += "--quit-after"
        $godotArgs += "$QuitAfter"
    }

    Write-Host "[run_example] Launching Godot ..."
    $stdoutLog = Join-Path $tempDir "example.stdout.log"
    $stderrLog = Join-Path $tempDir "example.stderr.log"
    $process = Start-Process -FilePath $GodotBin -ArgumentList $godotArgs -NoNewWindow -Wait -PassThru -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog
    if (Test-Path -LiteralPath $stdoutLog) { Get-Content -LiteralPath $stdoutLog }
    if (Test-Path -LiteralPath $stderrLog) { Get-Content -LiteralPath $stderrLog }
    $global:LASTEXITCODE = $process.ExitCode
}
finally {
    if (-not $KeepTemp -and (Test-Path -LiteralPath $tempDir)) {
        Add-Type -AssemblyName Microsoft.VisualBasic
        [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory(
            $tempDir,
            [Microsoft.VisualBasic.FileIO.UIOption]::OnlyErrorDialogs,
            [Microsoft.VisualBasic.FileIO.RecycleOption]::SendToRecycleBin)
    }
}
