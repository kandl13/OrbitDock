using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

partial class Crew {
 Button groupPicker, dashButton, preferences;
 string filterGroup="";
 int colorMode;
 string updateDir="";
 string prefsFile{get{return Path.Combine(root,"orbit3.txt");}}
 static string clean(string value,int max){
    string s=new string((value??"").Where(c=>!char.IsControl(c)).ToArray()).Trim();
    return s.Length<=max?s:s.Substring(0,max);
 }
 static string profileId(string raw){
    var s=(raw??"").Trim();
    if(validId(s))return s;
    var m=Regex.Match(s,@"^(?:https://)?(?:www\.)?roblox\.com/(?:[a-z]{2}(?:-[a-z]{2})?/)?users/([1-9][0-9]{0,18})/profile/?(?:[?#].*)?$",RegexOptions.IgnoreCase);
    return m.Success?m.Groups[1].Value:"";
 }
 void storeSettings(){
    try{Directory.CreateDirectory(root);safeWrite(prefsFile,new[]{colorMode.ToString(),artEnabled?"1":"0",updateDir,snowEnabled?"1":"0"});}
    catch(Exception e){MessageBox.Show(this,e.Message,Text);}
 }
 void readSettings(){
    if(!File.Exists(prefsFile))return;
    try{
      var cfg=File.ReadAllLines(prefsFile);
      if(cfg.Length>0)int.TryParse(cfg[0],out colorMode);
      if(colorMode<0||colorMode>2)colorMode=0;
      artEnabled=cfg.Length<2||cfg[1]!="0";
      if(cfg.Length>3)snowEnabled=cfg[3]=="1";
      if(cfg.Length>2)updateDir=cfg[2];
    }catch(IOException){}
 }
 void applyTheme(){
    Color prev=mint,old=accent;
    mint=new[]{hex("7BE4C0"),hex("92CBF1"),hex("FFC295")}[colorMode];
    accent=mint;
    chosenColor=hex("2A2E30");
    panel=hex("1B1D1F");
    foreach(Control c in Controls){
       if(c.ForeColor==prev)c.ForeColor=mint;else if(c.ForeColor==old)c.ForeColor=accent;
    }
    launch[0].BackColor=mint;library.BackColor=roster.BackColor=panel;query.BackColor=shade;
    for(int j=0;j<tabs.Length;j++)tabs[j].BackColor=j==filter?chosenColor:ink;
    applyExtras();Invalidate(true);
 }
 void showGroup(string name,int preferred){
    filterGroup=name;
    if(filterGroup!=""&&!accounts.Any(a=>a.Group==filterGroup))filterGroup="";
    groupPicker.Text=filterGroup==""?"All groups  ▾":(filterGroup.Length>15?filterGroup.Substring(0,14)+"…":filterGroup)+"  ▾";
    roster.BeginUpdate();
    roster.Items.Clear();
    foreach(var a in accounts)if(filterGroup==""||a.Group==filterGroup)roster.Items.Add(a);
    var picked=roster.Items.Cast<Account>().FirstOrDefault(a=>a.Slot==preferred)??roster.Items.Cast<Account>().FirstOrDefault();
    roster.SelectedItem=picked;
    roster.EndUpdate();renderedRows.Clear();
    select(picked==null?-1:picked.Slot);
    accountCount.Text=roster.Items.Count+"";
    roster.Invalidate();
 }
 ContextMenuStrip groupMenu;
 void groupOptions(){
    if(streamer)return;
    if(groupMenu==null)groupMenu=ownedMenu();
    if(groupMenu.Visible)return;
    while(groupMenu.Items.Count!=0)groupMenu.Items[0].Dispose();
    menuAction(groupMenu,"All groups",delegate{showGroup("",active);});
    foreach(var g in accounts.Select(a=>a.Group).Where(s=>!String.IsNullOrEmpty(s)).Distinct().OrderBy(s=>s)){
       string key=g;
       menuAction(groupMenu,key.Replace("&","&&"),delegate{showGroup(key,active);});
    }
    menuAction(groupMenu,"Edit selected profile…",delegate{if(current!=null)accountDialog(false);else accountDialog(true);});
    presentMenu(groupMenu,groupPicker);
 }
 Form dialogBox(string title,int h){
    return new Form{Text=title,Icon=Icon,ClientSize=new Size(500,h),BackColor=ink,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10)};
 }
 Label note(Form d,string text,int y,int height,Color color){
    var l=new Label{Text=text,UseMnemonic=false,ForeColor=color,Bounds=new Rectangle(24,y,452,height)};
    d.Controls.Add(l);return l;
 }
 Button actionButton(Form d,string text,int x,int y,int w,bool primary,Action run){
    var b=new ClearButton{Text=text,ForeColor=primary?ink:Color.White,BackColor=primary?mint:shade,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(x,y,w,38),Cursor=Cursors.Hand};
    b.Click+=delegate{try{run();}catch(Exception e){MessageBox.Show(d,e.Message,Text);}};
    d.Controls.Add(b);return b;
 }
 TextBox textField(Form d,string value,int y,int len){
    var b=new TextBox{Bounds=new Rectangle(24,y,452,30),BackColor=panel,ForeColor=Color.White,MaxLength=len,Text=value,BorderStyle=BorderStyle.FixedSingle};
    d.Controls.Add(b);return b;
 }
 void accountDialog(bool add){
    using(var d=dialogBox(add?"Add account":"Edit account",356)){
      note(d,"Profile name",20,23,mint);
      var name=textField(d,add?"":current.Name,46,26);
      note(d,"Group   /   Choose one or type a new name",90,23,mint);
      var group=new ComboBox{Bounds=new Rectangle(24,116,452,30),MaxLength=18,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White};
      group.Items.AddRange(accounts.Select(a=>a.Group).Where(t=>!String.IsNullOrEmpty(t)).Distinct().Cast<object>().ToArray());
      group.Text=add?filterGroup:current.Group;d.Controls.Add(group);
      note(d,"Roblox user ID or public profile link   /   Optional",161,23,mint);
      var id=textField(d,add?"":current.UserId,186,180);
      note(d,"The ID is for artwork only. You can turn artwork off in Settings. Sign in separately through Edge after saving.",228,62,muted);
      d.AcceptButton=actionButton(d,"Save profile",327,296,149,true,delegate{
          string n=clean(name.Text,26),u=profileId(id.Text);
          if(n==""||accounts.Any(x=>(add||x!=current)&&String.Equals(n,x.Name,StringComparison.OrdinalIgnoreCase))){MessageBox.Show(d,"Enter a unique profile name.");return;}
          if(u==""&&id.Text.Trim()!=""){MessageBox.Show(d,"Enter a numeric Roblox user ID or a roblox.com/users/…/profile link.");return;}
          var a=add?new Account{Slot=newSlot()}:current;
          a.Name=n;a.Group=clean(group.Text,18);a.UserId=u;
          if(add)accounts.Add(a);
          if(filterGroup!=""&&filterGroup!=a.Group)filterGroup="";
          rebuild(a.Slot);d.Close();
      });
      actionButton(d,"Cancel",206,296,110,false,()=>d.Close()).DialogResult=DialogResult.Cancel;
      fit(d,500,356,scale,false);d.ShowDialog(this);
    }
 }
 static Version newest(string folder,Version baseline=null){
    var running=baseline??typeof(Crew).Assembly.GetName().Version;
    if(String.IsNullOrWhiteSpace(folder)||!Directory.Exists(folder))return null;
    Version best=running;
    foreach(string file in Directory.EnumerateFiles(folder,"OrbitDock*.exe").Take(150)){
      try{
       var f=FileVersionInfo.GetVersionInfo(file);Version v;
       if(f.ProductName=="OrbitDock"&&Version.TryParse(f.FileVersion,out v)&&v>best)best=v;
      }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.ComponentModel.Win32Exception){}
    }
    return best>running?best:null;
 }
 DateTime nextUpdate;
 Version notified;
 bool checkingUpdate;
 void pollUpdates(){
    if(updateDir!="" && DateTime.UtcNow>=nextUpdate && Visible && Enabled && WindowState!=FormWindowState.Minimized && ContainsFocus)
        lookForUpdate(updateDir,false);
 }
 async void lookForUpdate(string folder,bool manual){
    if(testing||String.IsNullOrWhiteSpace(folder)||checkingUpdate)return;
    nextUpdate=DateTime.UtcNow.AddMinutes(15);
    checkingUpdate=true;
    try{
       Version v=await Task.Run(delegate{
           if(!Directory.Exists(folder))throw new IOException("The update folder is unavailable. Check your sync settings.");
           return newest(folder);
       });
       if(IsDisposed||Disposing||(!manual&&folder!=updateDir))return;
       if(v==null){
           if(manual)MessageBox.Show("No newer OrbitDock EXE found in this folder.","OrbitDock updates");
           return;
       }
       if(!manual){
           if(notified!=null && notified>=v)return;
           if(!Visible||!Enabled||WindowState==FormWindowState.Minimized||!ContainsFocus){nextUpdate=DateTime.UtcNow.AddSeconds(15);return;}
       }
       notified=v;
       if(MessageBox.Show("OrbitDock "+v+" is available. Open the folder?\r\n\r\nOnly use builds from someone you trust. Finish playing and exit OrbitDock from the tray before switching versions.\r\n\r\n"+folder,"OrbitDock updates",MessageBoxButtons.YesNo,MessageBoxIcon.Information,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
           Process.Start(new ProcessStartInfo(Path.GetFullPath(folder)){UseShellExecute=true,Verb="explore"});
    }catch(Exception e){if(manual&&!IsDisposed)MessageBox.Show(e.Message,Text);}
    finally{checkingUpdate=false;}
 }
}

