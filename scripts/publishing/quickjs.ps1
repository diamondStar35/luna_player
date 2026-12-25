param([Parameter(Mandatory)] [string] $SourceDirectory)
$ErrorActionPreference = 'Stop'
$metadata = Get-Content release-metadata.json -Raw | ConvertFrom-Json
$build = Join-Path $env:RUNNER_TEMP 'quickjs-build'
$source = (Resolve-Path -LiteralPath $SourceDirectory).Path

cmake -S "$PSScriptRoot/quickjs" -B $build -A x64 "-DQUICKJS_SOURCE_DIR:PATH=$source" -DBUILD_SHARED_LIBS=OFF
if ($LASTEXITCODE -ne 0) { throw 'Could not configure QuickJS-NG.' }
cmake --build $build --config Release --target qjs_exe --parallel
if ($LASTEXITCODE -ne 0) { throw 'Could not build QuickJS-NG.' }

$exe = Join-Path 'release-assets' $metadata.quickjs
Copy-Item -LiteralPath (Join-Path $build 'quickjs/Release/qjs.exe') -Destination $exe

# Test the release executable using the same command-line mode as yt-dlp.
$script = Join-Path $build 'test.js'
Set-Content -LiteralPath $script -Value 'console.log(new Uint8Array([42])[0])' -Encoding ascii
$result = & $exe --script $script
if ($LASTEXITCODE -ne 0 -or $result -ne '42') {
  throw 'QuickJS-NG failed to execute the JavaScript smoke test.'
}
