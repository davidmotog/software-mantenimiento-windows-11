# Software Mantenimiento Windows 11

Herramienta de escritorio en español para ejecutar tareas de mantenimiento de Windows 11. Puedes elegir las tareas, revisar el orden y consultar el código de salida de cada comando.

**[Descargar Mantenimiento-Windows-11.exe](https://github.com/davidmotog/software-mantenimiento-windows-11/releases/latest/download/Mantenimiento-Windows-11.exe)** · [Ver publicaciones](https://github.com/davidmotog/software-mantenimiento-windows-11/releases)

![Ventana principal de Mantenimiento de Windows 11](docs/ventana.png)

## Cómo usarlo

1. Guarda tu trabajo y conecta el equipo a la corriente. Ejecuta el programa y confirma el aviso de administrador de Windows. Al abrir la ventana no empieza ninguna tarea.
2. Elige las tareas y pulsa **Iniciar mantenimiento**. Revisa la lista y confirma. Atiende las preguntas de los instaladores y del Liberador de espacio.
3. Espera al resultado. **Parar tras este paso** evita iniciar la siguiente operación sin interrumpir una reparación en curso. Si Windows solicita reiniciar, hazlo manualmente.

Las primeras cuatro tareas están marcadas inicialmente y respetan el orden de esta cadena de CMD.

```bat
DISM /Online /Cleanup-Image /RestoreHealth && sfc /scannow && winget upgrade --all && cleanmgr
```

| Tarea | Qué hace |
| --- | --- |
| DISM | Repara la imagen de Windows. Puede necesitar conexión a Internet. |
| SFC | Comprueba los archivos protegidos del sistema e intenta repararlos. |
| WinGet | [Actualiza las aplicaciones compatibles](https://learn.microsoft.com/windows/package-manager/winget/upgrade). Puede cerrar programas o pedir intervención. Requiere el Instalador de aplicación de Microsoft. |
| Liberador de espacio | Abre la herramienta de Windows para que elijas qué eliminar. |
| Windows Update | Paso opcional. Busca actualizaciones de software visibles mediante el [agente de Windows Update](https://learn.microsoft.com/windows/win32/wua_sdk/searching--downloading--and-installing-updates). Solo descarga e instala las que marques y confirmes. |

Si una tarea devuelve un código distinto de cero, se detiene la secuencia como con `&&`. Esto también puede suceder cuando WinGet no encuentra versiones nuevas. Para continuar, selecciona solo las tareas pendientes. Un código cero indica que terminó el comando y no garantiza que se hayan reparado todos los problemas.

Windows Update respeta la configuración del equipo. Las actualizaciones opcionales, de controladores, con licencia pendiente o que requieren interacción se dejan para Configuración. La aplicación no fuerza reinicios ni acepta acuerdos de licencia por ti. En equipos corporativos consulta con TI antes de instalar cambios.

## Comprobar la descarga

Esta versión se distribuye sin firma Authenticode mientras se configura SignPath. Windows puede mostrar «Editor desconocido». Compara la salida de PowerShell con [SHA256SUMS.txt](https://github.com/davidmotog/software-mantenimiento-windows-11/releases/latest/download/SHA256SUMS.txt).

```powershell
Get-FileHash .\Mantenimiento-Windows-11.exe -Algorithm SHA256
```

## Compilación y pruebas

Usa Windows PowerShell 5.1 y .NET Framework 4.8. Ejecuta `.\Compilar.ps1` para crear el ejecutable o `.\Probar.ps1` para verificar la secuencia con resultados simulados. Las pruebas no ejecutan reparaciones ni instalan actualizaciones. Falta validar el mantenimiento completo en un equipo de pruebas.

## Licencia

[MIT](LICENSE). Proyecto independiente de Microsoft.
