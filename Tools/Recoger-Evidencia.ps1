param(
    [string]$Adb = "adb",
    [string]$Serial,
    [string]$Destino = "./EvidenciaQuest"
)
$ErrorActionPreference = "Stop"
$adbArgs = @()
if ($Serial) { $adbArgs = @("-s", $Serial) }
& $Adb @adbArgs get-state
if ($LASTEXITCODE) { throw "Conecta y autoriza un Quest por USB. Usa -Serial si hay varios dispositivos." }
New-Item -ItemType Directory -Force -Path $Destino | Out-Null
& $Adb @adbArgs pull "/sdcard/Android/data/cl.taller.soldadurae4/files/Evidencia" $Destino
if ($LASTEXITCODE) { throw "No se pudo copiar. Ejecuta primero una práctica en el APK instalado." }
Write-Output "Evidencia copiada a $Destino"
