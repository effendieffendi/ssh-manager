# Creates one local shortcut only. Does not launch Pageant or read key contents.
[CmdletBinding(SupportsShouldProcess=$true)]
param(
    [Parameter(Mandatory=$true)]
    [string]$KeyPath,
    [string]$PageantPath = "$env:ProgramFiles\PuTTY\pageant.exe",
    [string]$Destination = [Environment]::GetFolderPath('Startup')
)
$ErrorActionPreference = 'Stop'
$key = Get-Item -LiteralPath $KeyPath
$agent = Get-Item -LiteralPath $PageantPath
$folder = Get-Item -LiteralPath $Destination
if ($key -isnot [IO.FileInfo] -or $key.Extension -ne '.ppk') { throw 'Wskaż własny plik .ppk.' }
if ($agent -isnot [IO.FileInfo] -or $agent.Name -ne 'pageant.exe') { throw 'Wskaż plik pageant.exe z instalacji PuTTY.' }
if ($folder -isnot [IO.DirectoryInfo]) { throw 'Wskaż istniejący katalog docelowy.' }
$link = Join-Path $folder.FullName 'SSH Manager - Pageant.lnk'
if (Test-Path -LiteralPath $link) { throw "Skrót już istnieje. Sprawdź go przed zmianą: $link" }
if ($PSCmdlet.ShouldProcess($link, 'Utwórz skrót Pageanta z opcją --encrypted')) {
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $agent.FullName
    $shortcut.Arguments = '--encrypted "' + $key.FullName + '"'
    $shortcut.WorkingDirectory = $agent.DirectoryName
    $shortcut.Save()
    Write-Output $link
}
