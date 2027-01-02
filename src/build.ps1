param([switch]$Test,[switch]$LegacyEmbedded,[switch]$WebViewSmoke)
$ErrorActionPreference = 'Stop'
# .NET Framework and modern .NET encode even uncompressed ZIP entries differently.
# Run both launch paths with the Windows 11 inbox runtime for reproducible packs.
if ($PSVersionTable.PSEdition -eq 'Core') {
    $options = @()
    if ($Test) { $options += '-Test' }
    if ($LegacyEmbedded) { $options += '-LegacyEmbedded' }
    if ($WebViewSmoke) { $options += '-WebViewSmoke' }
    & "$env:WINDIR\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $PSCommandPath @options
    if ($LASTEXITCODE) { throw "Windows PowerShell build failed ($LASTEXITCODE)." }
    return
}
if ($WebViewSmoke) { $Test=$true }
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $compiler = Join-Path $framework 'csc.exe'
    $flags = @('/nologo','/optimize+','/codepage:65001','/platform:anycpu',"/lib:$framework\WPF",'/r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.IO.Compression.dll,System.Runtime.Serialization.dll')
    if (!(Test-Path GardenPlanner.ico) -or (Get-Item Art.cs).LastWriteTime -gt (Get-Item GardenPlanner.ico).LastWriteTime) {
        & $compiler @flags /define:ICON /out:LogoBuilder.exe Art.cs AssetResources.cs
        if ($LASTEXITCODE) { throw 'Icon compilation failed.' }
        & .\LogoBuilder.exe
        if ($LASTEXITCODE) { throw 'Icon rendering failed.' }
    }
    $sources = @('/resource:..\CHANGELOG.md,CHANGELOG.md','/resource:distribution-files.txt,distribution-files.txt','/resource:Main.xaml,Main.xaml','AssetResources.cs','BridgeResources.cs','/win32icon:GardenPlanner.ico',
        '/resource:..\Catalog\entries.tsv,entries.tsv','/resource:..\Catalog\species.tsv,species.tsv','/resource:..\Catalog\pomology.tsv,pomology.tsv','/resource:..\Catalog\grape-uses.tsv,grape-uses.tsv',
        '/resource:..\Catalog\peach-shapes.tsv,peach-shapes.tsv',
        '/resource:..\Catalog\Humek1923.tsv,Humek1923.tsv',
        '/resource:..\Catalog\sources.tsv,sources.tsv','App.cs','Dialogs.cs','Language.cs','/resource:Slovenian.tsv,Slovenian.tsv',
        '/resource:Descriptions.sl.tsv,Descriptions.sl.tsv',
        '/resource:SpeciesAliases.tsv,SpeciesAliases.tsv','/resource:CultivarAliases.tsv,CultivarAliases.tsv','/resource:CultivarNames.tsv,CultivarNames.tsv','/resource:Rootstocks.tsv,Rootstocks.tsv','/resource:German.tsv,German.tsv','/resource:Descriptions.de.tsv,Descriptions.de.tsv','Theme.cs','PlantingDate.cs','Harvest.cs','Store.cs','Art.cs','Catalog.cs','SuggestBox.cs')
    # Pin the official WebView2 bridge used to select CLSS squares. The
    # Evergreen browser runtime itself is provided by Windows 11.
    $bridge = Join-Path $PSScriptRoot '.webview2-1.0.4402.50'
    $core = Join-Path $bridge 'lib\net462\Microsoft.Web.WebView2.Core.dll'
    $loader = Join-Path $bridge 'runtimes\win-x64\native\WebView2Loader.dll'
    if (!(Test-Path $core) -or !(Test-Path $loader)) {
        $package = Join-Path $env:TEMP ('Orchard-WebView2-' + [guid]::NewGuid().ToString('N') + '.zip')
        try {
            Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.4402.50/microsoft.web.webview2.1.0.4402.50.nupkg' -OutFile $package
            if ((Get-FileHash $package).Hash -ne 'CE932A5FC2E49A050839434EEC3D31F8FF0B7CB8E2FFCC79CB541B256F4B1F2B') { throw 'Unexpected WebView2 package.' }
            Expand-Archive -LiteralPath $package -DestinationPath $bridge -Force
        } finally { [IO.File]::Delete($package) }
    }
    if ((Get-FileHash $core).Hash -ne 'E0D7CE1A7CD11F5BA3CA15986EEF8FEE405B40B72AA69D0FA98030BAA910B9E7' -or
        (Get-FileHash $loader).Hash -ne 'AAB9CEDC175F7C4173A864E4D8B5708CCDE7A2BD5FD07EA7365E85944E6AAFF3') { throw 'Unexpected WebView2 bridge.' }
    $target = if ($Test) { $PSScriptRoot } else { Split-Path $PSScriptRoot }
    $bridgeDir=Join-Path $target 'Data'; [IO.Directory]::CreateDirectory($bridgeDir)|Out-Null; foreach ($dll in $core,$loader) {
        $dest = Join-Path $bridgeDir (Split-Path $dll -Leaf)
        if (!(Test-Path $dest) -or (Get-FileHash $dest).Hash -ne (Get-FileHash $dll).Hash) { Copy-Item -LiteralPath $dll -Destination $dest }
    }
    $flags += "/r:$core",'/r:System.Drawing.dll','/win32manifest:app.manifest'
    $sources += "/resource:$core,Pinned.WebView2.Core.dll"
    $sources += 'Garden.cs','GardenPlan.cs','GardenGeometry.cs','GardenEditor.cs','Pof.cs','ClssViewer.cs','PofMap.cs','MapCache.cs','SelectionGlide.cs','SortMenuMotion.cs','PlantToolbar.cs'
    $sources += 'GardenScale.cs','GardenLayout.cs'
    $sources += 'Home.cs','HomeWeather.cs','WeatherIcons.cs','Radar.cs','RadarProgress.cs','WeatherChart.cs','/resource:WeatherChart.js,WeatherChart.js','/resource:WeatherEurope.txt.gz,WeatherEurope.txt.gz','SeedInventory.cs','VegetableCatalog.cs','VegetableArtwork.cs','SeedPanel.cs','/resource:..\Catalog\vegetables.tsv,vegetables.tsv',
        '/resource:..\Catalog\vegetable-sources.tsv,vegetable-sources.tsv','/resource:..\Catalog\vegetable-traits.tsv,vegetable-traits.tsv'
    $sources += '/resource:..\Catalog\selection.tsv,selection.tsv'
    $sources += '/resource:MapPreviewAuto.png,MapPreviewAuto.png','/resource:MapPreviewSlovenia.png,MapPreviewSlovenia.png','/resource:MapPreviewSatellite.png,MapPreviewSatellite.png','/resource:MapPreviewStreets.png,MapPreviewStreets.png'
    $sources += 'Map.cs','MapGuide.cs','/resource:MapGuide.txt.gz,MapGuide.txt.gz','MapProjection.cs','OnlineMap.cs','MapTiles.cs','MapLoading.cs','AutoMaps.cs','PlaceSearch.cs','MapNavigation.cs','Updater.cs','UpdaterPatch.cs','/resource:MapRegions.tsv,MapRegions.tsv'
    $flags += '/r:System.Net.Http.dll'
    $flags += '/r:System.Runtime.WindowsRuntime.dll,System.Runtime.dll,System.Runtime.InteropServices.WindowsRuntime.dll'
    foreach ($name in 'Foundation','Storage','Data') { $flags += "/r:$env:WINDIR\System32\WinMetadata\Windows.$name.winmd" }
    $sources += 'PdfViewer.cs','PdfSearch.cs'
    $assets=[Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    function Add-OrchardAsset([string]$name,[string]$path){
        $resolved=(Resolve-Path -LiteralPath $path).Path
        if(!(Test-Path -LiteralPath $resolved -PathType Leaf)){throw "Missing asset: $name"}
        $assets.Add($name,$resolved)
    }
    Add-OrchardAsset 'OrchardPanorama.png' 'OrchardPanorama.png'
    Add-OrchardAsset 'places.tsv.gz' '..\Catalog\places.tsv.gz'
    # Older updaters require the exact same portable file list for both ZIPs.
    Add-OrchardAsset 'book-202202.pdf' '..\references\Trsni izbor 2022.pdf'
    foreach ($year in 1923,1928,2010,2014,2018,202202,2022,2026) {
        Add-OrchardAsset "pdf-search-$year.gz" "..\Catalog\pdf-search-$year.gz"
    }
    $sources += 'VarietyDetails.cs','/resource:..\Catalog\descriptions.tsv,descriptions.tsv','/resource:..\Catalog\variety-details.tsv,variety-details.tsv'
    $sources += 'ResearchDescriptions.cs','ResearchTraitView.cs','CatalogTraits.cs','/resource:ResearchSources.tsv,ResearchSources.tsv',
        '/resource:ResearchDescriptions.tsv,ResearchDescriptions.tsv','/resource:ResearchTraits.tsv,ResearchTraits.tsv'
    $sources += 'VarietyPhoto.cs','/resource:..\Catalog\variety-photos.tsv,variety-photos.tsv'
    $sources += '/resource:CultivarOrigins.tsv,CultivarOrigins.tsv'
    $sources += '/resource:..\Catalog\species-photos.tsv,species-photos.tsv','/resource:CultivarArtwork.tsv,CultivarArtwork.tsv'
    $species = Import-Csv '..\Catalog\species.tsv' -Delimiter "`t" -Encoding UTF8
    $images = Import-Csv '..\Catalog\species-photos.tsv' -Delimiter "`t" -Encoding UTF8
    # Artwork variants do not add picker entries or change saved species IDs.
    $variants = Import-Csv 'CultivarArtwork.tsv' -Delimiter "`t" -Encoding UTF8 | Sort-Object Species,Artwork -Unique
    $variantImages = foreach ($variant in $variants) {
        $parent = @($species | Where-Object Name -CEQ $variant.Species)
        if ($parent.Count -ne 1 -or !$variant.Artwork.StartsWith($parent[0].SpeciesId + '-')) {
            throw "Invalid cultivar artwork: $($variant.Artwork)"
        }
        [PSCustomObject]@{Name=$variant.Species; SpeciesId=$variant.Artwork}
    }
    $species += $variantImages
    $species += [PSCustomObject]@{Name='Flat peach'; SpeciesId='flat-peach'}
    # Male flowers follow the catalog's pollinator flag independently of fruit colors.
    $species += [PSCustomObject]@{Name='Kiwi'; SpeciesId='kiwi-male'}
    $species += [PSCustomObject]@{Name='Kiwiberry'; SpeciesId='kiwiberry-male'}
    $species += [PSCustomObject]@{Name='Arctic kiwi'; SpeciesId='arctic-kiwi-male'}
    if ($images.Count -ne $species.Count -or ($species.SpeciesId | Sort-Object -Unique).Count -ne $species.Count) {
        throw 'Expected one image per unique catalog species ID.'
    }
    foreach ($plant in $species) {
        $id = $plant.SpeciesId
        $matchesById = @($images | Where-Object { $_.SpeciesId -ceq $id })
        $photo = $matchesById[0]
        if ($id -cnotmatch '^[a-z0-9-]+$' -or $matchesById.Count -ne 1 -or $photo.Species -cne $plant.Name -or
            $photo.File -cne "$id.jpg" -or !$photo.Source -or !$photo.Created -or !(Test-Path -LiteralPath "..\Catalog\species-photos\$id.jpg" -PathType Leaf) -or
            !(Test-Path -LiteralPath "..\references\fruit-icons\$id.png" -PathType Leaf)) {
            throw "Missing or inconsistent species image for $id."
        }
        Add-OrchardAsset "Species.$id.jpg" "..\Catalog\species-photos\$id.jpg"
    }
    if (Test-Path OrchardLocation.local.cs) { $sources += 'OrchardLocation.local.cs' }
    else { $sources += 'OrchardLocation.example.cs' }
    foreach ($file in (Import-Csv '..\Catalog\variety-photos.tsv' -Delimiter "`t" -Encoding UTF8).File | Sort-Object -Unique) {
        Add-OrchardAsset ("Variety."+$file) ("..\Catalog\variety-photos\"+$file)
    }
    $icons = Get-ChildItem -LiteralPath '..\references\fruit-icons' -Filter '*.png' -File
    if ($icons.Count -ne $species.Count) { throw "Expected $($species.Count) fruit icons including artwork variants." }
    foreach ($icon in $icons) {
        Add-OrchardAsset ("Fruit."+$icon.Name) $icon.FullName
    }
    $vegetableRoots=@(Import-Csv '..\Catalog\vegetables.tsv' -Delimiter ([char]9) -Encoding UTF8 | Where-Object {$_.Parent -eq ''} | ForEach-Object {$_.Id})
    $vegetableArtwork=@(Import-Csv '..\Catalog\vegetable-artwork.tsv' -Delimiter ([char]9) -Encoding UTF8)
    if($vegetableRoots.Count -ne $vegetableArtwork.Count -or (Compare-Object @($vegetableRoots|Sort-Object) @($vegetableArtwork.CropId|Sort-Object))){throw 'Vegetable artwork register does not match crop catalogue.'}
    foreach($row in $vegetableArtwork){
        $id=$row.CropId
        if($id -notmatch '^[a-z0-9-]+$'){throw "Invalid vegetable artwork ID: $id"}
        Add-OrchardAsset "Vegetable.Photo.$id.jpg" "..\Catalog\vegetable-photos\$id.jpg"
        Add-OrchardAsset "Vegetable.Icon.$id.png" "..\references\vegetable-icons\$id.png"
    }
    # Stable archive: ordinal ordering, fixed timestamps, no variable metadata.
    $names=[string[]]@($assets.Keys);[Array]::Sort($names,[StringComparer]::Ordinal)
    if($LegacyEmbedded){
        $flags += '/define:LEGACY_ASSETS'
        $rsp=[IO.Path]::GetTempFileName()
        $resources=foreach($name in $names){'/resource:"'+$assets[$name]+'",'+$name}
        [IO.File]::WriteAllLines($rsp,[string[]]$resources,[Text.Encoding]::UTF8)
        $sources += "@$rsp"
    }else{
        Add-Type -AssemblyName System.IO.Compression
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $assetDir=Join-Path $target 'Data'; [IO.Directory]::CreateDirectory($assetDir)|Out-Null; $assetPack=Join-Path $assetDir 'My Orchard.assets.zip'
        $packTemp=Join-Path $assetDir ('My-Orchard-assets-'+[guid]::NewGuid().ToString('N')+'.tmp')
        try {
            $archive=[IO.Compression.ZipFile]::Open($packTemp,[IO.Compression.ZipArchiveMode]::Create)
            try{
                foreach($name in $names){
                    $entry=$archive.CreateEntry($name,[IO.Compression.CompressionLevel]::NoCompression)
                    $entry.LastWriteTime=[DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
                    $entry.ExternalAttributes=0
                    $input=[IO.File]::OpenRead($assets[$name]);$output=$entry.Open()
                    try{$input.CopyTo($output)}finally{$output.Dispose();$input.Dispose()}
                }
            }finally{$archive.Dispose()}
            $newHash=(Get-FileHash -LiteralPath $packTemp).Hash
            if((Test-Path -LiteralPath $assetPack) -and (Get-FileHash -LiteralPath $assetPack).Hash -eq $newHash){
                [IO.File]::Delete($packTemp)
            }elseif(Test-Path -LiteralPath $assetPack){
                $backup=Join-Path $assetDir ('My-Orchard-assets-'+[guid]::NewGuid().ToString('N')+'.bak')
                [IO.File]::Replace($packTemp,$assetPack,$backup)
                [IO.File]::Delete($backup)
            }else{
                [IO.File]::Move($packTemp,$assetPack)
            }
        }finally{if(Test-Path -LiteralPath $packTemp){[IO.File]::Delete($packTemp)}}
    }
    if ($Test) {
        & $compiler @flags /define:TEST /r:System.Windows.Forms.dll /out:Test.exe @sources Test.cs SeedTests.cs PofTests.cs MapLoadingTests.cs UpdaterTests.cs
        if ($LASTEXITCODE) { throw 'Test compilation failed.' }
        $testdir = Join-Path $env:TEMP ('MyOrchard-' + [guid]::NewGuid().ToString('N'))
        if($WebViewSmoke){
            & .\Test.exe --webview-bridge-smoke $testdir
            if($LASTEXITCODE){throw 'WebView2 smoke test failed.'}
            # Reproduce Explorer extraction of an internet ZIP in an isolated fixture.
            # Packaged DLLs initially sit beside the EXE, before first-run relocation.
            $fixture=Join-Path $env:TEMP ('MyOrchard-MOTW-'+[guid]::NewGuid().ToString('N'))
            [IO.Directory]::CreateDirectory($fixture)|Out-Null
            try {
                Copy-Item -LiteralPath 'Test.exe' -Destination $fixture
                foreach($name in 'Microsoft.Web.WebView2.Core.dll','WebView2Loader.dll') {
                    $dest=Join-Path $fixture $name
                    Copy-Item -LiteralPath (Join-Path $bridgeDir $name) -Destination $dest
                    Set-Content -LiteralPath $dest -Stream Zone.Identifier -Value "[ZoneTransfer]`r`nZoneId=3"
                }
                if(!$LegacyEmbedded){Copy-Item -LiteralPath $assetPack -Destination $fixture}
                & (Join-Path $fixture 'Test.exe') --webview-marked-bridge-smoke (Join-Path $fixture 'webview')
                if($LASTEXITCODE){throw 'Download-marked WebView2 smoke test failed.'}
            } finally {
                $actual=(Resolve-Path -LiteralPath $fixture).Path
                $temp=(Resolve-Path -LiteralPath $env:TEMP).Path.TrimEnd('\')+'\'
                if($actual.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase) -and (Split-Path $actual -Leaf) -match '^MyOrchard-MOTW-[0-9a-f]{32}$') {
                    # WebView child processes can hold the disposable profile briefly after exit.
                    for($i=0;$i -lt 12 -and (Test-Path -LiteralPath $actual);$i++) {
                        Remove-Item -LiteralPath $actual -Recurse -Force -ErrorAction SilentlyContinue
                        if(Test-Path -LiteralPath $actual){Start-Sleep -Milliseconds 500}
                    }
                    if(Test-Path -LiteralPath $actual){Write-Warning 'Temporary WebView fixture is still closing.'}
                }
            }
        }else{
        & .\Test.exe create $testdir
        if ($LASTEXITCODE) { throw 'Create failed.' }
        & .\Test.exe verify $testdir
        if ($LASTEXITCODE) { throw 'Verify failed.' }
        }
    } else {
        & $compiler @flags /target:winexe '/out:..\My Garden Planner.exe' @sources
        if ($LASTEXITCODE) { throw 'Build failed.' }
    }
} finally {
    if ($rsp) { [IO.File]::Delete($rsp) }
    Pop-Location
}
