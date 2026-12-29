[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$Package,
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) {
    throw 'Wymagany jest kompilator .NET Framework 4.x dla Windows x64.'
}
$refs = @('PresentationFramework','PresentationCore','WindowsBase') |
    ForEach-Object { "/reference:$fx\WPF\$_.dll" }
$refs += @('/reference:System.Xaml.dll','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll')
$bin = Join-Path $PSScriptRoot 'bin'
$exe = Join-Path $bin 'SSH-Manager.exe'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
Push-Location -LiteralPath (Join-Path $PSScriptRoot 'src')
try {
    & $csc /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:terminal.ico "/out:$exe" @refs /resource:Main.xaml /resource:Edit.xaml /resource:Styles.xaml Manager.cs
    if ($LASTEXITCODE -ne 0) { throw 'Błąd kompilacji SSH Managera.' }
} finally { Pop-Location }
Write-Host "OK $exe"

if ($Test -or $Preview -or $Package) {
    # Never run against the user's live inventory or scan profile directories.
    $run = Join-Path $bin ('test-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $run | Out-Null
    $runner = Join-Path $run 'Tests.exe'
    Copy-Item -LiteralPath $exe -Destination $run
    Copy-Item -LiteralPath "$PSScriptRoot\examples\Urzadzenia.example.xml" -Destination "$run\Urzadzenia.xml"
    try {
        & $csc /nologo /target:exe /codepage:65001 "/out:$runner" @refs "/reference:$exe" "$PSScriptRoot\tests\Tests.cs"
        if ($LASTEXITCODE -ne 0) { throw 'Błąd kompilacji testów.' }
        & $runner
        if ($LASTEXITCODE -ne 0) { throw 'Testy nie przeszły.' }
        if ($Preview) { Copy-Item -LiteralPath "$run\preview.png" -Destination "$PSScriptRoot\docs\preview.png" -Force }
    } finally {
        if ((Split-Path $run -Parent) -eq $bin -and (Split-Path $run -Leaf) -match '^test-[a-f0-9]{32}$') {
            Remove-Item -LiteralPath $run -Recurse -Force
        }
    }
}

if ($Package) {
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $dist = Join-Path $PSScriptRoot 'dist'
    New-Item -ItemType Directory -Path $dist -Force | Out-Null
    $version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
    $name = "SSH-Manager-$version-windows.zip"
    $zip = Join-Path $dist $name
    $temp = Join-Path $dist ([Guid]::NewGuid().ToString('N') + '.tmp')
    # Explicit allowlist. Never archive bin/ or a working copy recursively.
    $files = [ordered]@{
        'SSH-Manager.exe' = $exe
        'START.txt' = "$PSScriptRoot\docs\START.txt"
        'LICENSE' = "$PSScriptRoot\LICENSE"
        'docs/obsluga.md' = "$PSScriptRoot\docs\obsluga.md"
        'docs/pageant.md' = "$PSScriptRoot\docs\pageant.md"
        'scripts/New-PageantShortcut.ps1' = "$PSScriptRoot\scripts\New-PageantShortcut.ps1"
    }
    $archive = [IO.Compression.ZipFile]::Open($temp, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $files.GetEnumerator()) {
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $item.Value, $item.Key) | Out-Null
        }
    } finally { $archive.Dispose() }
    Move-Item -LiteralPath $temp -Destination $zip -Force
    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII -Value "$hash  $name"
    Write-Host "OK $zip"
}
