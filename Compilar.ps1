param([string]$Salida = (Join-Path $PSScriptRoot 'Mantenimiento-Windows-11.exe'))
$ErrorActionPreference = 'Stop'
$csc = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 "/out:$Salida" "/win32icon:$PSScriptRoot\DM.ico" "/win32manifest:$PSScriptRoot\app.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:Microsoft.CSharp.dll "$PSScriptRoot\Programa.cs" "$PSScriptRoot\Motor.cs"
if ($LASTEXITCODE) { throw 'Error de compilacion.' }
Get-Item -LiteralPath $Salida
