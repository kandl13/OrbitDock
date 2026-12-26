using System.Collections.Generic;

using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;
using System.Linq;
[assembly:System.Reflection.AssemblyProduct("OrbitDock")][assembly:System.Reflection.AssemblyTitle("OrbitDock")][assembly:System.Reflection.AssemblyVersion("4.0.0.0")][assembly:System.Reflection.AssemblyDescription("Unofficial desktop game launcher")]partial class Crew : Form {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FruitCrew");
 static string edge=new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.LocalApplicationData}.Select(f=>Path.Combine(Environment.GetFolderPath(f),@"Microsoft\Edge\Application\msedge.exe")).FirstOrDefault(File.Exists);
 const string game="https://www.roblox.com/games/2753915549/Blox-Fruits";
 Color ink=hex("131516"),panel=hex("1B1D1F"),mint=hex("7BE4C0"),muted=hex("AEB4B5");
 static Color shade=hex("272A2C"),tile=hex("1B1D1F"),chosenColor=hex("2A2E30");
 static void rounded(Graphics g,Color color,Rectangle box,int r){
 if(box.Width<=0||box.Height<=0)return;
 using(var path=new System.Drawing.Drawing2D.GraphicsPath())using(var b=new SolidBrush(color)){
 int d=r*2;path.AddArc(box.Left,box.Top,d,d,180,90);path.AddArc(box.Right-d,box.Top,d,d,270,90);
 path.AddArc(box.Right-d,box.Bottom-d,d,d,0,90);path.AddArc(box.Left,box.Bottom-d,d,d,90,90);
 path.CloseFigure();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.FillPath(b,path);
 }}
 class ClearButton:Button{
 bool hover;
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
 var app=Parent as Crew;
 bool lower=app!=null&&Top>=app.footerY;
 Color surface=lower?app.footerBg:Parent.BackColor;
 using(var b=new SolidBrush(surface))e.Graphics.FillRectangle(b,ClientRectangle);
 bool tab=app!=null&&app.tabs.Contains(this);
 bool activeTab=tab&&Array.IndexOf(app.tabs,this)==app.filter;
 bool primary=app!=null&&(this==app.launch[0]||this==app.addProfile&&app.accounts.Count==0);
 bool flat=app!=null&&(tab||Top<app.px(72)||app.sign!=null&&Top==app.sign.Top||app.link!=null&&Top==app.link.Top||this==app.shareButton);
 Color bg=flat?surface:!Enabled?(app!=null&&app.light?hex("E1E5E4"):hex("222426")):BackColor;
 if(hover&&Enabled)bg=app!=null&&app.light&&!primary?hex("CCDAD5"):primary?ControlPaint.Light(bg,.15f):hex("34383A");
 int unit=app==null?1:app.px(1);
 if(!flat||hover)rounded(e.Graphics,bg,ClientRectangle,Math.Max(3,Height/5));
 if(activeTab)using(var pen=new Pen(app.activeInk,app.px(2)))e.Graphics.DrawLine(pen,6,Height-unit,Width-6,Height-unit);
 Color fg=!Enabled?(app!=null&&app.light?hex("606865"):hex("979DA0")):tab?(activeTab?app.mainFg:app.quietFg):ForeColor;
 TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
 if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4),textInk,bg);
 }}
 class CrewList:ListBox{
 int lastSelected=-1;
 [System.Runtime.InteropServices.DllImport("uxtheme.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern int SetWindowTheme(IntPtr handle,string subApp,string list);
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);if(!SystemInformation.HighContrast)SetWindowTheme(Handle,"DarkMode_Explorer",null);}
 public CrewList(){SelectionMode=SelectionMode.One;}
 protected override void OnSelectedIndexChanged(EventArgs e){
    if(Disposing||IsDisposed||!IsHandleCreated){base.OnSelectedIndexChanged(e);return;}int old=lastSelected;
    lastSelected=SelectedIndex;
    base.OnSelectedIndexChanged(e);
    if(Disposing||IsDisposed||!IsHandleCreated)return;
    if(old>=0&&old<Items.Count)Invalidate(new Rectangle(0,(old-TopIndex)*ItemHeight,Width,ItemHeight));
    if(lastSelected>=0&&lastSelected<Items.Count)Invalidate(new Rectangle(0,(lastSelected-TopIndex)*ItemHeight,Width,ItemHeight));
 }
 public string Empty="";
 protected override void WndProc(ref Message m){
 base.WndProc(ref m);
 if((m.Msg==15||m.Msg==0x317||m.Msg==0x318)&&Items.Count==0&&IsHandleCreated){
 using(var g=m.Msg==15?CreateGraphics():Graphics.FromHdc(m.WParam)){
 using(var brush=new SolidBrush(BackColor))g.FillRectangle(brush,ClientRectangle);TextRenderer.DrawText(g,Parent is Crew?((Crew)Parent).translate4(Empty):Empty,Font,Rectangle.Inflate(ClientRectangle,-15,-15),faint,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
 }}
 }}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);
 paintShell(e.Graphics);paintSnow(e.Graphics);
 }
 void drawRow(DrawItemEventArgs e,bool selected,string title,string sub,int number,bool account,Color status,bool isPrivate=false,string artKey=null){
 Graphics g=e.Graphics;
 var box=e.Bounds;using(var bg=new SolidBrush(rowBg))g.FillRectangle(bg,box);
 if(selected){
    using(var b=new SolidBrush(selectedBg))g.FillRectangle(b,box);
    using(var b=new SolidBrush(activeInk))g.FillRectangle(b,0,box.Y,px(3),box.Height);
 }
 if((e.State&DrawItemState.Focus)!=0&&(account?roster:library).Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(box,-4,-3),mainFg,selectedBg);
 int y=box.Top+px(6);
 var badge=new Rectangle(px(16),y+px(10),px(40),px(40));
 if(!drawArt(g,badge,artKey))drawOrbitBadge(g,badge,title,number,account,isPrivate);
 if(account){
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var b=new SolidBrush(selected?selectedBg:rowBg))g.FillEllipse(b,px(42),y+px(36),px(16),px(16));
    using(var b=new SolidBrush(status))g.FillEllipse(b,px(45),y+px(39),px(10),px(10));
 }
 var fmt=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
 bool pinned=!account&&title.StartsWith("★  ");
 int w=box.Width-px(84);
 TextRenderer.DrawText(g,pinned?title.Substring(3):title,e.Font,new Rectangle(px(68),y+px(6),w-(pinned?px(72):0),px(24)),mainFg,fmt);
 TextRenderer.DrawText(g,translate4(sub),players.Font,new Rectangle(px(68),y+px(30),w,px(20)),quietFg,fmt);
 if(pinned)TextRenderer.DrawText(g,translate4("Pinned"),players.Font,new Rectangle(box.Right-px(88),y+px(6),px(72),px(24)),quietFg,fmt|TextFormatFlags.Right);
 }
 Label accountCount; Button jump,copy,editGame,deleteGame;
 TextBox query;
 ToolTip tips=new ToolTip();
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 void focusWindow(){
 if(current==null||current.Pid==0)return;
 using(var p=Process.GetProcessById(current.Pid)){
 if(p.StartTime.ToUniversalTime().Ticks!=current.Stamp)return;
 IntPtr h=p.MainWindowHandle;
 if(IsIconic(h))ShowWindowAsync(h,9);
 SetForegroundWindow(h);
 }}
 readonly List<Entry> catalog=new List<Entry>();
 int filter;
 bool changing;
 Button[] tabs=new Button[3];
 Button pin,last;
 Color accent=Color.FromArgb(123,228,192);

 void showList(Entry preferred,bool reset){
 if(changing)return;
 changing=true;
 library.BeginUpdate();
 try{
 if(reset){query.Clear();filter=0;}refreshIndex();
 string q=query.Text.Trim();
 library.Items.Clear();
 foreach(var e in catalog.Where(x=>filter==0||filter==1&&x.Pinned||filter==2&&invite(x.Url)).OrderByDescending(x=>x.Pinned)){
 if(q.Length==0||displayGame(e).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||(e.Url.Contains("/games/")&&place(e.Url).Contains(q)))library.Items.Add(e);
 }
 ((CrewList)library).Empty=q!=""?"No matches. Press Esc to clear the search.":filter==1?"Pin a game or invite to keep it here.":filter==2?"Select a game and choose Save invite.":"Add a game link or a Roblox place ID.";
 int n=preferred==null?-1:library.Items.IndexOf(preferred);
 library.SelectedIndex=n>=0?n:library.Items.Count==0?-1:0;
 for(int i=0;i<3;i++){
 tabs[i].BackColor=i==filter?chosenColor:ink;tabs[i].ForeColor=i==filter?accent:muted;
 }
 }finally{library.EndUpdate();changing=false;}
 select(active);library.Invalidate();
 }
 void togglePin(){
 var item=chosen;if(item==null)return;
 item.Pinned=!item.Pinned;
 showList(item,false);persist();notice4(item.Pinned?"Pinned to the library":"Removed from pinned games");
 }
 Entry lastFor(Account a){Entry hit;return a!=null&&a.LastKey!=null&&byKey.TryGetValue(a.LastKey,out hit)?hit:null;}
 void remember(Account a,Entry gameEntry){
 if(a==null||gameEntry==null)return;
 a.LastKey=gameEntry.Key;a.LastTitle=gameEntry.Title;
 save();select(active);
 }
 void recall(){
 Entry e=lastFor(current);
 if(e!=null)showList(e,true);
 }
 void removeGame(){
 var selected=chosen;if(selected==null)return;
 if(MessageBox.Show(this,"Remove "+displayGame(selected)+" from the library? Other saved entries stay in place.","OrbitDock",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 catalog.Remove(selected);
 foreach(var a in accounts)if(a.LastKey==selected.Key){a.LastKey=null;a.LastTitle=null;}
 save();showList(null,false);persist();
 }
 static string[] publicLines(IEnumerable<Entry> games){
 return games.Where(x=>!invite(x.Url)&&shareable(x)!=null).Select(x=>shareable(x)).Distinct().ToArray();
 }

 void saveLibrary(){
 Directory.CreateDirectory(root);
 safeWrite(data,new[]{active+" "+catalog.IndexOf(chosen)}.Concat(catalog.Select(e=>String.Join("\t",new[]{e.Title,stored(e),e.Parent??"",e.Key,e.Pinned?"1":"0"}))));
 }
 void loadLibrary(){
 int idx=0;
 if(File.Exists(data)){
 var lines=File.ReadAllLines(data);
 if(lines.Length>0){
 var cfg=lines[0].Split(' ');int.TryParse(cfg[0],out active);if(cfg.Length>1)int.TryParse(cfg[1],out idx);
 foreach(var line in lines.Skip(1)){
 var fields=line.Split('\t');
 try{
 var url=decode(fields[1]);var parent=fields.Length>=3?urlFor(fields[2]):null;
 if(url==null)throw new FormatException();
 var entry=new Entry{Title=fields[0],Url=url,Sealed=fields[1].StartsWith("protected:")?fields[1]:null,Parent=parent!=null&&!invite(parent)?parent:null};
 Guid key;
 if(fields.Length>=4&&Guid.TryParseExact(fields[3],"N",out key))entry.Key=key.ToString("N");
 entry.Pinned=fields.Length>=5&&fields[4]=="1";
 catalog.Add(entry);
 }catch(Exception){if(!damaged)MessageBox.Show("A library entry could not be read. Changes will not overwrite the original library in this session.");damaged=true;}
 }
 }
 }else catalog.Add(new Entry{Title="Blox Fruits",Url=urlFor(game)});
 if(current==null)active=accounts.Count==0?-1:accounts[0].Slot;
 refreshIndex();foreach(var a in accounts){var e=lastFor(a);if(e!=null)a.LastTitle=e.Title;}
 roster.SelectedIndex=accounts.FindIndex(x=>x.Slot==active);
 showList(idx>=0&&idx<catalog.Count?catalog[idx]:null,true);
 }

 static string shareable(Entry x){
 var url=publicGame(x);
 if(url==null||!url.Contains("/games/")||!validId(place(url)))return null;
 return site+"/games/"+place(url);
 }
 void copyGame(){
 string url=shareable(chosen);if(url==null)return;
 Clipboard.SetText(url);
 notice4("Public game link copied");
 }
 void help(){
 MessageBox.Show(this,"Dashboard shows session activity. Arrange tiles linked windows. Edit profile sets groups and avatar IDs. Pin an invite for quick access. Settings manages artwork, themes and backups.\r\n\r\n1. Start OrbitDock before Roblox. Add a profile and choose Sign in. Use a different Roblox account in each Edge window.\r\n\r\n2. Select a game or add a Roblox link or place ID. Join random server uses normal matchmaking. For private play, select the game and save its invite. Roblox controls access.\r\n\r\n3. Wait for one window before joining with another account. Green means a window is linked, including the lobby. Double-click the account to switch to that window. Use Unlink and Link to correct an estimate.\r\n\r\nPin favorites or select Last game to reopen the previous selection for that profile. The Window switcher focuses linked windows. Share library exports only public game URLs.\r\n\r\nChoose More, then Language and shortcuts to change keyboard controls. Ctrl+D favorites the selected profile while the account list has focus. Drag to change the order. Copy link copies only the public game page.\r\n\r\nThe X button hides OrbitDock in the system tray. Double-click its icon to reopen, or right-click and select Exit OrbitDock to quit. Exiting leaves Roblox open.\r\n\r\nThis unofficial launcher may stop working after a Roblox update. A second launch could disconnect a game. Sign out in Edge before removing an account on a shared PC.","OrbitDock   /   Quick guide",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 static void safeWrite(string path,IEnumerable<string> lines){
 string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
 try{
 File.WriteAllLines(tmp,lines);
 if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
 }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }

 class LayoutItem{public Rectangle Box;public float Size;public FontStyle Style;public int Row;}
 Dictionary<Control,LayoutItem> design=new Dictionary<Control,LayoutItem>();
 double scale=1;
 int px(int n){return (int)Math.Round(n*scale);}
 void fit(Form f,int w,int h,double ratio,bool limit){
 var screen=Screen.FromHandle(f.Handle).WorkingArea;
 if(limit)ratio=Math.Min(ratio,Math.Min((screen.Width-24.0)/w,(screen.Height-58.0)/h));
 if(f==this){sizing=true;MinimumSize=Size.Empty;scale=ratio;}
 Func<int,int> p=x=>(int)Math.Round(x*ratio);
 f.SuspendLayout();f.AutoScaleMode=AutoScaleMode.None;
 f.ClientSize=new Size(p(w),p(h));
 foreach(Control c in f.Controls){
 LayoutItem d;
 if(!design.TryGetValue(c,out d)){
 d=new LayoutItem{Box=c.Bounds,Size=c.Font.SizeInPoints,Style=c.Font.Style,Row=c is ListBox?((ListBox)c).ItemHeight:0};
 if(f==this)design[c]=d;
 }
 var r=d.Box;
 c.Font=new Font(d.Style==FontStyle.Bold?"Segoe UI Semibold":"Segoe UI",(float)(d.Size*ratio*96/72),FontStyle.Regular,GraphicsUnit.Pixel);
 if(c is ListBox)((ListBox)c).ItemHeight=p(d.Row);
 c.SetBounds(p(r.X),p(r.Y),p(r.Width),p(r.Height));
 }
 f.ResumeLayout(true);if(f==this){sizing=false;if(sizingEnabled)sizeLimits();}f.Invalidate(true);
 }
 protected override void WndProc(ref Message m){
 if(m.Msg==0x02E0&&design!=null&&design.Count>0){
 var r=(NativeRect)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam,typeof(NativeRect));
 Location=new Point(r.left,r.top);
 fit(this,1056,714,(m.WParam.ToInt32()&65535)/96.0,true);return;
 }
 base.WndProc(ref m);
 }
 [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
 struct NativeRect{public int left,top,right,bottom;}

 T put<T>(T c,int x,int y,int w,int h,string t,float size,Color color,bool bold=false) where T:Control{
 c.SetBounds(x,y,w,h);c.Text=t;c.ForeColor=color;c.Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular);Controls.Add(c);return c;
 }
 Label label(int x,int y,int w,string t,float size,Color color,int h=30){
 return put(new Label{UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft},x,y,w,h,t,size,color,true);}
 Button button(int x,int y,int w,string t,bool bright,Action act){
 var b=put(new ClearButton{FlatStyle=FlatStyle.Flat,BackColor=bright?mint:shade,Cursor=Cursors.Hand},x,y,w,36,t,10,bright?ink:textInk,bright);
 b.FlatAppearance.BorderSize=0;b.Click+=delegate{try{act();}catch(Exception e){MessageBox.Show(e.Message,Text);}};return b;
 }
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr p,string txt);static string args(int i,string url){return "--user-data-dir=\""+Path.Combine(root,"Profile"+(i+1))+"\" --no-first-run --no-default-browser-check --new-window "+url;}
 void open(int i,string url){
 if(edge==null)throw new Exception("Microsoft Edge is required for separate sign-ins.");
 Process.Start(new ProcessStartInfo(edge,args(i,url)){UseShellExecute=false});
 }
 static string file{get{return Path.Combine(root,"profiles.txt");}}
 class Account {
 public string UserId="",Group="";public string LastTitle,LastKey; public int Slot;
 public string Name;public int Pid;public long Stamp;public bool Auto;
 public override string ToString(){return Name;}
 }
 List<Account> accounts=new List<Account>();
 ListBox roster;
 Button sign,modify,remove;

 bool damaged;string rosterPath{get{return Path.Combine(root,"accounts.tsv");}}
 Account current{get{return accounts.FirstOrDefault(x=>x.Slot==active);}}
 void loadAccounts(){
 if(File.Exists(rosterPath)){
 foreach(string line in File.ReadAllLines(rosterPath)){
 var a=line.Split('\t');int slot;
 if(a.Length>=2&&int.TryParse(a[0],out slot)&&slot>=0&&!accounts.Any(x=>x.Slot==slot))
 accounts.Add(new Account{Slot=slot,Name=a[1],Group=a.Length>3?clean(a[3],18):"",UserId=a.Length>4?profileId(a[4]):"",LastKey=a.Length>2?a[2]:null});
 }
 return;
 }
 string old=Path.Combine(root,"event.txt");
 string[] rows=File.Exists(file)?File.ReadAllLines(file):File.Exists(old)?File.ReadAllLines(old).Select(x=>x.Length>0?x.Substring(1):"").ToArray():new string[0];
 for(int i=0;i<5;i++){
 string fallback="Account "+(i+1), name=i<rows.Length&&rows[i].Length>0?rows[i]:fallback;
 if(name!=fallback||Directory.Exists(Path.Combine(root,"Profile"+(i+1))))accounts.Add(new Account{Slot=i,Name=name});
 }
 }
 void save(){
 try{Directory.CreateDirectory(root);safeWrite(rosterPath,accounts.Select(x=>x.Slot+"\t"+x.Name+"\t"+x.LastKey+"\t"+x.Group+"\t"+x.UserId));}
 catch(Exception ex){MessageBox.Show(ex.Message,Text);}
 }
 int newSlot(){
 int i=5;
 while(accounts.Any(x=>x.Slot==i)||Directory.Exists(Path.Combine(root,"Profile"+(i+1))))i++;
 return i;
 }
 void rebuild(int slot){showGroup(filterGroup,slot);save();persist();track();if(artEnabled)requestArt();}
 void drop(){
 if(linking==current)linking=null;cancel(current);forgetFavorite(current);forgetHistory(current);accounts.Remove(current);rebuild(accounts.Count==0?-1:accounts[0].Slot);
 }

 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern IntPtr GetForegroundWindow();
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern uint GetWindowThreadProcessId(IntPtr hWnd,out uint processId);
 Dictionary<int,long> previous=new Dictionary<int,long>();
 Account linking;
 DateTime deadline;
 List<Account> waiting=new List<Account>();
 Dictionary<Account,DateTime> expiry=new Dictionary<Account,DateTime>();
 void cancel(Account a){waiting.Remove(a);expiry.Remove(a);}
 void watch(Account a,DateTime? requestedAt=null){
 cancel(a);waiting.Add(a);expiry[a]=(requestedAt??DateTime.UtcNow).AddMinutes(4);
 }

 Label hint;
 Button link;
 // One process snapshot supplies the guard count and the window matcher.
 // Close All still uses only positively identified, visible Roblox windows.
 sealed class PlayerScan {
 public int Count;
 public readonly Dictionary<int,long> Running=new Dictionary<int,long>();
 public readonly Dictionary<int,long> Visible=new Dictionary<int,long>();
 }
 static PlayerScan scanPlayers(bool inspectWindows){
 var scan=new PlayerScan();
 using(var self=Process.GetCurrentProcess()){
 int session=self.SessionId;
 foreach(var p in Process.GetProcesses())using(p){
 try{
 string name=p.ProcessName;
 bool player=String.Equals(name,"RobloxPlayerBeta",StringComparison.OrdinalIgnoreCase)||
             String.Equals(name,"RobloxPlayer",StringComparison.OrdinalIgnoreCase)||
             String.Equals(name,"Roblox",StringComparison.OrdinalIgnoreCase);
 if(!player&&!String.Equals(name,"RobloxPlayerLauncher",StringComparison.OrdinalIgnoreCase)&&
             !String.Equals(name,"RobloxPlayerInstaller",StringComparison.OrdinalIgnoreCase))continue;
 if(p.SessionId!=session)continue;
 scan.Count++;
 if(!inspectWindows||!player)continue;
 long stamp=p.StartTime.ToUniversalTime().Ticks;
 scan.Running[p.Id]=stamp;
 if(p.MainWindowHandle!=IntPtr.Zero&&p.MainWindowTitle.IndexOf("Roblox",StringComparison.OrdinalIgnoreCase)>=0)
 scan.Visible[p.Id]=stamp;
 }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(NotSupportedException){}
 }}
 return scan;
 }
 static Dictionary<int,long> windows(){return scanPlayers(true).Visible;}
 readonly Dictionary<int,long> missingSince=new Dictionary<int,long>();
 readonly Dictionary<Account,string> renderedRows=new Dictionary<Account,string>();
 readonly Stopwatch pollClock=Stopwatch.StartNew();
 void repaintChanges(){
 if(renderedRows.Count>accounts.Count)renderedRows.Clear();
 for(int i=0;i<accounts.Count;i++){
 var a=accounts[i];
 string value=a.Pid!=0?(a.Auto?"auto":"linked"):a==linking?"link":expiry.ContainsKey(a)?"watch":"idle";
 string old;
 if(renderedRows.TryGetValue(a,out old)&&old==value)continue;
 renderedRows[a]=value;
 int pos=roster.Items.IndexOf(a);if(pos>=0)roster.Invalidate(roster.GetItemRectangle(pos));
 }
 }

 void bind(Account a,int pid,long stamp,bool inferred){
 foreach(var x in accounts)if(x.Pid==pid)x.Pid=0;
 a.Pid=pid;a.Stamp=stamp;a.Auto=inferred;
 }
 // Keep a linked process when Roblox recreates its main window or changes its title.
 // A different start time is a different process, even when Windows recycles the PID.
 void sync(Dictionary<int,long> live,uint focused){
 syncScan(live,live,focused,pollClock.ElapsedMilliseconds);
 }
 void syncScan(Dictionary<int,long> live,Dictionary<int,long> running,uint focused,long now){
 var known=new Dictionary<int,long>(live);
 foreach(var pair in previous){
 long stamp,at;
 if(running.TryGetValue(pair.Key,out stamp)){
 missingSince.Remove(pair.Key);
 if(stamp==pair.Value)known[pair.Key]=stamp;
 }else{
 if(!missingSince.TryGetValue(pair.Key,out at))missingSince[pair.Key]=at=now;
 if(now-at<2200)known[pair.Key]=pair.Value;
 else missingSince.Remove(pair.Key);
 }}
 foreach(var a in accounts){
 long stamp;
 if(a.Pid!=0&&(!known.TryGetValue(a.Pid,out stamp)||a.Stamp!=stamp))a.Pid=0;
 }
 foreach(var a in waiting.ToArray())if(DateTime.UtcNow>=expiry[a]||a.Pid!=0)cancel(a);
 if(DateTime.UtcNow>=deadline)linking=null;
 int manual=0;
 if(linking!=null&&live.ContainsKey((int)focused)){
 manual=(int)focused;cancel(linking);bind(linking,manual,live[manual],false);linking=null;
 }
 if(waiting.Count>0){
 var fresh=live.Where(k=>k.Key!=manual&&(!previous.ContainsKey(k.Key)||previous[k.Key]!=k.Value)).OrderBy(k=>k.Value).ToArray();
 if(fresh.Length<=waiting.Count){
 foreach(var pair in fresh){
 var a=waiting[0];
 if(pair.Value<expiry[a].AddMinutes(-4).Ticks)continue;
 cancel(a);bind(a,pair.Key,pair.Value,true);
 }
 }}
 previous=known;
 link.Text=current!=null&&current.Pid!=0?"Unlink":current!=null&&(waiting.Contains(current)||linking==current)?"Cancel":"Link";
 updateHint4();
 repaintChanges();
 }
 void track(PlayerScan scan){
 uint pid=0;
 if(linking!=null)GetWindowThreadProcessId(GetForegroundWindow(),out pid);
 syncScan(scan.Visible,scan.Running,pid,pollClock.ElapsedMilliseconds);
 }
 void track(){
 if(testing)return;
 try{track(scanPlayers(true));controlsForJoin();}
 catch(Exception){hint.Text="Window status unavailable.";}
 }

 void beginLink(){if(waiting.Contains(current)||linking==current){cancel(current);if(linking==current)linking=null;track();select(active);return;}
 cancel(current);
 if(current.Pid!=0){current.Pid=0;linking=null;}
 else {linking=current;deadline=DateTime.UtcNow.AddSeconds(15);}
 track();select(active);
 }
 void drawAccount(object sender,DrawItemEventArgs e){
 if(e.Index<0||e.Index>=roster.Items.Count)return;
 var a=(Account)roster.Items[e.Index];bool on=(e.State & DrawItemState.Selected)!=0;
 Color color=a.Pid!=0?hex("62CE91"):waiting.Contains(a)||a==linking?hex("E6C16F"):faint;
 string status=a==linking?"Select a Roblox window":a.Pid!=0?(a.Auto?"Window linked automatically":"Window linked"):waiting.Contains(a)?"Waiting for Roblox":"Not linked";
 if(!streamer&&!String.IsNullOrEmpty(a.Group))status+="   ·   "+a.Group;drawRow(e,on,displayName(a),status,a.Slot,true,color,false,streamer?null:"u"+a.UserId);
 }
 System.Threading.Mutex gate;
 Label state,players;
 Timer refresh=new Timer{Interval=2000};
 static int clients(){return scanPlayers(false).Count;}
 bool enable(string key){
 if(gate!=null)return true;
 try{
 bool fresh;
 var candidate=new System.Threading.Mutex(false,key,out fresh);
 if(!fresh){candidate.Dispose();return false;}
 gate=candidate;return true;
 }catch(System.Threading.WaitHandleCannotBeOpenedException){return false;}
 catch(UnauthorizedAccessException){return false;}
 }
 void release(){if(gate!=null){gate.Dispose();gate=null;}}
 Button[] launch=new Button[2]; Button serversButton;
 static bool testing=false;
 bool ready;
 bool prepare(int running,string key){
 if(gate!=null)return true;
 if(running!=0 || !enable(key))return false;
 if(!testing && clients()!=0){release();return false;}
 return true;
 }
 int detected;
 bool hasGame(){return detected>0||previous.Count>0||accounts.Any(a=>a.Pid!=0);}
 static string safePage(string url,bool servers){
    if(url==null||!url.Contains("/games/")||!validId(place(url)))return site+"/home";
    return site+"/games/"+place(url)+(servers?"#!/game-instances":"");
 }
 void check(){
 ready=false;
 try{
 var scan=testing?new PlayerScan():scanPlayers(true);int n=scan.Count;detected=n;
 ready=!testing && prepare(n,"ROBLOX_singletonEvent");
 if(!testing)track(scan);players.Text=n==1?"1 Roblox process":n+" Roblox processes";
 state.Text=ready?(hasGame()?"Manual join":"Ready to launch"):n>0?"Waiting for Roblox to exit":"Close other OrbitDock apps";
 }catch(Exception){ready=false;state.Text="Cannot verify status";}
 controlsForJoin();
 }

 Button privateJoin;
 Label reason;
 static string publicGame(Entry e){
 if(e==null)return null;
 if(!invite(e.Url))return e.Url;
 if(e.Url.Contains("/games/"))return e.Url.Split('?')[0];
 return e.Parent;
 }
 Entry[] matching(){return forGame(chosen);}
 void controlsForJoin(){
 var gameUrl=publicGame(chosen);
 bool has=current!=null;
 bool free=has&&current.Pid==0&&!waiting.Contains(current);pin.Enabled=chosen!=null;pin.Text=chosen!=null&&chosen.Pinned?"Unpin":"Pin";last.Enabled=lastFor(current)!=null; jump.Enabled=has&&current.Pid!=0;editGame.Enabled=deleteGame.Enabled=chosen!=null;copy.Enabled=shareable(chosen)!=null;
 bool pending=waiting.Count>0;bool ok=ready&&free&&chosen!=null&&!pending;bool manual=hasGame();if(ready)state.Text=!has?"Add an account":pending?"Waiting for a window":manual?"Manual join":chosen==null?"Choose a game":"Ready to launch";launch[0].Text=has&&current.Pid!=0?"Focus window":manual?"Open game page":"Join random server";
 var invites=matching();
 launch[1].Enabled=ready&&free&&!pending;
 bool canOpen=ok&&gameUrl!=null;
 launch[0].Enabled=canOpen||(has&&current.Pid!=0);
 serversButton.Enabled=canOpen&&gameUrl.Contains("/games/");
 privateJoin.Visible=true;
 privateJoin.Enabled=ok&&invites.Length>0;
 privateJoin.Text=invites.Length==0?"No private invite":manual?"Review private server":invites.Length>1?"Join private server  ▾":"Join private server";
 reason.Text=!ready?((state.Text.StartsWith("Waiting")||state.Text.StartsWith("Esperando"))?"Roblox started first. Finish your games, then exit all Roblox players. Keep OrbitDock open to unlock joining.":(state.Text.StartsWith("Close")||state.Text.StartsWith("Cierra"))?"Close other OrbitDock launchers. Keep this one open before starting Roblox.":"Checking whether multi-window mode is available.") :
 !has?"Add a profile, then sign in through Edge":waiting.Contains(current)?"Waiting for the new window. Use Cancel to stop matching if you did not join.":!free?"This account already has a linked window. Pick another account or use Unlink if the match is incorrect.":
 pending?"Wait for the first window to link, or select its profile and click Cancel.":chosen==null?((CrewList)library).Empty:manual?"Check your username in Edge. Pressing Play may disconnect the current game.":gameUrl==null?"This invite has no public place ID. Use Join private server, or select a game and save the invite there.":
 invites.Length==0?"Choose Save invite to add a private server":"Choose matchmaking or a saved private invite";
 }

 void closePlayers(){
 if(testing)return;
 var snapshot=windows();
 if(snapshot.Count==0){MessageBox.Show("No Roblox player windows are open.");return;}
 if(MessageBox.Show(this,"Close all "+snapshot.Count+" Roblox player windows in this Windows session, including unlinked games? Unsaved progress may be lost. OrbitDock and Edge will stay open.","Close All Roblox",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 waiting.Clear();expiry.Clear();linking=null;
 int failed=0;
 var live=windows();
 foreach(var pair in snapshot){
 if(!live.ContainsKey(pair.Key)||live[pair.Key]!=pair.Value)continue;
 try{using(var p=Process.GetProcessById(pair.Key)){
 if(p.StartTime.ToUniversalTime().Ticks==pair.Value&&!p.CloseMainWindow())failed++;
 }}catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){failed++;}
 }
 if(failed>0)MessageBox.Show("Some windows did not accept the close request. Please close those in Roblox.");
 check();
 }

 class Entry {
 public string Title,Url,Parent,Sealed;public int ColorId;public string Key=Guid.NewGuid().ToString("N");public bool Pinned;
 public override string ToString(){return Title;}
 }
 
 int active;
 ListBox library;
 Label selection,detail;
 static string data{get{return Path.Combine(root,"library.txt");}}
 static bool validCode(string s){return System.Text.RegularExpressions.Regex.IsMatch(s??"","^[a-zA-Z0-9_-]{5,128}$");}
 static bool validId(string s){return System.Text.RegularExpressions.Regex.IsMatch(s??"","^[1-9][0-9]{0,18}$");}
 const string site="https://www.roblox.com";
 static string urlFor(string input){
 string s=input.Trim();
 if(validId(s))return site+"/games/"+s;
 if(!s.StartsWith("https://",StringComparison.OrdinalIgnoreCase))s="https://"+s;
 Uri u;
 if(!Uri.TryCreate(s,UriKind.Absolute,out u)||u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||!new[]{"roblox.com","www.roblox.com","web.roblox.com","m.roblox.com"}.Contains(u.Host))return null;
 var q=System.Web.HttpUtility.ParseQueryString(u.Query);
 if(u.AbsolutePath.TrimEnd('/')=="/share"&&validCode(q["code"])&&(q["type"]=="Server"||q["type"]=="ExperienceDetails"))
 return site+"/share?code="+q["code"]+"&type="+q["type"];
 var m=System.Text.RegularExpressions.Regex.Match(u.AbsolutePath,@"^/(?:[a-z]{2}(?:-[a-z]{2})?/)?games/([1-9][0-9]{0,18})(?:/|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 string id=m.Success?m.Groups[1].Value:u.AbsolutePath=="/games/start"?q["placeId"]:null;
 if(!validId(id))return null;
 string code=q["privateServerLinkCode"]??q["linkCode"];
 if(code!=null&&!validCode(code))return null;
 return site+"/games/"+id+(code==null?"":"?privateServerLinkCode="+code);
 }
 static bool invite(string url){return url.Contains("privateServerLinkCode=")||url.Contains("&type=Server");}
 static string place(string url){return url.Split('?')[0].Split('/').Last();}
 static string target(string url,bool servers){
 if(!url.Contains("/games/"))return url;
 if(servers)return site+"/games/"+place(url)+"#!/game-instances";
 string code=System.Web.HttpUtility.ParseQueryString(new Uri(url).Query)["privateServerLinkCode"];
 return site+"/games/start?placeId="+place(url)+(code==null?"":"&linkCode="+code);
 }
 static string encode(string url){
 if(!invite(url))return url;
 return "protected:"+Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(url),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
 }
 static string decode(string stored){
 if(stored.StartsWith("protected:"))stored=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(10)),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
 return urlFor(stored);
 }

 Entry chosen{get{return library.SelectedItem as Entry;}}
 void persist(){deferredSave.Stop();if(damaged)return;try{saveLibrary();}catch(Exception e){MessageBox.Show(e.Message,Text);}}
 void select(int i){
 active=i;
 bool has=current!=null;
 updateProfileButtons(has);updateHint4();sign.Enabled=remove.Enabled=link.Enabled=has;modify.Enabled=has&&!streamer;link.Text=has&&current.Pid!=0?"Unlink":current!=null&&(waiting.Contains(current)||linking==current)?"Cancel":"Link";
 launch[1].Enabled=ready&&has;
 selection.Text=has?"Account  ·  "+displayName(current):"No account selected";
 detail.Text=chosen!=null?displayGame(chosen):query.Text.Trim()!=""?"No matching games":filter==1?"No pinned games":filter==2?"No saved invites":"Add a game to get started";
 controlsForJoin();
 }
 void edit(bool rename,bool privateOnly=false){
 if(rename&&chosen==null)return;
 using(var dialog=new Form{Text=privateOnly?"Save private server invite":rename?"Edit game":"Add game",BackColor=ink,ClientSize=new Size(480,230),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",11)}){
 var title=new TextBox{Text=rename?chosen.Title:"",MaxLength=60,Bounds=new Rectangle(20,43,440,30)};
 var input=new TextBox{Text=rename?chosen.Url:"",Bounds=new Rectangle(20,118,440,30)};
 dialog.Controls.Add(new Label{Text=privateOnly?"Server name (optional)":"Game name (optional)",ForeColor=mint,Bounds=new Rectangle(20,14,440,26)});
 dialog.Controls.Add(title);
 {
 dialog.Controls.Add(new Label{Text=privateOnly?"Roblox private server invitation URL":"Game link, place ID or private server invite",ForeColor=mint,Bounds=new Rectangle(20,89,440,26)});
 input.UseSystemPasswordChar=privateOnly||(rename&&invite(chosen.Url));dialog.Controls.Add(input);}
 var accept=new ClearButton{Text="Save",BackColor=mint,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(330,dialog.ClientSize.Height-58,130,38)};
 dialog.Controls.Add(accept);dialog.AcceptButton=accept;
 accept.Click+=delegate{
 string t=title.Text.Trim().Replace("\t"," ");
 {
 string url=urlFor(input.Text);if(privateOnly&&(url==null||!invite(url))){MessageBox.Show(dialog,"Paste a Roblox private server invite link. To browse servers, select a game and click Servers.");return;}
 if(url==null){MessageBox.Show(dialog,"Enter a Roblox game link, place ID or valid private server invite.");return;}
 if(t=="")t=invite(url)?"Private server":url.Contains("/games/")?"Place "+place(url):"Shared game";
  string parent=null;
 if(invite(url)){
 parent=rename?chosen.Parent:privateOnly?publicGame(chosen):null;
 if(privateOnly&&parent!=null&&parent.Contains("/games/")&&url.Contains("/games/")&&place(url)!=place(parent)){MessageBox.Show(dialog,"This invite has a different place ID. Select its game first.");return;}
 if(privateOnly&&parent!=null&&!url.Contains("/games/")&&MessageBox.Show(dialog,"Save this invite for "+chosen.Title+"? The share link does not identify its game.","Confirm game",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 }
 var entry=new Entry{Title=t,Url=url,Parent=parent};
  var before=chosen;
 if(rename){
 entry.Key=before.Key;entry.Pinned=before.Pinned;catalog[catalog.IndexOf(before)]=entry;
 foreach(var a in accounts)if(a.LastKey==entry.Key)a.LastTitle=entry.Title;
 }else catalog.Add(entry);
 showList(privateOnly&&parent!=null&&!invite(before.Url)?before:entry,true);
 }
 select(active);persist();library.Invalidate();if(artEnabled)requestArt();dialog.Close();
 };
 fit(dialog,480,230,scale,false);dialog.ShowDialog(this);
 }
 }
 void play(bool browse,bool servers=false,Entry privateServer=null){
 check();
 if(current!=null&&ready&&(browse||chosen!=null)){
 if(waiting.Count>0)return;if(current.Pid!=0){MessageBox.Show("This profile already has a window. Unlink it first if the match is wrong.");return;}
 string dest=browse?site+"/discover":privateServer==null?publicGame(chosen):privateServer.Url;if(dest==null)return; bool manual=hasGame();
 if(manual&&!browse){
    string url=safePage(dest,servers||privateServer!=null);
    if(privateServer!=null&&url==site+"/home")url=safePage(publicGame(privateServer),true);
    if(url==site+"/home"){
       MessageBox.Show(this,"This share link may start Roblox immediately. To protect the running session, OrbitDock left it unopened. Use the game's numeric place ID to open its page.","Game already open");return;
    }
    var intended=current;
    if(!confirmLaunch(privateServer??chosen))return;
    check();if(!ready||current!=intended||current.Pid!=0||waiting.Count>0)return;
    dest=url;
 }
 var requestedAt=DateTime.UtcNow;open(active,browse||manual?dest:target(dest,servers));
 if(!browse&&!servers){linking=null;watch(current,requestedAt);var requested=privateServer??(invite(chosen.Url)?catalog.FirstOrDefault(x=>x.Url==dest):chosen);if(requested!=null){remember(current,requested);noteRecent(requested);}persist();repaintChanges();controlsForJoin();}
 }
 }
 Crew(){
 AutoScaleMode=AutoScaleMode.None;Text="OrbitDock 4.0   /   Game library";BackColor=ink;ClientSize=new Size(1056,714);FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;StartPosition=FormStartPosition.CenterScreen;
 DoubleBuffered=true;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 label(80,16,128,"OrbitDock",18,textInk,40);
 
 state=label(288,12,216,"Checking…",10,textInk,24);
 players=put(new Label{TextAlign=ContentAlignment.MiddleLeft},288,36,216,24,"",10,muted);
 dashButton=button(512,20,124,"Dashboard",false,showDashboard);
 button(644,20,96,"Switcher",false,showSessions);
 preferences=button(748,20,100,"Settings",false,preferencesDialog);
 toolsButton=button(932,20,100,"More  ▾",false,moreTools);
 historyButton=button(852,20,76,"History",false,historyDialog);
 readSettings();readExtra();initSnow();
 label(24,96,104,"Accounts",15,textInk,36);
 loadAccounts();
 addProfile=button(208,96,144,"+ Add account",false,easyAdd);
 roster=put(new CrewList{Empty="Add your first account\r\n\r\nChoose a name for this PC, then sign in on Roblox through Edge.",BackColor=panel,BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=72},24,184,328,288,"",11,Color.White,true);
 groupPicker=button(24,140,200,"All groups  ▾",false,groupOptions);button(232,140,120,"Arrange",false,showLayouts); roster.AccessibleName="Accounts";roster.DrawItem+=drawAccount;roster.DoubleClick+=delegate{if(jump.Enabled)jump.PerformClick();};
 foreach(var a in accounts)roster.Items.Add(a);
 sign=button(24,484,104,"Sign in",false,()=>open(active,"https://www.roblox.com/login"));
 modify=button(136,484,104,"Edit profile",false,()=>accountDialog(false));
 remove=button(248,484,104,"Remove",false,()=>{if(MessageBox.Show(this,"Remove "+displayName(current)+" from OrbitDock? This leaves its Edge sign-in and running game intact.","Remove profile",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)drop();});
 remove.Visible=false;accountMore=button(248,484,104,"More  ▾",false,accountOptions);
 link=button(24,532,104,"Link",false,beginLink);
 jump=button(136,532,104,"Focus",false,focusWindow);
 accountCount=label(132,96,44,"",9,muted);
 accountCount.TextAlign=ContentAlignment.MiddleCenter;
 accountCount.Text=accounts.Count+"";
 last=button(248,532,104,"Last game",false,recall);tips.SetToolTip(last,"Select the last game requested by this profile");hint=put(new Label(),24,660,336,44,"",9,muted);
 label(400,96,108,"Library",15,textInk,36);
 query=put(new TextBox{BackColor=panel,BorderStyle=BorderStyle.None,MaxLength=60,AccessibleName="Find game by name or place ID"},548,104,196,20,"",11,Color.White);
 query.GotFocus+=delegate{Invalidate(Rectangle.Inflate(query.Bounds,px(36),px(12)));};query.LostFocus+=delegate{Invalidate(Rectangle.Inflate(query.Bounds,px(36),px(12)));};query.TextChanged+=delegate{showList(chosen,false);};
 query.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){if(library.Items.Count>0)library.SelectedIndex=(library.SelectedIndex+1)%library.Items.Count;e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Escape){query.Clear();library.Focus();e.SuppressKeyPress=true;}};
 tips.SetToolTip(query,"Find a title or place ID. Enter selects the next match.");
 button(768,96,136,"+ Add game",false,()=>edit(false)).ForeColor=textInk;
 launch[1]=button(912,96,120,"Discover",false,()=>play(true));
 string[] titles={"All games","Pinned","Invites"};
 for(int j=0;j<3;j++){int k=j;tabs[k]=button(400+k*96,140,88,titles[k],false,()=>{filter=k;showList(chosen,false);});}
 coversButton=button(704,140,164,"Cover view",false,coverView);
 shareButton=button(884,140,148,"Library tools  ▾",false,libraryOptions);
 library=put(new CrewList{Empty="Add a Roblox game link or place ID to get started.",BackColor=panel,BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=72},400,184,632,288,"",11,Color.White,true);
 library.AccessibleName="Game library";library.DrawItem+=(sender,e)=>{
 if(e.Index<0||e.Index>=library.Items.Count)return;
 var entry=(Entry)library.Items[e.Index];bool on=(e.State & DrawItemState.Selected)!=0;
 string id=invite(entry.Url)?"Private server invite":entry.Url.Contains("/games/")?"Place "+place(entry.Url):"Shared experience";
 if(!invite(entry.Url)&&byGame.ContainsKey(entry.Url))id+="   ·   Private invite saved";
 drawRow(e,on,(entry.Pinned?"★  ":"")+displayGame(entry),id,entry.ColorId,false,muted,invite(entry.Url),!invite(entry.Url)&&entry.Url.Contains("/games/")?"g"+place(entry.Url):null);
 };
 pin=button(400,484,72,"Pin",false,togglePin);pin.ForeColor=textInk;
 editGame=button(480,484,100,"Edit",false,()=>edit(true));
 deleteGame=button(560,484,96,"Remove",false,removeGame);deleteGame.Visible=false;
 copy=button(588,484,116,"Copy link",false,copyGame);
 serversButton=button(776,484,96,"Servers",false,()=>play(false,true));
 button(880,484,152,"+ Save invite",false,()=>edit(false,true));

 selection=label(24,600,336,"",10,muted,24);selection.AutoEllipsis=true;
 detail=label(24,624,336,"",15,Color.White,34);detail.AutoEllipsis=true;
 launch[0]=button(400,604,308,"Join random server",true,()=>{if(current!=null&&current.Pid!=0)focusWindow();else play(false);});launch[0].Height=48;
 privateJoin=button(720,604,312,"Join private server",false,choosePrivate);privateJoin.Height=48;
 reason=put(new Label(),400,656,632,48,"",10,muted);
 tips.SetToolTip(jump,"Bring the linked Roblox window to the front");
 tips.SetToolTip(copy,"Copy a public game URL without the invite code");
 KeyPreview=true;
 KeyDown+=(o,e)=>{if(e.KeyCode==Keys.F1){help();e.SuppressKeyPress=true;}};

 hint.AutoEllipsis=true;foreach(var item in new Label[]{selection,detail,hint,reason}){item.BackColor=foot;item.UseMnemonic=false;} setupShortcuts();loadLibrary();initAccounts4();applyTheme();initExtra();
 roster.SelectedIndexChanged+=delegate{if(roster.SelectedItem!=null){select(((Account)roster.SelectedItem).Slot);queueSelectionSave();}};
 using(var g=CreateGraphics())fit(this,1056,714,g.DpiX/96.0,true);enableSizing(); Shown+=delegate{if(!testing){startReleaseCheck();if(artEnabled)requestArt();lookForUpdate(updateDir,false);}SendMessage(query.Handle,0x1501,new IntPtr(1),translate4("Find game"));};
 library.SelectedIndexChanged+=delegate{if(!changing){select(active);queueSelectionSave();}};

 initTray();refresh.Interval=1000;refresh.Tick+=delegate{pulse();};check();refresh.Start();
 FormClosed+=delegate{disposeArt();refresh.Dispose();release();tips.Dispose();};
 }
 [STAThread] static int Main(string[] a){
 Application.EnableVisualStyles();
 #if TEST
 if(a.Contains("--test")){Directory.CreateDirectory("work/preview");Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
 testing=true;root=Path.GetFullPath("work/empty"+Guid.NewGuid().ToString("N"));
 using(var blank=new Crew()){
 blank.refresh.Stop();blank.ready=true;blank.state.Text="Ready to launch";blank.players.Text="0 Roblox processes";blank.controlsForJoin();
 if(blank.current!=null||blank.launch[0].Enabled||blank.accounts.Count!=0||blank.chosen.Url!=urlFor(game))return 31;
 blank.StartPosition=FormStartPosition.Manual;blank.Location=new Point(-3200,-3000);blank.ShowInTaskbar=false;blank.Show();Application.DoEvents();
 using(var pic=new Bitmap(blank.Width,blank.Height)){blank.DrawToBitmap(pic,new Rectangle(Point.Empty,blank.Size));pic.Save("work/preview/empty.png",System.Drawing.Imaging.ImageFormat.Png);}
 if(!blank.artEnabled)return 120;
 blank.preferencesDialog();
 var testImage=new Bitmap(150,150);
 using(var graphics=Graphics.FromImage(testImage))graphics.Clear(Color.Red);
 blank.artwork["g123"]=testImage;
 using(var targetImage=new Bitmap(40,40))using(var graphics=Graphics.FromImage(targetImage)){
 if(!blank.drawArt(graphics,new Rectangle(0,0,40,40),"g123")||targetImage.GetPixel(20,20).R!=255)return 129;
 blank.artEnabled=false;
 if(blank.drawArt(graphics,new Rectangle(0,0,40,40),"g123"))return 130;
 blank.clearArtwork();
 }
 blank.snowEnabled=false;blank.snowButton.PerformClick();
 if(!blank.snowTimer.Enabled)return 121;
 blank.Hide();if(blank.snowTimer.Enabled)return 122;
 blank.Show();blank.snowButton.PerformClick();if(blank.snowTimer.Enabled)return 123;
 blank.artEnabled=false;blank.storeSettings();
 using(var restored=new Crew()){if(restored.snowEnabled||restored.artEnabled)return 124;}
 File.WriteAllLines(blank.prefsFile,new[]{"1","0","folder"});
 using(var legacy=new Crew()){if(legacy.artEnabled||legacy.updateDir!="folder")return 125;}
 blank.catalog.Clear();blank.library.Items.Clear();blank.select(-1);if(blank.copy.Enabled||blank.privateJoin.Enabled)return 32;
 }
 testing=true;root=Path.GetFullPath("work/testLib"+Guid.NewGuid().ToString("N"));
 Directory.CreateDirectory(root);File.WriteAllLines(Path.Combine(root,"accounts.tsv"),new[]{"0\tMain"});File.WriteAllLines(data,new[]{"0 0","Blox Fruits\t"+urlFor(game)});using(var f=new Crew()){string key="CrewTest"+Guid.NewGuid().ToString("N");
 if(f.prepare(1,key)||f.gate!=null||f.launch.Any(b=>b.Enabled))return 6; if(!f.prepare(0,key)||!f.prepare(1,key))return 3;
 try{using(var e=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,key)){return 4;}}catch(System.Threading.WaitHandleCannotBeOpenedException){}
 f.release();
 using(var e=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,key)){if(f.enable(key))return 5;}
 if(f.accounts.Count!=1||f.current.Name!="Main"||f.chosen.Title!="Blox Fruits")return 7;
 f.drop();if(f.active!=-1||f.sign.Enabled)return 8;
 for(int j=0;j<8;j++)f.accounts.Add(new Account{Slot=f.newSlot(),Name="Player "+j});
 f.rebuild(6);f.drop();f.rebuild(7);
 f.catalog.Add(new Entry{Title="Test game",Url=urlFor("123456")});f.showList(f.catalog[1],true);f.catalog.Add(new Entry{Title="Crew server",Url=urlFor(site+"/share?code=samplecode&type=Server"),Parent=f.chosen.Url});f.refreshIndex();f.persist();}
 using(var f=new Crew()){
 if(f.accounts.Count!=7||f.active!=7||f.current.Name!="Player 2"||!args(f.active,game).Contains("Profile8")||f.chosen.Url!=urlFor("123456"))return 9;
 if(f.matching().Length!=1||f.privateJoin.Enabled)return 20;
 f.ready=true;f.watch(f.accounts[0]);f.controlsForJoin();if(f.privateJoin.Enabled||f.launch[0].Enabled)return 113;f.cancel(f.accounts[0]);f.controlsForJoin();if(!f.privateJoin.Enabled||!f.launch[0].Enabled)return 21;
 f.library.SelectedIndex=0;if(f.matching().Length!=0||f.privateJoin.Enabled)return 22;
 f.library.SelectedIndex=2;if(publicGame(f.chosen)!=urlFor("123456")||!f.privateJoin.Enabled)return 23;
 f.library.SelectedIndex=1;
 long artificial=DateTime.UtcNow.AddMinutes(1).Ticks;var live=new Dictionary<int,long>{{123,artificial+900}};
 f.watch(f.current);f.deadline=DateTime.UtcNow.AddSeconds(90);f.sync(live,0);
 if(f.current.Pid!=123||!f.current.Auto)return 10;
 f.linking=f.accounts[0];f.sync(live,123);
 if(f.current.Pid!=0||f.accounts[0].Pid!=123||f.accounts[0].Auto)return 11;
 live[123]=artificial+990;f.sync(live,0);if(f.accounts[0].Pid!=0)return 12;
 f.linking=f.accounts[0];f.sync(live,123);
 f.watch(f.current);live[450]=artificial+1000;f.sync(live,0);if(f.current.Pid!=450)return 13;
 var hidden=new Dictionary<int,long>(live);hidden.Remove(450);f.watch(f.accounts[4]);
 f.syncScan(hidden,live,0,1000);f.syncScan(hidden,live,0,5100);
 if(f.current.Pid!=450)return 81;
 f.syncScan(hidden,hidden,0,6100);f.syncScan(live,live,0,7100);
 if(f.current.Pid!=450||f.accounts[4].Pid!=0)return 82;
 live.Remove(450);f.syncScan(live,live,0,8100);f.syncScan(live,live,0,11200);
 if(f.current.Pid!=0)return 14;
 live[460]=DateTime.UtcNow.AddMinutes(-2).Ticks;f.sync(live,0);
 if(f.accounts[4].Pid!=0)return 83;
 live.Remove(460);f.cancel(f.accounts[4]);f.watch(f.current);live[450]=artificial+1001;f.sync(live,0);
 if(f.current.Pid!=450)return 84;
 if(!f.hasGame()||safePage(urlFor("123456"),false)!=site+"/games/123456"||safePage(site+"/share?code=samplecode&type=Server",true)!=site+"/home"||safePage(site+"/games/123?privateServerLinkCode=secret",true)!=site+"/games/123#!/game-instances")return 112; if(target(urlFor("123456"),false)!=site+"/games/start?placeId=123456"||urlFor("https://evil.example/games/123")!=null)return 15;
 string privateUrl=urlFor(site+"/games/123/Test?privateServerLinkCode=examplecode");
 if(target(privateUrl,false)!=site+"/games/start?placeId=123&linkCode=examplecode"||decode(encode(privateUrl))!=privateUrl||!invite(urlFor(site+"/share?code=examplecode&type=Server")))return 16;
 f.watch(f.current);f.beginLink();if(f.waiting.Count!=0)return 19;f.watch(f.accounts[2]);f.watch(f.accounts[3]);live[501]=artificial+1200;live[502]=artificial+1150;f.sync(live,0);
 if(f.accounts[2].Pid!=502||f.accounts[3].Pid!=501)return 17;
 if(shareable(new Entry{Url=privateUrl})!=site+"/games/123"||shareable(new Entry{Url=urlFor(site+"/share?code=samplecode&type=Server")})!=null)return 25; f.query.Text="Blox";if(f.library.SelectedIndex!=0)return 26;f.query.Text="123456";if(f.library.SelectedIndex!=0||f.chosen.Url!=urlFor("123456"))return 27;f.query.Clear();
 f.togglePin();if(!f.chosen.Pinned||f.library.SelectedIndex!=0)return 33;
 f.remember(f.current,f.chosen);f.persist();
 using(var reloaded=new Crew()){
 if(reloaded.lastFor(reloaded.current)==null||!reloaded.lastFor(reloaded.current).Pinned||reloaded.matching().Length!=1)return 34;
 if(publicLines(reloaded.catalog).Length!=2||publicLines(reloaded.catalog).Any(u=>u.Contains("?")))return 35;
 reloaded.filter=2;reloaded.showList(null,false);if(reloaded.library.Items.Count!=1)return 36;
 reloaded.recall();if(reloaded.chosen.Url!=urlFor("123456"))return 37;
 }
 f.catalog[0].Pinned=true;f.catalog[1].Title="Harbor Run";f.catalog.Add(new Entry{Title="Summit Trail",Url=urlFor("9999")});f.remember(f.accounts[4],f.catalog[0]);f.catalog[2].Parent=f.catalog[0].Url;
 f.catalog[1].Url=urlFor("80461235");f.catalog[3].Url=urlFor("568137914");f.catalog[1].Pinned=false;f.showList(f.catalog[0],true); f.refresh.Stop();f.state.Text="Manual join";f.players.Text="4 Roblox processes";f.roster.SelectedIndex=4;f.accounts[4].Name="Sky";f.accounts[0].Name="Luna";f.accounts[1].Name="Orbit";f.accounts[2].Name="Nova";f.accounts[3].Name="Sage";f.select(f.active);f.accountCount.Text=f.accounts.Count+"";f.controlsForJoin();
 using(var small=new SessionPalette(f)){
 small.Location=new Point(-3500,-3200);small.ShowInTaskbar=false;small.Show();Application.DoEvents();
 using(var pic=new Bitmap(small.Width,small.Height)){small.DrawToBitmap(pic,new Rectangle(Point.Empty,small.Size));pic.Save("work/preview/switcher.png",System.Drawing.Imaging.ImageFormat.Png);}
 small.Close();
 }
 f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-4000,-3000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();
  f.repaintChanges();
 f.accounts[0].Group="Crew";f.accounts[0].UserId="1";
 f.showGroup("Crew",f.accounts[0].Slot);if(f.roster.Items.Count!=1||f.current!=f.accounts[0])return 101;
 f.showGroup("",f.accounts[4].Slot);
 string report=f.diagnostics();
 if(report.Contains("Crew")||report.Contains("Sky")||report.Contains("samplecode")||report.Contains(root)||report.Contains("Blox")||report.Contains("http"))return 127;
 string sample=Path.Combine(root,"OrbitDock-test.exe");File.Copy(Application.ExecutablePath,sample);
 if(newest(root)!=null||newest(root,new Version(3,3))!=typeof(Crew).Assembly.GetName().Version)return 128;
 Console.WriteLine("Preferences, snow pause, search, diagnostics and update detection passed");
 var back=f.backupLines().ToArray();if(back.Any(x=>x.Contains("samplecode")||x.Contains("Crew server")))return 102;
 f.restoreBackup(back,false);if(f.catalog.Count!=4||f.accounts.Count!=7)return 103;
 if(profileId("https://www.roblox.com/users/1/profile")!="1"||profileId("https://bad.com/users/1/profile")!="")return 104;
  using(var fresh=new Crew()){
 if(fresh.accounts[0].Group!="Crew"||fresh.accounts[0].UserId!="1")return 105;
 fresh.colorMode=1;fresh.applyTheme();fresh.colorMode=2;fresh.applyTheme();
 if(fresh.catalog.Count!=4||fresh.accounts.Count!=7)return 106;
 }
 f.repaintChanges();
  for(int n=0;n<40;n++){
    f.roster.SelectedIndex=n%2;f.library.SelectedIndex=n%2;Application.DoEvents();
    if(f.current!=f.accounts[n%2]||f.roster.SelectedIndices.Count!=1||f.library.SelectedIndices.Count!=1)return 110;
    foreach(ListBox list in new[]{f.roster,f.library}){
        using(var image=new Bitmap(list.Width,list.Height)){
           list.DrawToBitmap(image,list.ClientRectangle);
           for(int r=0;r<2;r++){
              var box=list.GetItemRectangle(r);
              if((image.GetPixel(box.Left+8,box.Top+box.Height/2).ToArgb()==chosenColor.ToArgb())!=(r==n%2))return 111;
           }
        }
    }
 }
 Console.WriteLine("40 alternating account and game selection checks passed");
 f.applyTheme();f.roster.SelectedIndex=4;f.library.SelectedIndex=0;Application.DoEvents();
 int paints=0; f.roster.Invalidated+=(sender,e)=>{paints++;};
 for(int j=0;j<300;j++){f.sync(live,0);f.controlsForJoin();}
 Console.WriteLine("Unchanged roster invalidations in 300 ticks: "+paints);
 if(paints!=0)return 85;
 var testServer=new Entry{Title="Menu check",Url=urlFor(site+"/share?code=anothercode&type=Server"),Parent=f.chosen.Url};
 f.catalog.Add(testServer);f.refreshIndex();f.controlsForJoin();
 int closed=0;
 for(int trial=0;trial<40;trial++){
 if(trial%2==0)f.exchange();else f.choosePrivate();
 var menu=trial%2==0?f.shareMenu:f.serverMenu;
 if(trial<2)menu.Closed+=delegate{closed++;};
 if(menu==null||menu.Items.Count!=2||!menu.Visible)return 86;
 menu.Close(trial%4<2?ToolStripDropDownCloseReason.AppClicked:ToolStripDropDownCloseReason.Keyboard);
 Application.DoEvents();if(menu.IsDisposed||menu.Visible)return 87;
 }
 if(closed!=40)return 88;
 Console.WriteLine("Menu dismissal tests passed: "+closed);
 f.catalog.Remove(testServer);f.refreshIndex();f.controlsForJoin();
 f.snowEnabled=true;f.updateSnow();
 f.fit(f,1056,714,1,false);f.coverView();f.confirmLaunch(f.chosen);f.easyAdd();
 f.snowEnabled=false;f.updateSnow();f.roster.SelectedIndex=2;f.library.SelectedIndex=1;capture4(f,"focus");f.roster.SelectedIndex=4;f.library.SelectedIndex=0;capture4(f,"home");f.snowEnabled=true;f.updateSnow();
 foreach(int percent in new[]{100,125,150,200}){
 f.fit(f,1056,714,percent/100.0,false);
 foreach(Control c in f.Controls)foreach(Control other in f.Controls)if(c.Visible&&other.Visible&&c!=other&&c.Bounds.IntersectsWith(other.Bounds)){File.WriteAllText("work/preview/overlap.txt",c.Text+" vs "+other.Text);return 18;}
 using(var pic=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(pic,new Rectangle(Point.Empty,f.Size));pic.Save("work/preview/screen"+percent+".png",System.Drawing.Imaging.ImageFormat.Png);}
 }}

 runExtraTests();return testTray();}
 #endif
 bool first;using(var instance=new System.Threading.Mutex(false,"FruitCrewLibrary6",out first)){if(!first){if(!requestRestore(wakeName))MessageBox.Show("An earlier version is open. Exit it before starting OrbitDock 4.0.","OrbitDock");return 0;}Application.Run(new Crew());}return 0;
 }
}































