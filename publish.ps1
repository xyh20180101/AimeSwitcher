# ================================
# AimeSwitcher 发布脚本（无 PDB）
# ================================

$proj = "AimeSwitcher.csproj"
$publishDir = "AimeSwitcher"

function Clean-Pdb($path) {
    Get-ChildItem -Path $path -Recurse -Include *.pdb | Remove-Item -Force -ErrorAction SilentlyContinue
}

# 如果目录存在先删掉
if (Test-Path $publishDir) {
    Remove-Item -Recurse -Force $publishDir
}

# --------------------------------
# 1. NativeAOT x64 编译
# --------------------------------

Write-Host "➡️ 编译 NativeAOT x64..."

dotnet publish $proj `
    -c Release `
    -r win-x64 `
    -o $publishDir `
    -p:PublishAot=true `
    -p:StripSymbols=true `
    -p:IlcGenerateCompleteTypeMetadata=true `
    --self-contained true

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ NativeAOT 编译失败"
    exit 1
}

# 删除 PDB
Clean-Pdb $publishDir

$zipAot = "AimeSwitcher_aot_x64.zip"
if (Test-Path $zipAot) {
    Remove-Item $zipAot -Force
}

Write-Host "➡️ 打包 AOT ZIP..."
Compress-Archive -Path "$publishDir\*" -DestinationPath $zipAot -Force

# 清掉目录
Remove-Item -Recurse -Force $publishDir


# --------------------------------
# 2. 依赖框架模式（Framework-dependent）
# --------------------------------

Write-Host "➡️ 编译依赖框架模式..."

dotnet publish $proj `
    -c Release `
    -o $publishDir `
    --self-contained false

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ FDD 编译失败"
    exit 1
}

# 删除 PDB
Clean-Pdb $publishDir

$zipNet = "AimeSwitcher_net10.zip"
if (Test-Path $zipNet) {
    Remove-Item $zipNet -Force
}

Write-Host "➡️ 打包 NET10 ZIP..."
Compress-Archive -Path "$publishDir\*" -DestinationPath $zipNet -Force

# 清掉目录
Remove-Item -Recurse -Force $publishDir


Write-Host "🎉 全部完成！"
