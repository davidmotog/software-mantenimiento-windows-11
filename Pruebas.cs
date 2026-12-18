using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

internal static class Pruebas
{
    static void Verificar(bool condicion)
    {
        if(!condicion) throw new Exception("Fallo de prueba");
    }

    [STAThread] static void Main(string[] args)
    {
        var orden=new List<int>();
        var plan=new[]{0,1,2,3,4};
        Motor.Secuencia(plan,i=>{orden.Add(i);return 0;},m=>{},()=>false);
        Verificar(String.Join(",",orden)=="0,1,2,3,4");
        orden.Clear();
        Motor.Secuencia(plan,i=>{orden.Add(i);return i==1?1:0;},m=>{},()=>false);
        Verificar(String.Join(",",orden)=="0,1");
        orden.Clear();
        Motor.Secuencia(plan,i=>{orden.Add(i);return 0;},m=>{},()=>orden.Count>0);
        Verificar(orden.Count==1);
        Verificar(Motor.Secuencia(plan,i=>3010,m=>{},()=>false).Contains("Reinicio"));
        Console.WriteLine("Secuencia, parada, errores y reinicio verificados.");
        if(args.Length==0)return;
        Console.WriteLine("WinGet disponible: "+(Motor.WinGet()!=null));
        dynamic lista=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl",true));
        Verificar(lista.Count==0);
        Application.EnableVisualStyles();
        using(var f=new Programa())
        {
            f.ShowInTaskbar=false;
            f.Opacity=0;
            f.Show();
            Application.DoEvents();
            using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height))
            {
                f.Controls[0].DrawToBitmap(bmp,f.ClientRectangle);
                bmp.Save(args[0]);
            }
        }
    }
}
