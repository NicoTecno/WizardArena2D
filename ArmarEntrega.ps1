# Arma la carpeta de entrega del proyecto final y, si WinRAR está instalado, el .rar.
# Uso (desde PowerShell, en la carpeta del proyecto):
#   .\ArmarEntrega.ps1 -Nombre "proyecto-final-unity2d_COMISION_APELLIDO_NOMBRE"
# Antes: generar el build con Tools > WizardArena > Generar build de Windows
# y dejar el informe en PDF dentro de la carpeta Entrega\informe.

param(
    [Parameter(Mandatory = $true)][string]$Nombre
)

$ErrorActionPreference = "Stop"
$raiz = $PSScriptRoot
$build = Join-Path $raiz "Builds\Windows"
$exe = Get-ChildItem -Path $build -Filter *.exe -ErrorAction SilentlyContinue | Where-Object { $_.Name -notlike "UnityCrashHandler*" } | Select-Object -First 1

if (-not $exe) {
    Write-Host "No encontré el build en $build. Generalo primero desde Unity: Tools > WizardArena > Generar build de Windows." -ForegroundColor Red
    exit 1
}

$destino = Join-Path $raiz "Entrega\$Nombre"
if (Test-Path $destino) { Remove-Item $destino -Recurse -Force }
New-Item -ItemType Directory -Path $destino | Out-Null

# 1) Proyecto de Unity (sin las carpetas que Unity regenera: Library, Temp, Logs, obj, UserSettings)
$proyecto = Join-Path $destino "Proyecto_Unity"
foreach ($carpeta in "Assets", "Packages", "ProjectSettings") {
    robocopy (Join-Path $raiz $carpeta) (Join-Path $proyecto $carpeta) /E /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Falló la copia de $carpeta" }
}
foreach ($archivo in ".gitignore", ".gitattributes") {
    if (Test-Path (Join-Path $raiz $archivo)) { Copy-Item (Join-Path $raiz $archivo) $proyecto }
}

# 2) Build (el .exe con su carpeta _Data y las DLL)
robocopy $build (Join-Path $destino "Build") /E /NFL /NDL /NJH /NJS /NP /XF ultimo_build.txt /XD "*_BurstDebugInformation_DoNotShip" "*_BackUpThisFolder_ButDontShipItWithYourGame" | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Falló la copia del build" }

# 3) Informe en PDF
$pdfs = Get-ChildItem -Path (Join-Path $raiz "Entrega\informe") -Filter *.pdf -ErrorAction SilentlyContinue
foreach ($pdf in $pdfs) { Copy-Item $pdf.FullName $destino }
if (-not $pdfs) { Write-Host "Aviso: no encontré el PDF del informe en Entrega\informe." -ForegroundColor Yellow }

Write-Host "Carpeta lista: $destino" -ForegroundColor Green

# 4) .rar (solo si WinRAR está instalado)
$rar = @("$env:ProgramFiles\WinRAR\Rar.exe", "${env:ProgramFiles(x86)}\WinRAR\Rar.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($rar) {
    $archivoRar = Join-Path $raiz "Entrega\$Nombre.rar"
    if (Test-Path $archivoRar) { Remove-Item $archivoRar -Force }
    & $rar a -r -ep1 -idq $archivoRar "$destino\*"
    Write-Host "RAR listo: $archivoRar" -ForegroundColor Green
}
else {
    Write-Host "WinRAR no está instalado: comprimí la carpeta $destino a .rar a mano (clic derecho > WinRAR > Añadir al archivo)." -ForegroundColor Yellow
}
