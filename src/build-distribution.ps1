param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [Parameter(Mandatory=$true)][string]$Version,
    [string]$BaseZip,
    [string]$BaseVersion
)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Invalid release version.'}
$root=(Resolve-Path -LiteralPath (Split-Path $PSScriptRoot)).Path
# Release assets are a pair. Never silently publish a full-only build.
if(!$BaseVersion){
    if($BaseZip){throw 'Supply BaseVersion when overriding BaseZip.'}
    $tags=@(git -C $root tag --list)
    if($LASTEXITCODE){throw 'Cannot determine previous release. Supply BaseVersion.'}
    $BaseVersion=$tags | Where-Object {$_ -match '^\d+\.\d+\.\d+$' -and [version]$_ -lt [version]$Version} |
        Sort-Object {[version]$_} -Descending | Select-Object -First 1
}
if(!$BaseVersion -or $BaseVersion -notmatch '^\d+\.\d+\.\d+$' -or [version]$BaseVersion -lt [version]'0.9.1' -or [version]$BaseVersion -ge [version]$Version){
    throw 'Supply a valid earlier BaseVersion (0.9.1 or later).'
}
$baseName="My-Garden-Planner-$BaseVersion-Windows.zip"
if(!$BaseZip){$BaseZip=Join-Path $root "dist/$BaseVersion/$baseName"}
if([IO.Path]::GetFileName($BaseZip) -cne $baseName -or !(Test-Path -LiteralPath $BaseZip -PathType Leaf)){
    throw "Missing previous release. Download $baseName and SHA256SUMS.txt into dist/$BaseVersion or supply BaseZip."
}
$BaseZip=(Resolve-Path -LiteralPath $BaseZip).Path
$baseChecks=Join-Path (Split-Path -LiteralPath $BaseZip) 'SHA256SUMS.txt'
$pattern='^[a-fA-F0-9]{64}  '+[regex]::Escape($baseName)+'$'
$entry=@(Get-Content -LiteralPath $baseChecks -Encoding UTF8 | Where-Object {$_ -cmatch $pattern})
if($entry.Count -ne 1 -or $entry[0].Substring(0,64) -ne (Get-FileHash -LiteralPath $BaseZip -Algorithm SHA256).Hash){
    throw "Previous release checksum missing, ambiguous or incorrect: $baseName"
}
$output=(Resolve-Path -LiteralPath $OutputDirectory).Path
$exe=Join-Path $root 'My Garden Planner.exe'
if(!(Test-Path -LiteralPath $exe -PathType Leaf) -or [Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion -ne $Version){throw 'Build the requested version first.'}
# Explicit public distribution allowlist; never read or bundle personal journal data.
$required=@(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'distribution-files.txt') -Encoding UTF8)
if(!$required.Count -or ($required | Sort-Object -Unique).Count -ne $required.Count){throw 'Invalid distribution file list.'}
foreach($entry in $required){
    if($entry -notmatch '^(?:Catalog/|references/(?:fruit-icons/)?)?[^/:\\]+$' -or $entry -match '[. ]$'){throw "Invalid distribution path: $entry"}
}
$inputs=@{};$hashes=@{}
foreach($name in $required){
    $path=if($name -eq 'My Orchard.exe'){$exe}elseif($name -cin @('Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll','My Orchard.assets.zip')){Join-Path (Join-Path $root 'Data') $name}else{Join-Path $root $name}
    $resolved=(Resolve-Path -LiteralPath $path).Path
    if(!$resolved.StartsWith($root+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $resolved -PathType Leaf)){throw "Invalid distribution input: $name"}
    $inputs[$name]=$resolved
    $hashes[$name]=(Get-FileHash -LiteralPath $resolved -Algorithm SHA256).Hash
}
$branded=Join-Path $output "My-Garden-Planner-$Version-Windows.zip"
$checks=Join-Path $output 'SHA256SUMS.txt'
$expected=@($branded,$checks,(Join-Path $output "My-Garden-Planner-$BaseVersion-to-$Version-Update.zip"))
foreach($p in $expected){if(Test-Path -LiteralPath $p){throw "Output already exists: $p"}}
function Write-Distribution([string]$path){
    $stream=[IO.File]::Open($path,[IO.FileMode]::CreateNew)
    try{
        $a=New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create,$true)
        try{
            foreach($name in $required){
                $entryName=if($name -eq 'My Orchard.exe'){'My Garden Planner.exe'}else{$name}
                $prefix='My Garden Planner/'
                $compression=if($name -eq 'My Orchard.assets.zip'){[IO.Compression.CompressionLevel]::NoCompression}else{[IO.Compression.CompressionLevel]::Optimal}
                $e=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($a,$inputs[$name],$prefix+$entryName,$compression)
                $e.ExternalAttributes=0
            }
        }finally{$a.Dispose()}
    }finally{$stream.Dispose()}
    $a=[IO.Compression.ZipFile]::OpenRead($path)
    try{
        if($a.Entries.Count -ne $required.Count){throw 'Distribution entry count mismatch.'}
        foreach($name in $required){
            $entryName=if($name -eq 'My Orchard.exe'){'My Garden Planner.exe'}else{$name}
            $prefix='My Garden Planner/'
            $e=$a.GetEntry($prefix+$entryName)
            if(!$e){throw "Missing file: $name"}
            $sha=[Security.Cryptography.SHA256]::Create();$input=$e.Open()
            try{$actual=[BitConverter]::ToString($sha.ComputeHash($input)).Replace('-','')}finally{$input.Dispose();$sha.Dispose()}
            if($actual -ne $hashes[$name]){throw "Distribution checksum mismatch: $name"}
        }
    }finally{$a.Dispose()}
}
# Only the My Garden Planner branded package is a public release asset.
Write-Distribution $branded
$result= & (Join-Path $PSScriptRoot 'build-update-patch.ps1') -BaseZip $BaseZip -TargetZip $branded -OutputDirectory $output -BaseVersion $BaseVersion -TargetVersion $Version
if($result.Bytes -ge $result.FullBytes){throw 'Update is not smaller than the full ZIP. Review the packages before publishing.'}
$packages=@($branded,$result.Patch)
$lines=@(foreach($p in $packages){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($p)})
[IO.File]::WriteAllText($checks,(($lines -join "`n")+"`n"),(New-Object Text.UTF8Encoding($false)))
Get-Item -LiteralPath ($packages+@($checks)) | Select-Object Name,Length
