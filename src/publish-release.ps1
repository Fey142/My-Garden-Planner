# Finalize an uploaded draft, or retry cleanup for an already public release.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version,
    [switch]$Publish
)
$ErrorActionPreference='Stop'
$repo='Fey142/My-Garden-Planner'
$root=(Resolve-Path -LiteralPath (Split-Path $PSScriptRoot)).Path
$dist=Join-Path $root 'dist'
$keep=Join-Path $dist $Version
function Assert-PlainDirectory([string]$Path) {
    $item=Get-Item -LiteralPath $Path -Force
    if(!$item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
       (Resolve-Path -LiteralPath $Path).Path -ne $Path){throw "Unsafe directory: $Path"}
}
function Read-ReleaseApi([string]$Endpoint) {
    $url="repos/$repo/releases" + $Endpoint
    $previousEncoding=[Console]::OutputEncoding
    try {
        [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
        $response=gh api $url
        if($LASTEXITCODE -ne 0){throw 'Cannot verify GitHub release. Keeping local builds.'}
    } finally { [Console]::OutputEncoding=$previousEncoding }
    $result=($response -join "`n") | ConvertFrom-Json
    return $result
}
function Assert-ReleaseNotes($Release) {
    $log=[IO.File]::ReadAllText((Join-Path $root 'CHANGELOG.md')).Replace([string][char]13,'').Trim()
    $parts=@([regex]::Split($log,'(?m)(?=^## )') | Where-Object {
        $_ -cmatch ('^## '+[regex]::Escape($Version)+'\n')
    })
    if($parts.Count -ne 1 -or $parts[0].Trim() -eq "## $Version"){throw 'Missing, empty or duplicate changelog section.'}
    $sections=[regex]::Split(([string]$Release.body).Replace([string][char]13,'').Trim(),'(?m)^## Installation[ \t]*$')
    if($sections.Count -ne 2 -or !$sections[1].Trim() -or ![string]::Equals($sections[0].Trim(),$parts[0].Trim(),[StringComparison]::Ordinal)){
        throw "Use the complete CHANGELOG.md section starting at ## $Version followed by ## Installation and upgrade instructions."
    }
}
function Assert-Packages($Release) {
    if($Release.tag_name -cne $Version -or $Release.prerelease -ne $false -or
       $Release.name -cne "My Garden Planner $Version"){throw 'Unexpected release, title or tag.'}
    Assert-PlainDirectory $dist
    Assert-PlainDirectory $keep
    $files=@(Get-ChildItem -LiteralPath $keep -Force)
    if($files.Count -ne 3 -or $Release.assets.Count -ne 3){throw 'Expected two ZIPs and SHA256SUMS.txt.'}
    $full="My-Garden-Planner-$Version-Windows.zip"
    $pattern='^My-Garden-Planner-(\d+\.\d+\.\d+)-to-'+[regex]::Escape($Version)+'-Update\.zip$'
    $patch=@($files.Name -cmatch $pattern)
    if($patch.Count -ne 1 -or $patch[0] -cnotmatch $pattern -or [version]$Matches[1] -ge [version]$Version){throw 'Invalid update package.'}
    $checks=Join-Path $keep 'SHA256SUMS.txt'
    foreach($name in @('SHA256SUMS.txt',$full,$patch[0])){
        $file=Get-Item -LiteralPath (Join-Path $keep $name) -Force
        if($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or !$file.Length){throw "Invalid file: $name"}
        $hash=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        $asset=@($Release.assets | Where-Object name -CEQ $name)
        if($asset.Count -ne 1 -or $asset[0].state -ne 'uploaded' -or $asset[0].size -ne $file.Length -or
           $asset[0].digest -ne "sha256:$hash"){throw "GitHub digest mismatch: $name"}
        if($name -ne 'SHA256SUMS.txt' -and (Get-Content -LiteralPath $checks) -notcontains "$hash  $name"){
            throw "Local checksum mismatch: $name"
        }
    }
}
if($Publish){
    $drafts=@(Read-ReleaseApi '?per_page=100' | Where-Object { $_.tag_name -ceq $Version -and $_.draft -eq $true })
    if($drafts.Count -ne 1){throw 'Expected one uploaded draft.'}
    Assert-ReleaseNotes $drafts[0]
    Assert-Packages $drafts[0]
    gh api --method PATCH "repos/$repo/releases/$($drafts[0].id)" -F draft=false --silent
    if($LASTEXITCODE -ne 0){throw 'Publication failed. Keeping local builds.'}
}
$latest=Read-ReleaseApi '/latest'
if($latest.draft -ne $false -or !$latest.published_at -or ($Publish -and $latest.id -ne $drafts[0].id)){
    throw 'Publication not confirmed. Keeping local builds.'
}
Assert-ReleaseNotes $latest
Assert-Packages $latest
# Never delete an unrecognized directory, a newer package, or a linked tree.
$targets=@()
foreach($item in Get-ChildItem -LiteralPath $dist -Force){
    if($item.Name -eq $Version){continue}
    if($item.Name -ne '_work' -and !($item.Name -match '^\d+\.\d+\.\d+$' -and [version]$item.Name -lt [version]$Version)){
        Write-Warning "Unmanaged item kept: $($item.Name)"
        continue
    }
    Assert-PlainDirectory $item.FullName
    if(Get-ChildItem -LiteralPath $item.FullName -Force -Recurse -Attributes ReparsePoint){throw 'Linked tree. Cleanup stopped.'}
    $targets+=$item.FullName
}
foreach($target in $targets){
    $path=(Resolve-Path -LiteralPath $target).Path
    if($path -ne $target -or (Split-Path -LiteralPath $path) -ne $dist -or $path -eq $keep){throw "Unsafe cleanup target: $path"}
    Remove-Item -LiteralPath $path -Recurse -Force
}
Write-Output "Verified My Garden Planner $Version. Removed $($targets.Count) old release or work folders."
