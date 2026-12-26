using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Crew {
 Button shareButton;
 ContextMenuStrip shareMenu, serverMenu;
 // WinForms still uses the dropdown after raising Closed. Keep both menus
 // owned by the launcher, rather than disposing them during dismissal.
 ContextMenuStrip ownedMenu(){
    var popup=new ContextMenuStrip();styleMenu(popup);
    Disposed+=delegate { popup.Dispose(); };
    return popup;
 }
 void menuAction(ContextMenuStrip menu,string title,Action run){
    menu.Items.Add(title,null,delegate{
       if(IsDisposed || Disposing || !IsHandleCreated)return;
       BeginInvoke((MethodInvoker)delegate {
          if(!IsDisposed && !Disposing)try{run();}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
       });
    });
 }
 void presentMenu(ContextMenuStrip menu,Button anchor){
    if(menu.Visible || !anchor.Visible || !anchor.Enabled || menu.Items.Count==0)return;
    // Both controls sit at the right edge. Use the anchor's right edge
    // so keyboard and pointer invocation share one placement.
    menu.Show(anchor,new System.Drawing.Point(anchor.ClientSize.Width,anchor.ClientSize.Height),ToolStripDropDownDirection.BelowLeft);
 }
 void exchange(){
 if(shareMenu==null){ var menu=shareMenu=ownedMenu();
 menuAction(menu,"Export public game links…",delegate{
 try{
 string[] lines=publicLines(catalog);
 if(lines.Length==0){MessageBox.Show("Add a public game with a place ID first.");return;}
 using(var d=new SaveFileDialog{Title="Export "+lines.Length+" public game links",Filter="Text files|*.txt",FileName="OrbitDock-games.txt"}){
 if(d.ShowDialog(this)==DialogResult.OK){if(Path.GetFullPath(d.FileName).StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){MessageBox.Show("Choose an export location outside the profile folder.");return;}File.WriteAllLines(d.FileName,lines);}
 }
 }catch(Exception e){MessageBox.Show(e.Message,Text);}
 });
 menuAction(menu,"Import game links…",delegate{
 try{
 using(var d=new OpenFileDialog{Title="Import public Roblox game links",Filter="Text files|*.txt"}){
 if(d.ShowDialog(this)!=DialogResult.OK)return;
 if(new FileInfo(d.FileName).Length>256000){MessageBox.Show("Choose a file smaller than 250 KB.");return;}
 var links=File.ReadLines(d.FileName).Select(s=>urlFor(s)).Where(s=>s!=null&&!invite(s)&&s.Contains("/games/")&&!catalog.Any(x=>x.Url==s)).Distinct().Take(101).ToArray();
 if(links.Length>100){MessageBox.Show("Import up to 100 new games at a time.");return;}
 if(links.Length==0){MessageBox.Show("No new public place links found. Use one URL or place ID per line.");return;}
 if(MessageBox.Show(this,"Add "+links.Length+" public games? You can rename them with Edit. No games will launch.","Import links",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 foreach(var url in links)catalog.Add(new Entry{Title="Place "+place(url),Url=url});
 showList(catalog.Last(),true);persist();if(artEnabled)requestArt();
 }
 }catch(Exception e){MessageBox.Show(e.Message,Text);}
 });
 } presentMenu(shareMenu,shareButton);
 }

 void choosePrivate(){
    var items=matching();
    if(items.Length==0)return;
    if(items.Length==1){play(false,false,items[0]);return;}
    if(serverMenu==null)serverMenu=ownedMenu();
    if(serverMenu.Visible)return;
    while(serverMenu.Items.Count!=0)serverMenu.Items[0].Dispose();
    foreach(var item in items){
       var server=item;
       menuAction(serverMenu,(streamer?"Private server "+(Array.IndexOf(items,server)+1):server.Title.Replace("&","&&")),delegate{
          try{
             if(matching().Contains(server))play(false,false,server);
          }catch(Exception ex){MessageBox.Show(ex.Message,Text);}
       });
    }
    presentMenu(serverMenu,privateJoin);
 }
}


