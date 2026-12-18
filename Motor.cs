using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;

internal static class Motor
{
    internal static readonly string[] Nombres = {
        "Reparar la imagen de Windows", "Comprobar archivos del sistema",
        "Actualizar aplicaciones", "Abrir el Liberador de espacio", "Buscar actualizaciones de Windows"
    };
    internal static readonly string[] Comandos = {
        "DISM.exe /Online /Cleanup-Image /RestoreHealth", "sfc.exe /scannow",
        "winget.exe upgrade --all", "cleanmgr.exe", "Windows Update · revisar antes de instalar"
    };

    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagesByPackageFamily(string family, ref uint count, IntPtr names, ref uint length, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
    static extern int GetPackagePathByFullName(string name, ref uint length, StringBuilder path);

    // Resuelve el paquete registrado por Windows sin buscar programas en la carpeta actual ni en PATH.
    internal static string WinGet()
    {
        const string familia = "Microsoft.DesktopAppInstaller_8wekyb3d8bbwe";
        uint n=0, len=0;
        if (GetPackagesByPackageFamily(familia, ref n, IntPtr.Zero, ref len, IntPtr.Zero) != 122) return null;
        IntPtr nombres = Marshal.AllocHGlobal(checked((int)n * IntPtr.Size));
        IntPtr datos = Marshal.AllocHGlobal(checked((int)len * 2));
        try
        {
            if (GetPackagesByPackageFamily(familia, ref n, nombres, ref len, datos) != 0) return null;
            for (int i=0; i<n; i++)
            {
                string nombre = Marshal.PtrToStringUni(Marshal.ReadIntPtr(nombres,i*IntPtr.Size));
                uint tam=0;
                if (GetPackagePathByFullName(nombre,ref tam,null)!=122) continue;
                var ruta=new StringBuilder((int)tam);
                if (GetPackagePathByFullName(nombre,ref tam,ruta)!=0) continue;
                string exe=Path.Combine(ruta.ToString(),"winget.exe");
                if (File.Exists(exe)) return exe;
            }
            return null;
        }
        finally { Marshal.FreeHGlobal(datos); Marshal.FreeHGlobal(nombres); }
    }

    internal static int Lanzar(int paso)
    {
        string[] partes = Comandos[paso].Split(new[]{' '},2);
        string exe=paso==2 ? WinGet() : Path.Combine(Environment.SystemDirectory,partes[0]);
        if (exe==null) throw new InvalidOperationException("No se encontró WinGet. Instala o actualiza Instalador de aplicación desde Microsoft Store.");
        var info = new ProcessStartInfo(exe,partes.Length>1 ? partes[1] : "") {
            WorkingDirectory=Environment.SystemDirectory, UseShellExecute=false, CreateNoWindow=false
        };
        using (var p=Process.Start(info))
        {
            p.WaitForExit();
            return p.ExitCode;
        }
    }

    internal static string Secuencia(int[] pasos, Func<int,int> ejecutar, Action<string> log, Func<bool> parar)
    {
        foreach (int i in pasos)
        {
            if (parar()) return "Detenido antes del siguiente paso.";
            log(Motor.Comandos[i]);
            int codigo=ejecutar(i);
            log("Código de salida " + codigo + " (0x" + codigo.ToString("X8") + ")");
            if (codigo==3010) return "Reinicio necesario. Guarda tu trabajo y reinicia manualmente.";
            if (codigo!=0) return "Secuencia detenida en «" + Nombres[i] + "». Revisa el resultado.";
        }
        return "Proceso finalizado. Comprueba los resultados de cada herramienta.";
    }

    static dynamic Com(string id) { return Activator.CreateInstance(Type.GetTypeFromProgID(id,true)); }

    internal static int Actualizar(Action<string> log, Func<string[], int[]> seleccionar, Func<bool> parar)
    {
        if (Com("Microsoft.Update.SystemInfo").RebootRequired) return 3010;
        dynamic sesion=Com("Microsoft.Update.Session");
        sesion.ClientApplicationID="Software Mantenimiento Windows 11";
        dynamic busqueda=sesion.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Software'");
        if ((int)busqueda.ResultCode!=2) throw new Exception("Búsqueda incompleta. Revisa Windows Update en Configuración.");
        var titulos=new List<string>();
        var indices=new List<int>();
        for(int i=0; i<busqueda.Updates.Count; i++)
        {
            dynamic u=busqueda.Updates.Item(i);
            if (!u.EulaAccepted || u.InstallationBehavior.CanRequestUserInput || u.BrowseOnly)
            {
                log("Revisar en Configuración · " + u.Title);
                continue;
            }
            titulos.Add((string)u.Title);
            indices.Add(i);
        }
        if (titulos.Count==0) { log("No hay actualizaciones aplicables desde esta herramienta."); return 0; }
        if (parar()) return 0;
        int[] elegidas=seleccionar(titulos.ToArray());
        if (elegidas.Length==0) { log("Instalación omitida por el usuario."); return 0; }
        dynamic lista=Com("Microsoft.Update.UpdateColl");
        foreach(int i in elegidas)
        {
            dynamic u=busqueda.Updates.Item(indices[i]);
            if (elegidas.Length>1 && (int)u.InstallationBehavior.Impact==2)
                throw new Exception("Instala por separado la actualización exclusiva " + titulos[i]);
            lista.Add(u);
            log("Seleccionada · " + titulos[i]);
        }
        if (parar()) return 0;
        log("Descargando actualizaciones…");
        dynamic descarga=sesion.CreateUpdateDownloader();
        descarga.Updates=lista;
        dynamic resultado=descarga.Download();
        if ((int)resultado.ResultCode!=2) throw new Exception("Descarga incompleta. No se inició la instalación. HRESULT " + ((int)resultado.HResult).ToString("X8"));
        if (parar()) { log("Instalación detenida después de descargar."); return 0; }
        dynamic instalador=sesion.CreateUpdateInstaller();
        instalador.Updates=lista;
        if (instalador.RebootRequiredBeforeInstallation) return 3010;
        log("Instalando. No apagues el equipo…");
        dynamic fin=instalador.Install();
        for(int i=0;i<lista.Count;i++)
        {
            dynamic r=fin.GetUpdateResult(i);
            log(((int)r.ResultCode==2 ? "Instalada" : "Revisar · HRESULT " + ((int)r.HResult).ToString("X8")) + " · " + lista.Item(i).Title);
        }
        if (fin.RebootRequired) log("Windows requiere que reinicies manualmente.");
        if ((int)fin.ResultCode!=2) return 1;
        return fin.RebootRequired ? 3010 : 0;
    }
}
