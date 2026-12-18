$ErrorActionPreference = 'Stop'
$csc = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
$destino = Join-Path $env:TEMP ("prueba-mantenimiento-" + [guid]::NewGuid().ToString('N') + ".exe")
try {
    & $csc /nologo /target:exe /main:Pruebas /codepage:65001 "/out:$destino" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll "$PSScriptRoot\Programa.cs" "$PSScriptRoot\Motor.cs" "$PSScriptRoot\Pruebas.cs"
    if ($LASTEXITCODE) { throw 'Fallo de compilacion' }
    & $destino
    if ($LASTEXITCODE) { throw 'Error en las pruebas' }
} finally {
    if (Test-Path -LiteralPath $destino) { Remove-Item -LiteralPath $destino }
}
