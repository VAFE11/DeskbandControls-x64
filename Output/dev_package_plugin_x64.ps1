# Builds Output\bin\foo_deskband_controls_x64.fb2k-component from an existing Release|x64 build.
# Archive layout: common files in the root, 64-bit component DLL in the "x64" folder.
$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$repo = Split-Path $root -Parent
$plugin = Join-Path $repo 'DeskbandPlugin\x64\Release\DeskbandPlugin.dll'
$managed = Join-Path $root 'Release'
$bin = Join-Path $root 'bin'
$archive = Join-Path $bin 'foo_deskband_controls_x64.fb2k-component'

$files = [ordered]@{
    'x64/foo_deskband_controls.dll' = $plugin
    'install.cmd'                   = Join-Path $root 'install.cmd'
    'uninstall.cmd'                 = Join-Path $root 'uninstall.cmd'
    '!readme.txt'                   = Join-Path $root '!readme.txt'
}
foreach ($name in 'Deskband.dll', 'Deskband.Core.dll', 'DeskbandBridge.dll', 'dcmFoobar2000.dll', 'Newtonsoft.Json.dll', 'Ninject.dll') {
    $files["Release/$name"] = Join-Path $managed $name
}

foreach ($path in $files.Values) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing file: $path. Build the solution in Release|x64 first." }
}

Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
New-Item -ItemType Directory -Force $bin | Out-Null
if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive }

$zip = [IO.Compression.ZipFile]::Open($archive, 'Create')
try {
    foreach ($entry in $files.Keys) {
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $files[$entry], $entry, 'Optimal')
    }
}
finally { $zip.Dispose() }

Write-Host "Created $archive"
