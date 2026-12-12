# Build bộ nghe phím/chuột của Phá Live (tools/nghe-phim/NghePhim.cs) thành vendor\nghe-phim\nghe-phim.exe.
# Dùng csc.exe có sẵn trong .NET Framework 4 của Windows: không cần cài thêm gì, exe chạy trên mọi Windows 10/11.
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "Không thấy csc.exe: $csc" }
$out = Join-Path $root "vendor\nghe-phim"
New-Item -ItemType Directory -Force $out | Out-Null
& $csc /nologo /optimize+ /target:winexe /platform:x64 /out:"$(Join-Path $out 'nghe-phim.exe')" /reference:System.Windows.Forms.dll (Join-Path $root "tools\nghe-phim\NghePhim.cs")
if ($LASTEXITCODE -ne 0) { throw "csc lỗi ($LASTEXITCODE)" }
Write-Host "OK: vendor\nghe-phim\nghe-phim.exe"
