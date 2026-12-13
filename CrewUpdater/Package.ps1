param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$Out=[IO.Path]::GetFullPath($Out)
[IO.Directory]::CreateDirectory($Out)|Out-Null
$version=[Reflection.AssemblyName]::GetAssemblyName("$root\Output\Release\SkyCoopClient.dll").Version.ToString(3)
$key=[Security.Cryptography.CngKey]::Open("SkyCoopCrewReleaseV1")
$signer=[Security.Cryptography.ECDsaCng]::new($key)
if(!(Get-Content "$PSScriptRoot\Release.cs" -Raw).Contains([Convert]::ToBase64String($signer.ExportSubjectPublicKeyInfo()))){throw 'Wrong signing key'}
$dir=New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString()))
New-Item "$dir\Mods","$dir\SkyCoopUpdater\$version" -ItemType Directory -Force|Out-Null
foreach($name in 'SkyCoopClient.dll','SkyCoopServer.dll'){
    $file="$root\Output\Release\$name"
    if([Reflection.AssemblyName]::GetAssemblyName($file).Version.ToString(3) -ne $version){throw "Wrong $name"}
    Copy-Item $file "$dir\Mods"
}
foreach($ext in 'exe','dll','deps.json','runtimeconfig.json'){
    Copy-Item "$PSScriptRoot\bin\Release\net6.0\SkyCoopUpdater.$ext" "$dir\SkyCoopUpdater\$version"
}
$zip="$Out\SkyCoop-Crew-Update-$version-win64.zip"
[IO.Compression.ZipFile]::CreateFromDirectory($dir.FullName,$zip)
$source=Get-Content "$root\SkyCoopClient\CrewUpdates.cs" -Raw
$notes=[regex]::Match($source,'const string Notes = "([^"]+)"').Groups[1].Value.Replace('\n',[Environment]::NewLine)
if(!$notes -or $notes.Length -gt 320){throw 'Check patch notes'}
$meta=[ordered]@{Version=$version;Games=@('2.61');Protocol=2;Hash=(Get-FileHash $zip).Hash;Bytes=(Get-Item $zip).Length;Notes=$notes}
$data=[Text.Encoding]::UTF8.GetBytes(($meta|ConvertTo-Json -Compress))
[IO.File]::WriteAllBytes("$Out\crew.json",$data)
[IO.File]::WriteAllBytes("$Out\crew.json.sig",$signer.SignData($data,[Security.Cryptography.HashAlgorithmName]::SHA256))
$signer.Dispose()
$key.Dispose()
$meta
