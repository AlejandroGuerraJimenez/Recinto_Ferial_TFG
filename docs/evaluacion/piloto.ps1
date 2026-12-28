param([Parameter(Mandatory=$true)][ValidateSet("comprobar","instalar","extraer")][string]$Accion,
      [ValidatePattern('^[0-9a-f]{32}$')][string]$Sesion,
      [ValidateSet("V1","V2")][string]$Version = "V1")
$ErrorActionPreference = "Stop"
$adb = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
$archivo = if ($Version -eq "V2") { "Feria_TFG_Piloto_V2.apk" } else { "Feria_TFG_Piloto.apk" }
$apk = Join-Path $PSScriptRoot "..\..\build\$archivo"
$paquete = "com.ulpgc.feria_tfg.piloto"
if (!(Test-Path $adb)) { $adb = (Get-Command adb).Source }
$lista = & $adb devices
$lista | Write-Output
if ($Accion -eq "comprobar") { exit $LASTEXITCODE }
$equipos = @($lista | Where-Object { $_ -match "\sdevice$" })
if ($equipos.Count -ne 1) { throw "Conecta un solo visor y acepta la depuracion USB dentro de las Quest." }
$serial = ($equipos[0] -split "\s+")[0]
if ($Accion -eq "instalar") {
    if (!(Test-Path $apk)) { throw "No se encuentra el APK del piloto." }
    Write-Output "$archivo  SHA-256 $((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash)"
    & $adb -s $serial install -r $apk
    if ($LASTEXITCODE -ne 0) { throw "Fallo de instalacion. Conserva el mensaje de ADB." }
    & $adb -s $serial shell pm path $paquete
    exit $LASTEXITCODE
}
$base = "/sdcard/Android/data/$paquete/files/Evaluacion"
$listaSesiones = & $adb -s $serial shell ls -1t $base
if ($LASTEXITCODE -ne 0) { throw "No se pudo consultar la lista de sesiones." }
$sesiones = @($listaSesiones | Where-Object { $_ -cmatch '^[0-9a-f]{32}$' })
if (!$sesiones.Count) { throw "No hay sesiones disponibles." }
if (!$Sesion) { $Sesion = $sesiones[0] }
if ($Sesion -cnotin $sesiones) { throw "La sesion indicada no existe." }
Write-Output "Sesion seleccionada: $Sesion"
$destino = Join-Path $HOME ("FeriaPiloto\" + (Get-Date -Format "yyyyMMdd-HHmmss-fff"))
New-Item -ItemType Directory -Path $destino | Out-Null
& $adb -s $serial pull "$base/$Sesion" $destino
if ($LASTEXITCODE -ne 0) { throw "No se recuperaron los datos del piloto." }
$capturas = @(Get-ChildItem $destino -Recurse -File -Filter frames.csv)
if (!$capturas.Count) { throw "No se encontraron capturas." }
foreach ($f in $capturas) {
    & python -B "$PSScriptRoot\analizar.py" $f.FullName
    if ($LASTEXITCODE -ne 0) { throw "Revisa la captura $($f.FullName)" }
    Write-Output $f.DirectoryName
    $registro = Join-Path $f.DirectoryName "eventos.csv"
    if (Test-Path $registro) {
        foreach ($fila in (Import-Csv $registro)) {
            if ($fila.evento -match '^descartadas_(\d+)$') {
                Write-Warning "Captura parcial. Faltan $($Matches[1]) muestras. Repetir antes de comparar rendimiento."
            }
        }
    }
    $eventos = Join-Path $f.DirectoryName "eventos.resumen.csv"
    if (!(Test-Path $eventos)) { Write-Warning "Falta eventos.resumen.csv"; continue }
    $movimientos = @(Import-Csv $eventos)
    $movimientos | Format-Table
    $esperados = foreach ($fila in (Import-Csv "$PSScriptRoot\visitas_piloto.csv")) {
        foreach ($fase in "entrada","regreso") {
            "$($fila.escena)/$($fila.visita)/$fase/completa"
        }
    }
    $reales = foreach ($m in $movimientos) { "$($m.escena)/$($m.visita)/$($m.fase)/$($m.estado)" }
    if (($esperados -join "|") -ceq ($reales -join "|")) {
        Write-Output "OK: 12 visitas y 24 transiciones completas en el orden previsto."
    } else {
        Write-Warning "Revisa las entradas, regresos y orden de las visitas de esta sesion."
    }
    $resumen = @(Import-Csv (Join-Path $f.DirectoryName "frames.resumen.csv"))
    if (!$resumen.Count) { Write-Warning "Sin fotogramas"; continue }
    if ($resumen | Where-Object { !$_.hz }) { Write-Warning "Hay intervalos sin frecuencia XR." }
    foreach ($metrica in "cpu","gpu") {
        if (!($resumen | Where-Object { $_.metrica -eq $metrica -and [int]$_.n -gt 0 })) {
            Write-Warning "Sin muestras de $metrica."
        }
    }
}
Write-Output "Datos y resumenes en $destino"

