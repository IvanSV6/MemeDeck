[CmdletBinding()]
param([switch]$Screenshots)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
Add-Type -AssemblyName System.IO.Compression.FileSystem
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

function Restore-Dependency($name, $version, $folder, $hash) {
    $file = "$name.$version.nupkg"
    $cache = Join-Path $root 'packages'
    $archive = Join-Path $cache $file
    $destination = Join-Path $cache $folder
    New-Item -ItemType Directory -Force $cache | Out-Null
    if (!(Test-Path $archive)) {
        Invoke-WebRequest -UseBasicParsing "https://api.nuget.org/v3-flatcontainer/$name/$version/$file" -OutFile "$archive.part"
        Move-Item -LiteralPath "$archive.part" -Destination $archive
    }
    if ((Get-FileHash $archive).Hash -ne $hash) { throw "Invalid package hash: $file" }
    if (!(Test-Path $destination)) {
        $tmp = Join-Path $cache ([guid]::NewGuid().ToString())
        [IO.Compression.ZipFile]::ExtractToDirectory($archive, $tmp)
        Move-Item -LiteralPath $tmp -Destination $destination
    }
}

Restore-Dependency microsoft.netframework.referenceassemblies.net48 1.0.3 refs 8A7E348538E7EB91351696911689F49E3D4F63F8BAB517432BBE159B8B1104A2
Restore-Dependency naudio 1.10.0 audio E4A80EED41DAD794695F9C114432DE4667D20BDFA80825AA94D159708CF29217
Restore-Dependency yellowdogman.rrnoise.net 0.1.9 noise 87D80AB74EFE86F89F7F963937D675CC7B01F68A617A3A9BAEDE4AB0FB793F14

function Build-Deck($mode) {
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" src\MemeDeck.csproj /nologo /v:minimal /t:Rebuild "/p:Configuration=$mode"
    if ($LASTEXITCODE) { throw "Build failed: $mode" }
}
Build-Deck Release
Build-Deck Test
$testArgs = @()
if ($Screenshots) { $testArgs += (Join-Path $root 'docs\screenshots') }
& .\src\bin\Test\Smoke.exe @testArgs
if ($LASTEXITCODE) { throw 'Smoke tests failed' }

# Assemble only explicitly named files in a new directory on each run.
$stage = Join-Path $root ("artifacts\" + [guid]::NewGuid().ToString())
$demo = Join-Path $stage 'Мемы'
New-Item -ItemType Directory -Force $demo, 'dist' | Out-Null
Copy-Item -LiteralPath 'src\bin\Release\MemeDeck.exe', 'src\bin\Release\rnnoise.dll', 'LICENSE', 'docs\Инструкция.txt' -Destination $stage
Copy-Item -LiteralPath 'THIRD-PARTY-NOTICES.md' -Destination (Join-Path $stage 'THIRD-PARTY-NOTICES.txt')
foreach ($sound in 'Аркада','Волна','Звон','Комета','Пинг','Финал') {
    Copy-Item -LiteralPath "src\bin\Test\Мемы\$sound.wav" -Destination $demo
}
$version = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $stage 'MemeDeck.exe')).Version.ToString(3)
$archive = Join-Path $root "dist\MemeDeck-v$version-win-x64.zip"
$temporary = "$stage.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $temporary, [IO.Compression.CompressionLevel]::Optimal, $false, [Text.Encoding]::UTF8)
Move-Item -LiteralPath $temporary -Destination $archive -Force
$checksum = (Get-FileHash -LiteralPath $archive).Hash.ToLowerInvariant()
"$checksum  $(Split-Path $archive -Leaf)" | Set-Content -LiteralPath "$archive.sha256" -Encoding ascii
Write-Host "Built $archive"
