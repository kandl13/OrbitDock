using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Crew {
 Dashboard dashboard;
 void showDashboard(){
    if(dashboard==null || dashboard.IsDisposed){
        dashboard=new Dashboard(this);
        dashboard.Show(this);
    }else{
        dashboard.WindowState=FormWindowState.Normal;
        dashboard.Activate();
    }
 }

 sealed class Dashboard:Form {
    readonly Crew host;
    readonly Timer poll=new Timer{Interval=1500};
    readonly CrewList table=new CrewList();
    readonly ClearButton focus=new ClearButton(), arrange=new ClearButton();
    readonly Color violet=textInk;
    readonly Color amber=Color.FromArgb(255,193,117);
    readonly List<Font> fonts=new List<Font>();
    Font small,body,strong,hero,heading;
    double scaleFactor;
    int px(int x){return (int)Math.Round(x*scaleFactor);}
    Rectangle box(int x,int y,int w,int h){return new Rectangle(px(x),px(y),px(w),px(h));}
    Font make(int size,bool bold){
        var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",(float)(size*scaleFactor),FontStyle.Regular,GraphicsUnit.Pixel);
        fonts.Add(font);return font;
    }
    sealed class Sample{
        public Account Account;
        public int Pid;
        public long Stamp,Time,Work=-1,Memory=-1;
        public double Cpu=-1;
        public TimeSpan? Age;
        public override string ToString(){return Account.Name;}
    }
    Sample[] data=new Sample[0];
    string alert;
    DateTime alertEnd;
    public Dashboard(Crew owner){
        host=owner;Text="OrbitDock   /   Session dashboard";Icon=host.Icon;
        AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;
        BackColor=owner.ink;DoubleBuffered=true;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;KeyPreview=true;
        table.BorderStyle=BorderStyle.None;table.IntegralHeight=false;
        table.BackColor=host.panel;table.ForeColor=host.muted;
        table.DrawMode=DrawMode.OwnerDrawFixed;table.DrawItem+=draw;
        table.AccessibleName="Linked Roblox processes";
        table.Empty="No linked windows yet. Launch a game or link an open Roblox window in OrbitDock.";
        table.DoubleClick+=delegate{if(focus.Enabled)focus.PerformClick();};
        table.SelectedIndexChanged+=delegate{focus.Enabled=table.SelectedIndex>=0;};
        focus.Text="Focus window";focus.BackColor=shade;focus.ForeColor=Color.White;
        focus.Click+=delegate{bring();};
        arrange.Text="Arrange windows";arrange.BackColor=host.mint;arrange.ForeColor=host.ink;
        arrange.Click+=delegate{host.showLayouts();};
        foreach(var b in new[]{focus,arrange}){
            b.Cursor=Cursors.Hand;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        }
        Controls.AddRange(new Control[]{table,focus,arrange});
        using(var g=host.CreateGraphics())layout(g.DpiX/96.0,Screen.FromControl(owner));
        KeyDown+=delegate(object s,KeyEventArgs e){
            if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Close();}
            else if(e.KeyCode==Keys.Enter&&table.Focused){e.SuppressKeyPress=true;focus.PerformClick();}
        };
        poll.Tick+=delegate{if(Visible&&WindowState!=FormWindowState.Minimized)update();};
        Shown+=delegate{update();poll.Start();};
    }
    void layout(double ratio,Screen display){
        var area=display.WorkingArea;
        scaleFactor=Math.Min(ratio,Math.Min((area.Width-24.0)/836,(area.Height-56.0)/556));
        var old=fonts.ToArray();fonts.Clear();
        SuspendLayout();ClientSize=new Size(px(836),px(556));
        small=make(12,true);body=make(13,false);strong=make(14,true);hero=make(25,true);heading=make(23,true);
        table.Font=body;table.ItemHeight=px(54);table.Bounds=box(22,213,792,270);table.Height=table.ItemHeight*5;
        focus.Font=strong;focus.Bounds=box(466,19,151,40);
        arrange.Font=strong;arrange.Bounds=box(628,19,186,40);
        ResumeLayout(true);foreach(var f in old)f.Dispose();Invalidate(true);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x2E0&&host!=null&&scaleFactor>0){
            var r=(NativeRect)System.Runtime.InteropServices.Marshal.PtrToStructure(m.LParam,typeof(NativeRect));
            var pos=new Point(r.left,r.top);
            layout((m.WParam.ToInt32()&65535)/96.0,Screen.FromPoint(pos));Location=pos;return;
        }
        base.WndProc(ref m);
    }
    protected override void Dispose(bool disposing){
        if(disposing){poll.Dispose();foreach(var f in fonts)f.Dispose();fonts.Clear();}
        base.Dispose(disposing);
    }
    static bool expected(Exception e){
        return e is InvalidOperationException || e is ArgumentException || e is System.ComponentModel.Win32Exception ||
               e is UnauthorizedAccessException || e is NotSupportedException || e is System.Security.SecurityException;
    }
    static double usage(long work,long elapsed,int cores){
        if(work<0||elapsed<=0||cores<=0)return -1;
        return Math.Min(100,100.0*work/TimeSpan.TicksPerSecond*Stopwatch.Frequency/elapsed/cores);
    }
    Sample read(Account a){
        var s=new Sample{Pid=a.Pid,Stamp=a.Stamp,Account=a};
        if(testing)return s;
        try{
            using(var p=Process.GetProcessById(s.Pid)){
                if(p.StartTime.ToUniversalTime().Ticks!=s.Stamp||p.HasExited)return s;
                var age=DateTime.UtcNow.Ticks-s.Stamp;
                if(age>=0)s.Age=TimeSpan.FromTicks(age);
                try{s.Memory=p.WorkingSet64;}catch(Exception ex){if(!expected(ex))throw;}
                s.Work=p.TotalProcessorTime.Ticks;s.Time=Stopwatch.GetTimestamp();
                var prior=data.FirstOrDefault(v=>v.Pid==s.Pid&&v.Stamp==s.Stamp&&v.Work>=0);
                if(prior!=null)s.Cpu=usage(s.Work-prior.Work,s.Time-prior.Time,Environment.ProcessorCount);
            }
        }catch(Exception ex){if(!expected(ex))throw;}
        return s;
    }
    void update(){
        var live=host.accounts.Where(a=>a.Pid>0).GroupBy(a=>a.Pid).Select(g=>g.First()).ToArray();
        var selected=table.SelectedItem as Account;
        data=live.Select(read).ToArray();
        if(!live.SequenceEqual(table.Items.Cast<Account>())){
            table.BeginUpdate();table.Items.Clear();table.Items.AddRange(live);
            if(live.Length>0)table.SelectedIndex=Math.Max(0,Array.IndexOf(live,selected??host.current));
            table.EndUpdate();
        }
        focus.Enabled=table.SelectedIndex>=0;
        arrange.Enabled=live.Length>0;
        Invalidate();table.Invalidate();
    }
    void bring(){
        if(testing)return;
        int i=table.SelectedIndex;if(i<0||i>=data.Length)return;
        var s=data[i];
        try{
            if(host.accounts.Contains(s.Account)&&s.Account.Pid==s.Pid&&s.Account.Stamp==s.Stamp)
            using(var p=Process.GetProcessById(s.Pid)){
                var h=p.MainWindowHandle;uint owner;
                if(p.StartTime.ToUniversalTime().Ticks==s.Stamp&&h!=IntPtr.Zero&&GetWindowThreadProcessId(h,out owner)!=0&&owner==s.Pid){
                    if(IsIconic(h))ShowWindowAsync(h,9);
                    if(SetForegroundWindow(h))return;
                }
            }
        }catch(Exception ex){if(!expected(ex))throw;}
        alert="Window unavailable. Check its link in OrbitDock.";alertEnd=DateTime.UtcNow.AddSeconds(5);Invalidate();
    }
    static string cpu(double pct){return pct<0?"—":pct.ToString("0.0")+"%";}
    static string ram(long bytes){return bytes<0?"—":bytes>=1073741824?(bytes/1073741824.0).ToString("0.00")+" GiB":(bytes/1048576.0).ToString("0")+" MiB";}
    static string clock(TimeSpan? span){
        if(!span.HasValue)return "—";
        TimeSpan t=span.Value;
        return ((int)t.TotalHours).ToString("00")+":"+t.Minutes.ToString("00")+":"+t.Seconds.ToString("00");
    }
    void write(Graphics g,string text,Font font,Color color,Rectangle rect,bool right=false){
        TextRenderer.DrawText(g,text,font,rect,color,TextFormatFlags.PreserveGraphicsTranslateTransform|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|(right?TextFormatFlags.Right:TextFormatFlags.Left));
    }
    void card(Graphics g,int x,string title,string value,Color color){
        rounded(g,host.panel,box(x,79,256,90),px(12));
        write(g,title,small,host.muted,box(x+15,90,227,22));
        write(g,value,hero,color,box(x+14,112,228,42));
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(heading==null)return;
        var g=e.Graphics;
        write(g,"Session dashboard",heading,Color.White,box(22,14,405,44));
        bool completeCpu=data.All(s=>s.Cpu>=0),completeRam=data.All(s=>s.Memory>=0);
        card(g,22,"Linked players",data.Length.ToString(),host.mint);
        card(g,290,"Total CPU",data.Length==0||!completeCpu?"—":cpu(Math.Min(100,data.Sum(s=>s.Cpu))),violet);
        card(g,558,"Memory in use",data.Length==0||!completeRam?"—":ram(data.Sum(s=>s.Memory)),textInk);
        write(g,"Account",small,host.muted,box(35,181,177,26));
        write(g,"Last requested game",small,host.muted,box(235,181,200,26));
        write(g,"CPU",small,host.muted,box(445,181,88,26),true);
        write(g,"Memory",small,host.muted,box(548,181,106,26),true);
        write(g,"Run time",small,host.muted,box(671,181,108,26),true);
        write(g,"CPU is a share of all logical cores. Memory shows each process’s working set. Run time starts when the player opens.",body,host.muted,box(22,491,792,24));
        bool warn=DateTime.UtcNow<alertEnd;
        write(g,warn?alert:"Updates every 1.5 seconds. A dash means a reading is pending or unavailable.",body,warn?amber:host.muted,box(22,514,792,24));
    }
    void draw(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=data.Length)return;
        var s=data[e.Index];var a=s.Account;var g=e.Graphics;
        using(var b=new SolidBrush(host.panel))g.FillRectangle(b,e.Bounds);
        if((e.State&DrawItemState.Selected)!=0){using(var b=new SolidBrush(chosenColor))g.FillRectangle(b,e.Bounds);using(var b=new SolidBrush(host.mint))g.FillRectangle(b,0,e.Bounds.Top,px(3),e.Bounds.Height);}
        var st=g.Save();
        g.TranslateTransform(0,e.Bounds.Y);
        if(host.streamer||!host.drawArt(g,box(13,10,34,34),"u"+a.UserId))host.drawOrbitBadge(g,box(13,10,34,34),host.displayName(a),a.Slot,true,false);
        write(g,host.displayName(a),strong,Color.White,box(55,5,150,23));
        write(g,"PID "+s.Pid,body,host.muted,box(55,26,150,21));
        write(g,host.streamer||String.IsNullOrWhiteSpace(a.LastTitle)?"—":a.LastTitle,body,Color.White,box(213,0,204,54));
        write(g,cpu(s.Cpu),strong,violet,box(423,0,88,54),true);
        write(g,ram(s.Memory),body,Color.White,box(526,0,106,54),true);
        write(g,clock(s.Age),body,Color.White,box(649,0,108,54),true);
        g.Restore(st);
    }
 }
}

