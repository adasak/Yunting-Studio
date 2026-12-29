param([string]$Mesh)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$core = Join-Path $PSScriptRoot '..\Assets\Scripts'
$target = Join-Path ([IO.Path]::GetTempPath()) ("Yunting-" + [guid]::NewGuid().ToString('N') + '.exe')
try {
    & $compiler /nologo /optimize+ "/out:$target" "$core\Schema.cs" "$core\Geometry.cs" "$core\CompactCodec.cs" "$PSScriptRoot\CodecTests.cs" "$PSScriptRoot\SweepTests.cs"
    if ($LASTEXITCODE -ne 0) { throw 'Compiler failed' }
    if (-not $Mesh) { $Mesh = Join-Path $PSScriptRoot '..\Assets\StreamingAssets\home.yt' }
    & $target $Mesh
    if ($LASTEXITCODE -ne 0) { throw 'Geometry tests failed' }
} finally {
    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Force }
}
