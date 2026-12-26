using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
partial class Crew {
 Button addProfile,toolsButton,accountMore,historyButton,coversButton;
 bool streamer,light,sizing,sizingEnabled;
 Color customColor=Color.Empty;
 string extraFile{get{return Path.Combine(root,"appearance4.cfg");}}
 string displayName(Account a){return a==null?"":streamer?"Player "+(accounts.IndexOf(a)+1):a.Name;}
 string displayGame(Entry e){return streamer&&invite(e.Url)?"Private server":e.Title;}
 int footerY{get{return ClientSize.Height-px(130);}}
 Color sheet{get{return light?hex("F3F5F4"):ink;}}
 Color rowBg{get{return light?Color.White:panel;}}
 Color selectedBg{get{return light?hex("DDEBE7"):chosenColor;}}
 Color footerBg{get{return light?hex("E8ECEA"):foot;}}
 Color mainFg{get{return light?hex("1B2422"):textInk;}}
 Color quietFg{get{return light?hex("465651"):muted;}}
 Color softBg{get{return light?hex("DFE5E2"):shade;}}
 Color activeInk{get{return light?hex("11614B"):mint;}}
 void readExtra(){
    try{
       if(!File.Exists(extraFile))return;
       var v=File.ReadAllLines(extraFile);
       streamer=v.Contains("aliases");light=v.Contains("light");
       var code=v.FirstOrDefault(x=>x.StartsWith("#")&&x.Length==7);
       if(code!=null)customColor=ColorTranslator.FromHtml(code);
    }catch(Exception){}
 }
 void saveExtra(){
    Directory.CreateDirectory(root);
    safeWrite(extraFile,new[]{streamer?"aliases":"names",light?"light":"dark",customColor.IsEmpty?"default":ColorTranslator.ToHtml(customColor)});
 }
 readonly Timer toastTimer4=new Timer{Interval=3400};
 string toast4="";
 void notice4(string text){
    if(testing)return;
    toast4=text;toastTimer4.Stop();toastTimer4.Start();updateHint4();
 }
 void dismissNotice4(){
    toastTimer4.Stop();toast4="";updateHint4();
 }
 void updateHint4(){
    if(hint==null)return;
    var recent=lastFor(current);
    bool notice=toast4!=""&&linking==null&&waiting.Count==0;
    hint.Text=linking!=null?"Click the matching Roblox window within 15 seconds.":waiting.Count>0?"Waiting for Roblox. Cancel stops auto-link for the selected profile.":notice?toast4+"     ×":current==null?"":recent!=null?(spanish4?"Última solicitud   ":"Last request   ")+displayGame(recent):"Use Link to match an open window";
    hint.ForeColor=notice?activeInk:quietFg;
    hint.Cursor=notice?Cursors.Hand:Cursors.Default;
 }
 void initExtra(){
    toastTimer4.Tick+=delegate{dismissNotice4();};hint.Click+=delegate{dismissNotice4();};
    Disposed+=delegate{toastTimer4.Dispose();};
    tips.SetToolTip(shareButton,"Recent games, collections, packs and desktop shortcuts");
    tips.SetToolTip(toolsButton,"Appearance, privacy, updates and troubleshooting");
    tips.SetToolTip(coversButton,"Browse games by cover");
    tips.SetToolTip(accountMore,"Favorites, account order and removal");
    tips.SetToolTip(historyButton,"Time linked to Roblox windows");
    readKeys4();
 }
 void updateProfileButtons(bool has){
    if(accountMore==null)return;
    accountMore.Enabled=has;modify.Enabled=has&&!streamer;
    addProfile.BackColor=accounts.Count==0?mint:softBg;
    addProfile.ForeColor=accounts.Count==0?ink:mainFg;
    if(streamer)groupPicker.Text="Groups hidden";
    groupPicker.Enabled=!streamer;
 }
 void applyExtras(){
    if(!customColor.IsEmpty)mint=accent=customColor;
    BackColor=sheet;
    foreach(Control c in Controls){
       if(c is Label){
          c.BackColor=(c==hint||c==detail||c==selection||c==reason)?footerBg:sheet;
          c.ForeColor=c==hint||c==reason||c==players||c==selection||c==accountCount?quietFg:mainFg;
       }else if(c is Button){c.BackColor=softBg;c.ForeColor=mainFg;}
    }
    roster.BackColor=library.BackColor=rowBg;
    query.BackColor=softBg;query.ForeColor=mainFg;
    launch[0].BackColor=mint;launch[0].ForeColor=ink;
    snowButton.ForeColor=snowEnabled?activeInk:quietFg;
    updateProfileButtons(current!=null);
    if(streamer)modify.Enabled=false;
    updateHint4();
    toolsButton.Text=streamer?"Privacy  ▾":"More  ▾";
    Invalidate(true);
 }
 void enableSizing(){
    sizingEnabled=true;sizeLimits();Resize+=delegate{resizeDock();};
    ResizeEnd+=delegate{resizeDock();};
 }
 void sizeLimits(){
    MinimumSize=SizeFromClientSize(new Size(px(1056),px(714)));
 }
 void resizeDock(){
    if(sizing||!sizingEnabled||WindowState==FormWindowState.Minimized||Disposing||IsDisposed)return;
    sizing=true;SuspendLayout();
    try{
      int dx=Math.Max(0,ClientSize.Width-px(1056)),dy=Math.Max(0,ClientSize.Height-px(714));
      foreach(var pair in design){
         Control c=pair.Key;var r=pair.Value.Box;
         int x=px(r.X),y=px(r.Y),w=px(r.Width),h=px(r.Height);
         if(c==roster||c==library)h+=dy;
         if(r.Y>=484)y+=dy;
         if(c==library||c==reason||c==query)w+=dx;
         else if(c==launch[0])w+=dx/2;
         else if(c==privateJoin){x+=dx/2;w+=dx-dx/2;}
         else if(r.X>=768||r.Y<72&&r.X>=512||c==coversButton)x+=dx;
         c.SetBounds(x,y,w,h);
      }
    }finally{ResumeLayout(true);sizing=false;Invalidate();}
 }
 ContextMenuStrip toolMenu4;
 void moreTools(){
   if(toolMenu4==null)toolMenu4=ownedMenu();
   if(toolMenu4.Visible)return;
   while(toolMenu4.Items.Count>0)toolMenu4.Items[0].Dispose();
   Action<string,Action> item=(label,action)=>menuAction(toolMenu4,label,action);
   item(streamer?"Show profile names":"Streamer mode",togglePrivacy);
   item(light?"Use graphite theme":"Use light home screen",delegate{light=!light;applyTheme();saveExtra();});
   item("Custom accent…",chooseAccent);
   if(!customColor.IsEmpty)item("Reset accent",delegate{customColor=Color.Empty;applyTheme();saveExtra();});
   item(translate4("Language and shortcuts…"),keysDialog4);
   item("GitHub updates…",releaseSettings);
   item("Troubleshoot…",troubleshoot);
   item("Quick guide",help);
   toolMenu4.Items.Add(new ToolStripSeparator());
   item("Close all Roblox windows…",closePlayers);
   presentMenu(toolMenu4,toolsButton);
 }
 void togglePrivacy(){
    if(!streamer&&!testing&&MessageBox.Show(this,"Hide account names, avatars, groups and private server titles on the main screen. Browser windows, editors, file dialogs and other apps may still show personal information. Review your capture before sharing.","Streamer mode",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
    if(palette!=null&&!palette.IsDisposed)palette.Close();
    if(dashboard!=null&&!dashboard.IsDisposed)dashboard.Close();
    streamer=!streamer;query.Clear();showGroup("",active);select(active);applyExtras();saveExtra();
 }
 void chooseAccent(){
   using(var d=new ColorDialog{Color=mint,FullOpen=true}){
      if(d.ShowDialog(this)!=DialogResult.OK)return;
      var c=d.Color;
      Func<byte,double> lin=b=>b<=10?b/3294.6:Math.Pow((b/255.0+.055)/1.055,2.4);
      if(.2126*lin(c.R)+.7152*lin(c.G)+.0722*lin(c.B)<.25){MessageBox.Show(this,"Choose a brighter accent so button text stays readable.");return;}
      customColor=c;applyTheme();saveExtra();
   }
 }
 bool confirmLaunch(Entry requested){
   using(var d=dialogBox("Check the next launch",326)){
      note(d,"Another Roblox window is open",20,30,mint);
      string running=String.Join(", ",accounts.Where(x=>x.Pid!=0).Select(displayName));
      note(d,"Linked now   "+(running==""?"No confirmed profile":running),58,32,Color.White).AutoEllipsis=true;
      note(d,"Opening   "+displayName(current)+"   /   "+displayGame(requested),98,40,Color.White).AutoEllipsis=true;
      note(d,"Check the username in Edge before pressing Play. A different profile name here does not prove a different Roblox login. Another launch can disconnect your current game.",146,88,muted);
      d.CancelButton=actionButton(d,"Cancel",24,260,98,false,()=>d.Close());
      actionButton(d,"Switcher",130,260,116,false,()=>{d.Close();BeginInvoke((Action)showSessions);});
      actionButton(d,"Continue in Edge",254,260,222,true,()=>d.DialogResult=DialogResult.OK);
      fit(d,500,326,scale,false);
      #if TEST
      if(testing){capture4(d,"confirm");return false;}
      #endif
      return d.ShowDialog(this)==DialogResult.OK;
   }
 }
 void troubleshoot(){
    using(var d=dialogBox("OrbitDock   /   Troubleshooting",390)){
       note(d,"Launch check",20,26,mint);
       note(d,edge==null?"Microsoft Edge was not found. Install Edge before signing in.":!ready?"Finish playing, exit Roblox, then start OrbitDock first.":current==null?"Add an account to start.":waiting.Count>0?"Waiting for a window. Select its profile and choose Cancel to stop matching.":hasGame()?"A player is open. Check the signed-in username before using another profile.":"Ready. If a link is wrong, use Unlink, then Link and click the right Roblox window.",54,82,Color.White);
       note(d,diagnostics(),142,174,muted);
       actionButton(d,"Quick guide",24,328,140,false,help);
       actionButton(d,"Copy diagnostics",176,328,188,false,()=>{Clipboard.SetText(diagnostics());d.Close();});
       d.CancelButton=actionButton(d,"Close",372,328,104,true,()=>d.Close());
       fit(d,500,390,scale,false);d.ShowDialog(this);
    }
 }
}
