using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly:AssemblyTitle("OrbitDock Setup")]
[assembly:AssemblyProduct("OrbitDock Setup")]
[assembly:AssemblyVersion("4.0.0.0")]
static class Setup {
    const string caption="OrbitDock Setup";
    static string folder(Environment.SpecialFolder location){
        string result=Environment.GetFolderPath(location);
        if(String.IsNullOrWhiteSpace(result))throw new IOException("Windows could not locate "+location+".");
        return result;
    }
    static string extract(string dir){
        Directory.CreateDirectory(dir);
        string destination=Path.Combine(dir,"OrbitDock.exe");
        string temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("OrbitDock.Payload")){
                if(stream==null)throw new InvalidDataException("The application is missing from this installer.");
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.CopyTo(file);
            }
            var payload=AssemblyName.GetAssemblyName(temp);
            if(payload.Name!="OrbitDock")throw new InvalidDataException("Unexpected application in installer.");
            if(File.Exists(destination)){
                var existing=AssemblyName.GetAssemblyName(destination);
                if(existing.Name!="OrbitDock"||existing.Version>payload.Version)
                    throw new IOException("The destination contains a different application or a newer build. No files were changed.");
                File.Replace(temp,destination,null);
            }else File.Move(temp,destination);
            return destination;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }

    static void shortcut(string directory,string target){
        Directory.CreateDirectory(directory);
        string path=Path.Combine(directory,"OrbitDock.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        dynamic link=null;
        try{
            link=shell.CreateShortcut(path);
            if(File.Exists(path)&&!String.Equals((string)link.TargetPath,target,StringComparison.OrdinalIgnoreCase))
                throw new IOException("A different shortcut already uses "+path+". Rename it before retrying.");
            link.TargetPath=target;
            link.Arguments="";
            link.WorkingDirectory=Path.GetDirectoryName(target);
            link.IconLocation=target+",0";
            link.Description="Open OrbitDock";
            link.Save();
        }finally{
            if(link!=null)Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
        }
    }
    static bool confirm(string directory,out bool desktop){
        using(var f=new Form{Text=caption,StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10),AutoScaleMode=AutoScaleMode.Dpi,
            AutoScaleDimensions=new SizeF(96,96),ClientSize=new Size(512,256),Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),
            BackColor=Color.FromArgb(19,21,22),ForeColor=Color.White}){
            var optional=new CheckBox{Text="Also add a desktop shortcut",Bounds=new Rectangle(24,144,464,32)};
            var install=new Button{Text="Install",DialogResult=DialogResult.OK,BackColor=Color.FromArgb(123,228,192),ForeColor=Color.Black,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(352,196,136,36)};
            var cancel=new Button{Text="Cancel",DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(224,196,112,36)};
            f.Controls.AddRange(new Control[]{
                new Label{Text="Install OrbitDock for this Windows user",Bounds=new Rectangle(24,16,464,32)},
                new TextBox{Text=directory,ReadOnly=true,Bounds=new Rectangle(24,48,464,28),BackColor=Color.FromArgb(37,40,42),ForeColor=Color.White},
                new Label{Text="Setup adds a Start menu shortcut and replaces an older copy in this folder. Your saved profiles stay on this PC.",Bounds=new Rectangle(24,88,464,52)},
                optional,cancel,install
            });
            f.AcceptButton=install;f.CancelButton=cancel;
            bool yes=f.ShowDialog()==DialogResult.OK;
            desktop=optional.Checked;
            return yes;
        }
    }
    [STAThread] static int Main(string[] args){
        // Extraction-only test uses a fresh sibling directory and never touches Windows shell folders.
        if(args.Length==1&&args[0]=="--test-extract"){
            try{
                string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"extract-test-"+Guid.NewGuid().ToString("N"));
                extract(dir);extract(dir);
                shortcut(dir,Path.Combine(dir,"OrbitDock.exe"));
                return File.Exists(Path.Combine(dir,"OrbitDock.lnk"))?0:2;
            }catch(Exception ex){
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"setup-test-error.log"),ex.ToString());
                return 1;
            }
        }
        if(args.Length!=0)return 2;
        Application.EnableVisualStyles();
        string installed=null;
        try{
            string directory=Path.Combine(folder(Environment.SpecialFolder.LocalApplicationData),"Programs","OrbitDock");
            bool desktop;
            if(!confirm(directory,out desktop))return 0;
            bool first;
            using(var gate=new Mutex(false,"FruitCrewLibrary6",out first)){
                if(!first)throw new IOException("OrbitDock is open. Finish playing, exit OrbitDock from the system tray and try again.");
                installed=extract(directory);
                shortcut(folder(Environment.SpecialFolder.Programs),installed);
                if(desktop)shortcut(folder(Environment.SpecialFolder.DesktopDirectory),installed);
            }
            MessageBox.Show("OrbitDock is installed. Open it from the Start menu before you launch Roblox.",caption);
            return 0;
        }catch(Exception e){
            string info=installed==null?"Setup could not complete.":"OrbitDock was installed at "+installed+" but a shortcut could not be created.";
            MessageBox.Show(info+Environment.NewLine+Environment.NewLine+e.Message,caption,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }
    }
}
