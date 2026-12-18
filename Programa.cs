using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Software Mantenimiento Windows 11")]
[assembly: AssemblyProduct("Software Mantenimiento Windows 11")]
[assembly: AssemblyVersion("1.2026.12.18")]
[assembly: AssemblyFileVersion("1.2026.12.18")]

internal class Programa : Form
{
    readonly CheckBox[] pasos = new CheckBox[5];
    readonly Button iniciar = new Button { Text="Iniciar mantenimiento", AutoSize=true };
    readonly Button detener = new Button { Text="Parar tras este paso", Enabled=false, AutoSize=true };
    readonly TextBox registro = new TextBox { Multiline=true, ReadOnly=true, ScrollBars=ScrollBars.Vertical, Dock=DockStyle.Fill, BackColor=Color.White };
    readonly Label estado = new Label { Text="Listo para empezar", AutoSize=true, Anchor=AnchorStyles.Left };
    volatile bool parar;
    bool ocupado;

    [STAThread] static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool unica;
        using (var instancia=new Mutex(true,@"Local\DM-MantenimientoWindows11",out unica))
        {
            if (!unica) { MessageBox.Show("Ya hay una ventana de mantenimiento abierta."); return; }
            Application.Run(new Programa());
        }
    }

    internal Programa()
    {
        Text=Application.ProductName;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Font=new Font("Segoe UI",10);
        BackColor=Color.FromArgb(245,248,251);
        ForeColor=Color.FromArgb(22,43,61);
        AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(780,645);
        MinimumSize=new Size(720,635);
        StartPosition=FormStartPosition.CenterScreen;
        var panel=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=11, Padding=new Padding(23), AutoScroll=true };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        for(int i=0;i<11;i++)panel.RowStyles.Add(i==9 ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.AutoSize));
        Controls.Add(panel);
        var titulo=new FlowLayoutPanel { Dock=DockStyle.Top, AutoSize=true };
        titulo.Controls.Add(new PictureBox { Image=Icon.ToBitmap(), Size=new Size(40,40), SizeMode=PictureBoxSizeMode.Zoom });
        titulo.Controls.Add(new Label { Text="Mantenimiento de Windows 11", Font=new Font(Font.FontFamily,19,FontStyle.Bold), AutoSize=true });
        panel.Controls.Add(titulo,0,0);
        panel.Controls.Add(new Label { Text="Elige las tareas. Se ejecutarán en orden y se detendrán si alguna devuelve un error.", AutoSize=true, Margin=new Padding(3,6,3,12) },0,1);
        for(int i=0;i<pasos.Length;i++)
        {
            var fila=new TableLayoutPanel { ColumnCount=2, RowCount=1, Dock=DockStyle.Top, AutoSize=true, BackColor=Color.White, Padding=new Padding(7) };
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,48));
            fila.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,52));
            pasos[i]=new CheckBox { Text=Motor.Nombres[i], AutoSize=true, Checked=i<4, Anchor=AnchorStyles.Left };
            fila.Controls.Add(pasos[i],0,0);
            fila.Controls.Add(new Label { Text=Motor.Comandos[i], ForeColor=Color.FromArgb(61,89,109), Anchor=AnchorStyles.Left, AutoSize=true, Font=new Font(Font.FontFamily,9) },1,0);
            panel.Controls.Add(fila,0,2+i);
        }
        var botones=new FlowLayoutPanel { AutoSize=true, Dock=DockStyle.Top, Padding=new Padding(0,5,0,5) };
        iniciar.BackColor=Color.FromArgb(16,87,73);
        iniciar.ForeColor=Color.White;
        iniciar.FlatStyle=FlatStyle.Flat;
        botones.Controls.Add(iniciar); botones.Controls.Add(detener);
        panel.Controls.Add(botones,0,7);
        panel.Controls.Add(estado,0,8);
        panel.Controls.Add(registro,0,9);
        panel.Controls.Add(new Label { Text="v"+Application.ProductVersion, AutoSize=true, Anchor=AnchorStyles.Right },0,10);
        registro.Text="Guarda tu trabajo y conecta el equipo a la corriente. Algunas tareas abren su propia ventana. La aplicación no reinicia Windows automáticamente.";
        iniciar.Click+=async delegate { await Ejecutar(); };
        detener.Click+=delegate { parar=true; detener.Enabled=false; Log("Se terminará la operación en curso antes de parar."); };
        FormClosing+=(s,e)=>{ if(ocupado && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Log("Espera a que termine el paso actual antes de cerrar.");} };
    }

    void Log(string mensaje)
    {
        if(InvokeRequired) { Invoke(new Action<string>(Log),mensaje); return; }
        registro.AppendText(DateTime.Now.ToString("HH:mm:ss")+"   "+mensaje+Environment.NewLine);
    }

    int[] Seleccionar(string[] nombres)
    {
        if(InvokeRequired) return (int[])Invoke(new Func<string[],int[]>(Seleccionar),new object[]{nombres});
        if(parar) return new int[0];
        using(var dialogo=new Form { Text="Windows Update", Font=Font, StartPosition=FormStartPosition.CenterParent, ClientSize=new Size(710,380), MinimumSize=new Size(520,300), MinimizeBox=false })
        {
            var lista=new CheckedListBox { Dock=DockStyle.Fill, CheckOnClick=true, HorizontalScrollbar=true };
            lista.Items.AddRange(nombres);
            var aceptar=new Button { Text="Descargar e instalar", AutoSize=true, DialogResult=DialogResult.OK, Enabled=false };
            var omitir=new Button { Text="Omitir", AutoSize=true, DialogResult=DialogResult.Cancel };
            var barra=new FlowLayoutPanel { Dock=DockStyle.Bottom, AutoSize=true };
            barra.Controls.Add(aceptar);barra.Controls.Add(omitir);
            lista.ItemCheck+=(s,e)=>aceptar.Enabled=lista.CheckedIndices.Count+(e.NewValue==CheckState.Checked?1:-1)>0;
            dialogo.CancelButton=omitir;
            dialogo.Controls.Add(lista);
            dialogo.Controls.Add(barra);
            dialogo.Controls.Add(new Label { Text="Marca las actualizaciones que deseas instalar. Pueden requerir reinicio.", AutoSize=true, Dock=DockStyle.Top, Padding=new Padding(8) });
            return dialogo.ShowDialog(this)==DialogResult.OK ? lista.CheckedIndices.Cast<int>().ToArray() : new int[0];
        }
    }

    async Task Ejecutar()
    {
        int[] plan=Enumerable.Range(0,pasos.Length).Where(i=>pasos[i].Checked).ToArray();
        if(plan.Length==0){estado.Text="Elige al menos una tarea.";return;}
        string resumen=String.Join("\r\n",plan.Select(i=>"• "+Motor.Nombres[i]));
        if(MessageBox.Show(this,resumen+"\r\n\r\nGuarda tu trabajo. WinGet puede cerrar aplicaciones. El Liberador te pedirá elegir qué borrar. ¿Continuar?",
            Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        ocupado=true; parar=false; iniciar.Enabled=false; detener.Enabled=true;
        foreach(var paso in pasos)paso.Enabled=false;
        registro.Clear();
        try
        {
            string fin=await Task.Run(()=>Motor.Secuencia(plan,i=>{
                Invoke(new Action(()=>estado.Text=Motor.Nombres[i]+"…"));
                return i==4 ? Motor.Actualizar(Log,Seleccionar,()=>parar) : Motor.Lanzar(i);
            },Log,()=>parar));
            estado.Text=fin;
            Log(fin);
        }
        catch(Exception ex){estado.Text="No se pudo completar el mantenimiento.";Log(ex.GetBaseException().Message);}
        finally
        {
            ocupado=false; iniciar.Enabled=true; detener.Enabled=false;
            foreach(var paso in pasos)paso.Enabled=true;
        }
    }
}
