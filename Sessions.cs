using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

partial class Crew {
    SessionPalette palette;
    void showSessions(){
        if(palette==null || palette.IsDisposed){
            palette=new SessionPalette(this);palette.Show();
        }else{
            palette.WindowState=FormWindowState.Normal;palette.Activate();
        }
        palette.searchNow();
    }

    Account[] filteredWindows(string search){
        var term=search.Trim();
        return accounts.Where(a=>a.Pid!=0 && (displayName(a).IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0 ||
            (!streamer && (a.Group??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0))).ToArray();
    }

    sealed class SessionPalette:Form {
        readonly Crew host;
        readonly Timer timer=new Timer{Interval=700};
        readonly CrewList rows=new CrewList();
        readonly Label header=new Label();
        readonly Label status=new Label();
        readonly TextBox search=new TextBox();
        readonly CheckBox pin=new CheckBox();
        readonly Button compact=new Button();
        readonly Font small,strong;
        readonly double ratio;
        string signature;
        bool dense;
        int foreground;
        DateTime errorUntil;
        int p(int value){return (int)Math.Round(value*ratio);}
        Rectangle box(int x,int y,int w,int h){return new Rectangle(p(x),p(y),p(w),p(h));}
        sealed class Target {
            public Account profile;
            public string title;
            public long stamp;
            public int pid;
            public override string ToString(){return title;}
        }

        public SessionPalette(Crew parent){
            host=parent;
            Text="OrbitDock   /   Switcher";Icon=host.Icon;
            BackColor=host.ink;AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
            StartPosition=FormStartPosition.Manual;KeyPreview=true;DoubleBuffered=true;
            var screen=Screen.FromControl(host).WorkingArea;
            ratio=Math.Min(host.scale,Math.Min((screen.Height-56.0)/404,(screen.Width-16.0)/344));
            small=new Font("Segoe UI",p(13),GraphicsUnit.Pixel);
            strong=new Font("Segoe UI Semibold",p(14),GraphicsUnit.Pixel);
            header.Bounds=box(12,8,132,32);
            header.ForeColor=textInk;header.TextAlign=ContentAlignment.MiddleLeft;header.Font=strong;
            pin.Bounds=box(248,8,84,32);
            pin.Text="On top";pin.TextAlign=ContentAlignment.MiddleCenter;
            pin.AccessibleName="Keep switcher on top";pin.Appearance=Appearance.Button;
            pin.FlatAppearance.CheckedBackColor=host.mint;
            pin.CheckedChanged+=delegate{
                TopMost=pin.Checked;pin.ForeColor=pin.Checked?host.ink:host.mint;
                pin.FlatAppearance.MouseOverBackColor=pin.Checked?host.mint:chosenColor;
            };
            compact.Bounds=box(148,8,92,32);
            compact.Click+=delegate{dense=!dense;arrangePalette();};
            foreach(ButtonBase button in new ButtonBase[]{pin,compact}){
                button.Font=small;button.ForeColor=host.mint;button.BackColor=shade;
                button.Cursor=Cursors.Hand;button.FlatStyle=FlatStyle.Flat;
                button.FlatAppearance.BorderSize=0;button.FlatAppearance.MouseOverBackColor=chosenColor;
            }
            var field=new Panel{BackColor=shade,Bounds=box(12,48,320,32)};
            search.AccessibleName="Search linked profiles or groups";
            search.Bounds=box(8,6,304,20);search.BackColor=shade;search.ForeColor=textInk;
            search.BorderStyle=BorderStyle.None;search.Font=strong;
            search.TextChanged+=delegate{signature=null;errorUntil=DateTime.MinValue;refreshTargets();};
            field.Controls.Add(search);
            rows.BackColor=host.panel;rows.ForeColor=textInk;rows.Font=strong;
            rows.BorderStyle=BorderStyle.None;rows.IntegralHeight=false;
            rows.DrawMode=DrawMode.OwnerDrawFixed;
            rows.AccessibleName="Linked Roblox windows";
            rows.DrawItem+=draw;
            rows.MouseClick+=delegate(object sender,MouseEventArgs e){
                if(e.Button==MouseButtons.Left)bring(rows.IndexFromPoint(e.Location));
            };
            status.TextAlign=ContentAlignment.MiddleCenter;status.Font=small;status.ForeColor=host.muted;
            Controls.AddRange(new Control[]{field,rows,header,pin,compact,status});
            arrangePalette();
            int x=host.Right+p(12);
            if(x+Width>screen.Right)x=Math.Min(screen.Right-Width,host.Right-Width-p(12));
            Location=new Point(Math.Max(x,screen.Left),Math.Max(screen.Top,Math.Min(screen.Bottom-Height,host.Top+p(28))));
            Shown+=delegate{
                SendMessage(search.Handle,0x1501,new IntPtr(1),"Search profile or group");
                searchNow();
            };
            KeyDown+=handleKeys;
            host.FormClosed+=hostClosed;
            timer.Tick+=delegate{if(WindowState!=FormWindowState.Minimized)refreshTargets();};
            refreshTargets();timer.Start();
        }
        void arrangePalette(){
            ClientSize=new Size(p(344),p(dense?244:404));
            rows.ItemHeight=p(dense?32:56);
            rows.Bounds=new Rectangle(p(12),p(88),p(320),rows.ItemHeight*(dense?4:5));
            status.Bounds=box(12,dense?216:368,320,dense?28:36);
            rows.Invalidate();
            var screen=Screen.FromControl(this).WorkingArea;
            Top=Math.Max(screen.Top,Math.Min(Top,screen.Bottom-Height));
            compact.Text=dense?"Expand":"Compact";
        }
        public void searchNow(){
            refreshTargets();search.Focus();search.SelectAll();
        }
        void handleKeys(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.F && e.Control)searchNow();
            else if(e.KeyCode==Keys.Escape)Close();
            else if(e.KeyCode==Keys.Enter&&(rows.Focused||search.Focused))bring(rows.SelectedIndex);
            else if(search.Focused&&(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)){
                if(rows.Items.Count>0)rows.SelectedIndex=Math.Min(rows.Items.Count-1,Math.Max(0,rows.SelectedIndex+(e.KeyCode==Keys.Up?-1:1)));
            }else if(e.Alt&&e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D9)bring(e.KeyCode-Keys.D1);
            else if(rows.Focused && e.Modifiers==Keys.None&&e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D9)bring(e.KeyCode-Keys.D1);
            else return;
            e.SuppressKeyPress=true;
        }
        void hostClosed(object sender,FormClosedEventArgs e){Close();}
        protected override void Dispose(bool disposing){
            if(disposing){
                host.FormClosed-=hostClosed;timer.Dispose();small.Dispose();strong.Dispose();
            }
            base.Dispose(disposing);
        }

        void refreshTargets(){
            var live=host.filteredWindows(search.Text);
            uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);foreground=(int)pid;
            var next=String.Join("|",live.Select(a=>a.Slot+" "+a.Pid+" "+a.Stamp+" "+host.displayName(a)+" "+a.Auto+" "+(foreground==a.Pid)));
            if(next==signature&&errorUntil==DateTime.MinValue)return;
            if(next!=signature){
                var old=rows.SelectedItem as Target;
                signature=next;
                rows.BeginUpdate();
                rows.Items.Clear();
                foreach(var a in live)rows.Items.Add(new Target{title=host.displayName(a),profile=a,stamp=a.Stamp,pid=a.Pid});
                if(live.Length>0)rows.SelectedIndex=old==null?0:Math.Max(0,Array.IndexOf(live,old.profile));
                rows.Empty=search.Text.Trim().Length>0?"No matching windows":"No linked windows yet\r\nChoose Link on a profile to add a window";
                rows.EndUpdate();
                header.Text="Windows   "+live.Length;
                rows.Invalidate();
            }
            if(DateTime.UtcNow<errorUntil)return;
            errorUntil=DateTime.MinValue;
            status.Text=live.Length==0?"Esc returns to OrbitDock":"↑ ↓  Select     Enter  Focus     Alt + 1–9  Switch";
        }

