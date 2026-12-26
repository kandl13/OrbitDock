using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class Crew {
    // Persist only slot, UTC start and observed duration. An app restart starts a new observation.
    sealed class WindowObservation {
        public int Slot,Pid;
        public long Stamp,Start,Milliseconds;
        public string Line(){return Slot+"\t"+Start+"\t"+Milliseconds;}
        public static WindowObservation Parse(string line){
            var parts=line.Split('\t');int slot;long start,ms;
            if(parts.Length!=3||!int.TryParse(parts[0],out slot)||slot<0||
               !long.TryParse(parts[1],out start)||start<1||start>DateTime.MaxValue.Ticks||
               !long.TryParse(parts[2],out ms)||ms<0||ms>315360000000L)return null;
            return new WindowObservation{Slot=slot,Start=start,Milliseconds=ms};
        }
    }
    readonly List<WindowObservation> observations=new List<WindowObservation>();
    readonly Dictionary<Account,WindowObservation> observing=new Dictionary<Account,WindowObservation>();
    bool observedLoaded,observedDirty,observationWriteError;
    long observationClock,observationSave;
    string historyPath{get{return Path.Combine(root,"windows4.tsv");}}
    void loadHistory(){
        if(observedLoaded)return;
        observedLoaded=true;
        FormClosed+=delegate{flushHistory();};
        try{
            if(File.Exists(historyPath))
                observations.AddRange(File.ReadLines(historyPath).Take(500).Select(WindowObservation.Parse)
                     .Where(o=>o!=null&&accounts.Any(a=>a.Slot==o.Slot)));
        }catch(IOException){observationWriteError=true;}catch(UnauthorizedAccessException){observationWriteError=true;}
    }
    void flushHistory(){
        if(!observedDirty)return;
        observationSave=pollClock.ElapsedMilliseconds;
        try{
            Directory.CreateDirectory(root);
            safeWrite(historyPath,observations.OrderByDescending(o=>o.Start).Take(500).Select(o=>o.Line()));
            observedDirty=false;observationWriteError=false;
        }catch(IOException){observationWriteError=true;}catch(UnauthorizedAccessException){observationWriteError=true;}
    }
    void forgetHistory(Account a){
        if(a==null)return;
        loadHistory();
        observing.Remove(a);
        if(observations.RemoveAll(o=>o.Slot==a.Slot)>0){observedDirty=true;flushHistory();}
    }
    void pollHistory(){
        loadHistory();
        long now=pollClock.ElapsedMilliseconds;
        long delta=now-observationClock;
        observationClock=now;
        // Avoid crediting long gaps, e.g. sleep or a suspended process.
        if(delta>15000||delta<0)delta=0;
        bool ended=false;
        foreach(var pair in observing.ToArray()){
            var a=pair.Key;var record=pair.Value;
            if(!accounts.Contains(a)||a.Pid!=record.Pid||a.Stamp!=record.Stamp){
                observing.Remove(a);ended=true;
                if(!accounts.Contains(a))observations.RemoveAll(o=>o.Slot==a.Slot);
                observedDirty=true;
            }else if(delta>0){record.Milliseconds+=delta;observedDirty=true;}
        }
        foreach(var a in accounts){
            if(a.Pid==0||observing.ContainsKey(a))continue;
            var record=new WindowObservation{Slot=a.Slot,Pid=a.Pid,Stamp=a.Stamp,Start=DateTime.UtcNow.Ticks};
            observing.Add(a,record);observations.Insert(0,record);observedDirty=true;
        }
        while(observations.Count>500){
            int n=observations.FindLastIndex(r=>!observing.ContainsValue(r));
            if(n<0)break;
            observations.RemoveAt(n);
        }
        if(ended||now-observationSave>=60000)flushHistory();
    }
    static string observationDuration(long ms){
        var elapsed=TimeSpan.FromMilliseconds(ms);
        if(ms<60000)return (int)elapsed.TotalSeconds+" sec";
        return (int)elapsed.TotalHours+"h "+elapsed.Minutes+"m";
    }
    void historyDialog(){
        pollHistory();flushHistory();
        using(var d=dialogBox("OrbitDock   /   Window history",504)){
            note(d,"Linked window time",16,24,mint);
            note(d,"The last 500 sessions recorded while OrbitDock was open. Time includes idle windows and the Roblox lobby.",44,48,muted);
            var profiles=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(24,100,452,30),BackColor=panel,ForeColor=textInk};
            var snapshot=accounts.ToArray();
            profiles.Items.Add("All profiles");
            foreach(var a in snapshot)profiles.Items.Add(displayName(a));
            d.Controls.Add(profiles);
            var total=note(d,"",138,24,mint);
            var list=new ListView{Bounds=new Rectangle(24,172,452,256),View=View.Details,FullRowSelect=true,BackColor=panel,ForeColor=textInk,BorderStyle=BorderStyle.None,HeaderStyle=ColumnHeaderStyle.Nonclickable,AccessibleName="Window sessions"};
            list.Columns.Add("Profile",px(156));
            list.Columns.Add("Linked",px(168));
            list.Columns.Add("Time",px(100));
            d.Controls.Add(list);
            Action render=delegate{
                var selected=profiles.SelectedIndex>0?snapshot[profiles.SelectedIndex-1]:null;
                long sum=0;
                list.BeginUpdate();list.Items.Clear();
                foreach(var record in observations){
                    if(selected!=null&&selected.Slot!=record.Slot)continue;
                    var a=snapshot.FirstOrDefault(x=>x.Slot==record.Slot);
                    if(a==null)continue;
                    sum+=record.Milliseconds;
                    list.Items.Add(new ListViewItem(new[]{displayName(a),new DateTime(record.Start,DateTimeKind.Utc).ToLocalTime().ToString("g"),observationDuration(record.Milliseconds)}));
                }
                list.EndUpdate();
                total.Text=observationWriteError?"History file unavailable":list.Items.Count==0?"No window history yet":observationDuration(sum)+" across "+list.Items.Count+" linked session"+(list.Items.Count==1?"":"s");
            };
            profiles.SelectedIndexChanged+=delegate{render();};
            profiles.SelectedIndex=Math.Max(0,Array.IndexOf(snapshot,current)+1);
            actionButton(d,"Clear all history",24,444,176,false,delegate{
                if(MessageBox.Show(d,"Clear window history for all profiles? Linked windows will start a new entry.","Clear all history",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                observations.Clear();observing.Clear();observedDirty=true;flushHistory();render();
            });
            d.CancelButton=actionButton(d,"Close",356,444,120,true,d.Close);
            fit(d,500,504,scale,false);d.ShowDialog(this);
        }
    }
#if TEST
    void testHistory4(){
        var test=new Account{Name="Synthetic4",Group="WindowGroup4",Slot=2147483000,Stamp=800,Pid=991};
        accounts.Add(test);
        try{
            pollHistory();
            if(!observing.ContainsKey(test)||!filteredWindows(displayName(test)).Contains(test))throw new Exception("Switcher search");
            if(!streamer&&!filteredWindows("WindowGroup4").Contains(test))throw new Exception("Group search");
            var record=observing[test];observationClock-=3500;pollHistory();
            if(record.Milliseconds<3500||WindowObservation.Parse(record.Line()).Milliseconds!=record.Milliseconds||record.Line().Contains(test.Name))throw new Exception("Window duration");
            test.Pid=0;pollHistory();
            if(observing.ContainsKey(test)||filteredWindows("").Contains(test))throw new Exception("Closed window");
            if(WindowObservation.Parse("invalid")!=null)throw new Exception("Corrupt history");
        }finally{forgetHistory(test);accounts.Remove(test);}
    }
#endif
}

