using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;

partial class Crew {
    ContextMenuStrip libraryTools;
    static string recentFile4 { get { return Path.Combine(root,"recent-places.tsv"); } }
    static string setsFile4 { get { return Path.Combine(root,"collections.tsv"); } }
    const string packHeader4="OrbitDock public places 1";
    const string packFormat4="OrbitDock game night pack|*.orbitpack";
    static bool canonicalPlace4(string url){
        const string prefix=site+"/games/";
        if(url==null||!url.StartsWith(prefix,StringComparison.Ordinal))return false;
        string id=url.Substring(prefix.Length);
        return id.All(c=>c>='0'&&c<='9')&&validId(id);
    }
    static string[] canonicalGames4(IEnumerable<Entry> games){
        return publicLines(games).Where(canonicalPlace4).ToArray();
    }
    static string[] readRecent4(){
        return File.Exists(recentFile4)?File.ReadLines(recentFile4).Take(24).Where(canonicalPlace4).Distinct().ToArray():new string[0];
    }
    void noteRecent(Entry requested){
        // A history write must never interrupt launch or window matching.
        string url=shareable(requested);
        if(!canonicalPlace4(url))return;
        try{
            Directory.CreateDirectory(root);
            safeWrite(recentFile4,new[]{url}.Concat(readRecent4()).Distinct().Take(24));
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static Dictionary<string,string[]> loadSets4(){
        var sets=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
        if(File.Exists(setsFile4))foreach(string line in File.ReadLines(setsFile4)){
            var fields=line.Split('\t');
            string name=clean(fields[0],36);
            if(name.Length>0)sets[name]=fields.Skip(1).Where(canonicalPlace4).Distinct().ToArray();
        }
        return sets;
    }
    static void saveSets4(Dictionary<string,string[]> sets){
        Directory.CreateDirectory(root);
        safeWrite(setsFile4,sets.Select(pair=>clean(pair.Key,36)+"\t"+String.Join("\t",pair.Value.Where(canonicalPlace4).Distinct())));
    }
    static string[] readPack4(string[] rows){
        if(rows.Length<2||rows.Length>101||rows[0]!=packHeader4||!rows.Skip(1).All(canonicalPlace4))
            throw new FormatException("Choose an OrbitDock pack with 1 to 100 public Roblox game links.");
        return rows.Skip(1).Distinct().ToArray();
    }
    void tool4(string label,Action run){
        menuAction(libraryTools,label,delegate{try{run();}catch(Exception ex){MessageBox.Show(this,ex.Message,"Library tools");}});
    }
    void libraryOptions(){
        if(libraryTools==null){
            libraryTools=ownedMenu();
            tool4("Recent games…",delegate{browseGames4(true);});
            tool4("Collections and game night packs…",delegate{browseGames4(false);});
            tool4("Preview and import pack…",importPack4);
            tool4("Create desktop shortcut…",shortcut4);
            tool4("Share public links…",exchange);
            libraryTools.Items.Add(new ToolStripSeparator());
            tool4("Remove selected game or invite…",removeGame);
        }
        presentMenu(libraryTools,shareButton);
    }
    static string shortcutText4(string url){
        if(!canonicalPlace4(url))throw new FormatException("Select a public game first.");
        return "[InternetShortcut]\r\nURL="+url+"\r\n";
    }
    void shortcut4(){
        string url=chosen==null||invite(chosen.Url)?null:shareable(chosen);
        string body=shortcutText4(url);
        string desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if(!Directory.Exists(desktop))throw new IOException("Desktop folder unavailable.");
        string fileName="Roblox - "+place(url)+".url";
        if(MessageBox.Show(this,"Create "+fileName+" on your desktop? It opens the public game page in your default browser, outside OrbitDock.\r\n\r\n"+url,"Desktop shortcut",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        string path=Path.Combine(desktop,fileName);
        if(File.Exists(path))throw new IOException("This desktop shortcut already exists.");
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
        using(var writer=new StreamWriter(stream,Encoding.ASCII))writer.Write(body);
    }
    void exportPack4(Form owner,string[] urls){
        if(urls.Length<1||urls.Length>100)throw new FormatException("Check 1 to 100 games to export.");
        using(var save=new SaveFileDialog{Filter=packFormat4,DefaultExt="orbitpack",FileName="Game night.orbitpack"}){
            if(save.ShowDialog(owner)!=DialogResult.OK)return;
            string path=Path.GetFullPath(save.FileName);
            if(path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||!path.EndsWith(".orbitpack",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Save a .orbitpack file outside your profile folder.");
            safeWrite(path,new[]{packHeader4}.Concat(urls.Where(canonicalPlace4)));
        }
    }
    CheckedListBox packList4(Form d,int y,int height){
        var list=new CheckedListBox{Bounds=new Rectangle(24,y,452,height),BackColor=panel,ForeColor=textInk,
            CheckOnClick=true,BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,AccessibleName="Public games"};
        d.Controls.Add(list);return list;
    }
    void importPack4(){
        string[] urls;
        using(var file=new OpenFileDialog{Filter=packFormat4}){
            if(file.ShowDialog(this)!=DialogResult.OK)return;
            if(new FileInfo(file.FileName).Length>16384)throw new FormatException("This pack is too large.");
            urls=readPack4(File.ReadAllLines(file.FileName));
        }
        using(var d=dialogBox("Preview game night pack",452)){
            note(d,"Only public game links are shared. Choose games to add. Existing games stay in place and nothing launches.",20,48,muted);
            var list=packList4(d,76,284);
            foreach(var url in urls){
                bool known=catalog.Any(e=>e.Url==url);
                list.Items.Add(url+(known?"   ·   In library":""),!known);
            }
            d.CancelButton=actionButton(d,"Cancel",24,388,104,false,d.Close);
            d.AcceptButton=actionButton(d,"Add checked games",256,388,220,true,delegate{
                if(damaged)throw new IOException("Repair your library before importing games.");
                var selected=list.CheckedIndices.Cast<int>().Select(i=>urls[i]).Where(u=>!catalog.Any(e=>e.Url==u)).ToArray();
                if(selected.Length==0)throw new FormatException("Check at least one new public game.");
                var entries=selected.Select(u=>new Entry{Url=u,Title="Place "+place(u)}).ToList();
                catalog.AddRange(entries);showList(entries[0],true);persist();
                if(artEnabled)requestArt();d.Close();
            });
            fit(d,500,452,scale,false);d.ShowDialog(this);
        }
    }
    void browseGames4(bool recent){
        var byUrl=catalog.Where(e=>!invite(e.Url)&&canonicalPlace4(e.Url)).GroupBy(e=>e.Url).ToDictionary(g=>g.Key,g=>g.First());
        var sets=recent?null:loadSets4();
        var order=recent?readRecent4().Where(byUrl.ContainsKey).ToArray():canonicalGames4(catalog);
        using(var d=dialogBox(recent?"Recent games":"Collections and game night packs",504)){
            if(recent){
                note(d,"Last 24 public game pages requested from this PC. Select a game to find it in your library.",20,56,muted);
                var items=new ListBox{Bounds=new Rectangle(24,84,452,320),IntegralHeight=false,BackColor=panel,ForeColor=textInk,BorderStyle=BorderStyle.None,AccessibleName="Recent games"};
                d.Controls.Add(items);
                foreach(var url in order)items.Items.Add(byUrl[url]);
                if(order.Length>0)items.SelectedIndex=0;
                else note(d,"No recent games in your library",408,24,muted);
                actionButton(d,"Clear history",24,440,148,false,delegate{
                    if(MessageBox.Show(d,"Clear recent games for this PC? Saved games stay in place.","Recent games",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    Directory.CreateDirectory(root);safeWrite(recentFile4,new string[0]);d.Close();
                });
                var pick=actionButton(d,"Select game",288,440,188,true,delegate{
                    var e=items.SelectedItem as Entry;if(e==null)return;
                    showList(e,true);queueSelectionSave();d.Close();
                });
                pick.Enabled=order.Length>0;d.AcceptButton=pick;items.DoubleClick+=delegate{pick.PerformClick();};
            }else{
                note(d,"Choose a collection or type a new name",16,24,mint);
                var names=new ComboBox{Bounds=new Rectangle(24,44,452,30),FlatStyle=FlatStyle.Flat,MaxLength=36,BackColor=panel,ForeColor=textInk,AccessibleName="Collection name"};
                d.Controls.Add(names);
                names.Items.AddRange(sets.Keys.OrderBy(n=>n).Cast<object>().ToArray());
                note(d,"Checked games appear first. Packs share only public links. Highlight a row to select that game in your library.",84,48,muted);
                var list=packList4(d,140,224);
                Action<string[]> fill=delegate(string[] selected){
                    list.BeginUpdate();list.Items.Clear();
                    var keys=new HashSet<string>(selected);
                    foreach(var url in selected.Concat(order).Where(byUrl.ContainsKey).Distinct())
                        list.Items.Add(byUrl[url],keys.Contains(url));
                    if(list.Items.Count>0)list.SelectedIndex=0;
                    list.EndUpdate();
                };
                fill(chosen==null?new string[0]:new[]{chosen.Url});
                names.SelectedIndexChanged+=delegate{if(names.SelectedIndex>=0)fill(sets[(string)names.SelectedItem]);};
                Func<string[]> checkedUrls=()=>canonicalGames4(list.CheckedItems.Cast<Entry>());
                actionButton(d,"Save collection",24,384,164,false,delegate{
                    string name=clean(names.Text,36);var urls=checkedUrls();
                    if(name==""||urls.Length==0)throw new FormatException("Enter a name and check at least one game.");
                    if(sets.ContainsKey(name)&&MessageBox.Show(d,"Replace this collection with the checked games?",name,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    sets[name]=urls;saveSets4(sets);
                    names.Items.Clear();names.Items.AddRange(sets.Keys.OrderBy(n=>n).Cast<object>().ToArray());names.SelectedIndex=names.FindStringExact(name);fill(urls);
                });
                actionButton(d,"Delete",196,384,104,false,delegate{
                    string name=clean(names.Text,36);
                    if(!sets.ContainsKey(name))throw new FormatException("Select a saved collection first.");
                    if(MessageBox.Show(d,"Remove this collection? Your games stay in the library.",name,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    sets.Remove(name);saveSets4(sets);names.Items.Clear();names.Items.AddRange(sets.Keys.OrderBy(n=>n).Cast<object>().ToArray());names.Text="";fill(new string[0]);
                });
                actionButton(d,"Export pack",308,384,168,false,delegate{exportPack4(d,checkedUrls());});
                d.CancelButton=actionButton(d,"Close",24,440,104,false,d.Close);
                actionButton(d,"Select game",288,440,188,true,delegate{
                    var e=list.SelectedItem as Entry;
                    if(e==null)throw new FormatException("Highlight a game first.");
                    showList(e,true);queueSelectionSave();d.Close();
                });
            }
            fit(d,500,504,scale,false);d.ShowDialog(this);
        }
    }
#if TEST
    void testLibrary4(){
        var one=new Entry{Url=urlFor("8046"),Title="Sample"};
        var two=new Entry{Url=urlFor("600"),Title="Second"};
        var hidden=new Entry{Url=one.Url+"?privateServerLinkCode=private"};
        var urls=canonicalGames4(new[]{one,hidden,one,two});
        if(!urls.SequenceEqual(new[]{one.Url,two.Url})||!readPack4(new[]{packHeader4}.Concat(urls).ToArray()).SequenceEqual(urls))throw new Exception("Pack roundtrip");
        foreach(var bad in new[]{hidden.Url,"https://example.org/games/12",one.Url+"\nURL=example",site+"/share?code=hidden&type=Server"}){
            try{readPack4(new[]{packHeader4,bad});throw new Exception("Accepted non-public pack");}catch(FormatException){}
            try{shortcutText4(bad);throw new Exception("Accepted non-public shortcut");}catch(FormatException){}
        }
        noteRecent(one);noteRecent(two);noteRecent(hidden);
        if(!readRecent4().Take(2).SequenceEqual(urls)||File.ReadAllText(recentFile4).Contains("private"))throw new Exception("Recent games");
        saveSets4(new Dictionary<string,string[]>{{"Friday",urls}});
        if(!loadSets4()["Friday"].SequenceEqual(urls))throw new Exception("Saved collections");
        Console.WriteLine("Public pack, shortcut, recent and collection checks passed");
    }
#endif
}
