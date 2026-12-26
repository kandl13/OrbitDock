using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Crew {
 IEnumerable<string> backupLines(){
    yield return "OrbitDock3\t"+colorMode;
    foreach(var a in accounts)yield return "P\t"+clean(a.Name,26)+"\t"+clean(a.Group,18)+"\t"+profileId(a.UserId);
    foreach(var e in catalog)if(!invite(e.Url)&&shareable(e)!=null)
       yield return "G\t"+clean(e.Title,60)+"\t"+place(e.Url)+"\t"+(e.Pinned?"1":"0");
 }
 void backup(){
    using(var d=new SaveFileDialog{Title="Personal settings backup",FileName="OrbitDock-backup.txt",Filter="OrbitDock backup|*.txt"}){
      if(d.ShowDialog(this)!=DialogResult.OK)return;
      if(Path.GetFullPath(d.FileName).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("Save backups outside the OrbitDock data folder.");
      File.WriteAllLines(d.FileName,backupLines());
    }
 }
 void restoreBackup(string[] lines,bool ask){
    if(lines.Length==0||!new[]{"OrbitDock3\t0","OrbitDock3\t1","OrbitDock3\t2"}.Contains(lines[0])||lines.Length>3001)throw new FormatException("Choose an OrbitDock 3 settings backup with up to 3,000 items.");
    var profiles=new List<Account>();var games=new List<Entry>();
    foreach(var row in lines.Skip(1)){
        var v=row.Split('\t');
        if(v.Length!=4||String.IsNullOrWhiteSpace(v[1]))throw new FormatException("Invalid backup entry.");
        if(v[0]=="P"&&(v[3]==""||validId(v[3])))profiles.Add(new Account{Name=clean(v[1],26),Group=clean(v[2],18),UserId=v[3]});
        else if(v[0]=="G"&&validId(v[2]))games.Add(new Entry{Title=clean(v[1],60),Url=urlFor(v[2]),Pinned=v[3]=="1"});
        else throw new FormatException("Unsupported backup entry.");
    }
    if(ask&&MessageBox.Show(this,"Merge "+profiles.Count+" profile labels and "+games.Count+" public games and apply the saved theme? Existing entries stay in place. New profiles need a separate sign-in.","Restore settings",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    foreach(var a in profiles){
        if(accounts.Any(x=>String.Equals(x.Name,a.Name,StringComparison.OrdinalIgnoreCase)))continue;
        a.Slot=newSlot();accounts.Add(a);
    }
    foreach(var g in games){var existing=catalog.FirstOrDefault(e=>e.Url==g.Url);if(existing==null)catalog.Add(g);else existing.Pinned|=g.Pinned;}
    colorMode=int.Parse(lines[0].Split('\t')[1]);filterGroup="";applyTheme();storeSettings();
    showList(chosen,true);rebuild(active);
 }
 string diagnostics(){
    return String.Join(Environment.NewLine,new[]{
        "OrbitDock "+typeof(Crew).Assembly.GetName().Version,
        "Windows "+(Environment.Is64BitOperatingSystem?"64-bit":"32-bit")+" / UI scale "+px(100)+"%",
        "Edge detected: "+(edge!=null),
        "Launcher ready: "+ready,
        "Player processes: "+detected,
        "Linked windows: "+accounts.Count(a=>a.Pid!=0),
        "Waiting for a window: "+waiting.Count,
        "Thumbnails: "+artEnabled+" / Snow: "+snowEnabled
    });
 }
 void preferencesDialog(){
   using(var d=dialogBox("OrbitDock   /   Settings",536)){
     note(d,"Launcher theme",18,25,mint);
     var themes=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,Bounds=new Rectangle(24,44,452,30)};
     themes.Items.AddRange(new[]{"Graphite and mint","Graphite and ice blue","Graphite and amber"});themes.SelectedIndex=colorMode;d.Controls.Add(themes);
     var art=new CheckBox{Text="Show Roblox avatars and game thumbnails",Checked=artEnabled,ForeColor=Color.White,Bounds=new Rectangle(24,84,452,30)};d.Controls.Add(art);
     note(d,"Uses public IDs on Roblox. Add an avatar ID under Edit profile. Artwork is cached in memory until you exit.",118,47,muted);
     note(d,"Personal backup",174,23,mint);
     note(d,"Includes names, groups, user IDs, theme and public games. Excludes sign-ins and private invites. Keep this file private.",198,53,muted);
     actionButton(d,"Save backup",24,251,218,false,backup);
     actionButton(d,"Restore backup",254,251,222,false,delegate{
       using(var o=new OpenFileDialog{Filter="OrbitDock backup|*.txt"}){
         if(o.ShowDialog(d)!=DialogResult.OK)return;
         if(new FileInfo(o.FileName).Length>1000000)throw new Exception("Backup too large.");
         restoreBackup(File.ReadAllLines(o.FileName),true);themes.SelectedIndex=colorMode;
       }
     });
     note(d,"Shared updates",309,23,mint);
     note(d,"Choose a trusted synced folder for new EXEs. Checks on startup and every 15 minutes while active. Installs nothing.",334,44,muted);
     string folder=updateDir;
     var path=note(d,folder==""?"Off":folder,380,23,Color.White);path.AutoEllipsis=true;
     actionButton(d,"Choose folder",24,410,159,false,delegate{using(var o=new FolderBrowserDialog{Description="Folder to check for OrbitDock builds"})if(o.ShowDialog(d)==DialogResult.OK)path.Text=folder=o.SelectedPath;});
     actionButton(d,"Check now",195,410,147,false,delegate{if(folder=="")MessageBox.Show(d,"Choose a folder first.");else lookForUpdate(folder,true);});
     actionButton(d,"Turn off",354,410,122,false,delegate{folder="";path.Text="Off";});
     actionButton(d,"GitHub",24,476,100,false,releaseSettings);
     actionButton(d,"Copy diagnostics",136,476,151,false,delegate{
       var info=diagnostics();
       if(MessageBox.Show(d,info+"\r\n\r\nCopy these details to the clipboard?","Diagnostics",MessageBoxButtons.YesNo)==DialogResult.Yes)Clipboard.SetText(info);
     });
     d.AcceptButton=actionButton(d,"Save settings",299,476,177,true,delegate{if(colorMode!=themes.SelectedIndex){customColor=Color.Empty;saveExtra();}colorMode=themes.SelectedIndex;artEnabled=art.Checked;if(updateDir!=folder){nextUpdate=DateTime.MinValue;notified=null;}updateDir=folder;storeSettings();applyTheme();requestArt();d.Close();});
     fit(d,500,536,scale,false);
     #if TEST
     if(testing){
       d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-3500,-3400);d.ShowInTaskbar=false;d.Show();Application.DoEvents();
       using(var pic=new Bitmap(d.Width,d.Height)){d.DrawToBitmap(pic,new Rectangle(Point.Empty,d.Size));pic.Save("work/preview/settings.png",System.Drawing.Imaging.ImageFormat.Png);}
       return;
     }
     #endif
     d.ShowDialog(this);
   }
 }
}