        void draw(object sender,DrawItemEventArgs e){
            if(e.Index<0||e.Index>=rows.Items.Count)return;
            var target=(Target)rows.Items[e.Index];
            var a=target.profile;
            bool current=e.Index==rows.SelectedIndex;
            using(var b=new SolidBrush(current?chosenColor:host.panel))e.Graphics.FillRectangle(b,e.Bounds);
            if(current)using(var b=new SolidBrush(host.mint))e.Graphics.FillRectangle(b,0,e.Bounds.Top,p(3),e.Bounds.Height);
            var fmt=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis;
            var mid=e.Bounds.Top+e.Bounds.Height/2;
            TextRenderer.DrawText(e.Graphics,e.Index<9?(e.Index+1).ToString():"",small,new Rectangle(p(8),mid-p(12),p(24),p(24)),host.muted,fmt|TextFormatFlags.HorizontalCenter);
            var area=new Rectangle(p(36),mid-p(dense?12:22),e.Bounds.Width-p(48),p(24));
            TextRenderer.DrawText(e.Graphics,target.title,strong,area,textInk,fmt);
            if(!dense){
                area.Y=mid;area.Height=p(20);
                TextRenderer.DrawText(e.Graphics,a.Pid==foreground?"In front":a.Auto?"Auto-linked":"Linked",small,area,host.muted,fmt);
            }
            if(current&&rows.Focused)e.DrawFocusRectangle();
        }

        void bring(int index){
            if(index<0||index>=rows.Items.Count)return;
            var target=(Target)rows.Items[index];
            var a=target.profile;
            if(a.Pid==0||a.Pid!=target.pid||a.Stamp!=target.stamp||!host.accounts.Contains(a)){refreshTargets();return;}
            bool ok=false;
            try{
                using(var process=Process.GetProcessById(a.Pid)){
                    uint owner;
                    var window=process.MainWindowHandle;
                    if(window!=IntPtr.Zero&&process.StartTime.ToUniversalTime().Ticks==a.Stamp&&
                        GetWindowThreadProcessId(window,out owner)!=0&&owner==a.Pid){
                        if(IsIconic(window))ShowWindowAsync(window,9);
                        ok=SetForegroundWindow(window);
                    }
                }
            }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            if(!ok){
                status.Text="Couldn’t focus this window. Check its link.";
                errorUntil=DateTime.UtcNow.AddSeconds(4);
            }
            refreshTargets();
        }
    }
}

