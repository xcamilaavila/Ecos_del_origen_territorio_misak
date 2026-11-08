param([Parameter(Mandatory=$true)][string]$Destino)
$ErrorActionPreference='Stop'
$target=[IO.Path]::GetFullPath($Destino)
if(Test-Path -LiteralPath $target){throw 'El destino ya existe. Selecciona una carpeta nueva para no sobrescribir nada.'}
$archive=Join-Path $PSScriptRoot 'ProyectoCompleto.zip'
$report=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'verificacion.json') -Raw -Encoding UTF8|ConvertFrom-Json
if((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant() -ne $report.sha256){throw 'El ZIP no coincide con su hash de verificación.'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($archive,$target)
$manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Raw -Encoding UTF8|ConvertFrom-Json
foreach($entry in $manifest.files){
    $path=Join-Path $target $entry.path
    if(!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $entry.sha256){throw ('No coincide el archivo restaurado: '+$entry.path)}
}
Write-Output ('Proyecto restaurado y verificado en: '+$target)
