$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$compilerCandidates = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
)
$compiler = $compilerCandidates |
    Where-Object { Test-Path -LiteralPath $_ } |
    Select-Object -First 1

if (-not $compiler) {
    throw '找不到 Windows 自带的 C# 编译器。'
}

$sources = Get-ChildItem -LiteralPath (Join-Path $projectRoot '源码') -Filter '*.cs' -File |
    Sort-Object Name |
    ForEach-Object { $_.FullName }

if ($sources.Count -eq 0) {
    throw '源码目录中没有 C# 文件。'
}

$output = Join-Path $projectRoot 'Counter-Strike 2一键绑键工具·CS老墨制作.exe'
$report = Join-Path $projectRoot '编译结果.txt'
$arguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/debug-',
    '/codepage:65001',
    "/win32icon:$projectRoot\app.ico",
    "/win32manifest:$projectRoot\app.manifest",
    "/out:$output",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll'
) + $sources

& $compiler $arguments
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码：$LASTEXITCODE"
}

$item = Get-Item -LiteralPath $output
$hash = Get-FileHash -LiteralPath $output -Algorithm SHA256
$lines = @(
    '编译成功',
    "时间：$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
    "输出：$($item.FullName)",
    "大小：$($item.Length) 字节",
    "SHA256：$($hash.Hash)"
)
$lines | Set-Content -LiteralPath $report -Encoding utf8
$lines
