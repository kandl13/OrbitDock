using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Crew {
    // Split at rounded boundaries, including the unused remainder pixels.
    internal static Rectangle[] layoutRects(Rectangle area,int count,int mode){
        if(count<=0||area.Width<1||area.Height<1)return new Rectangle[0];
        int columns=mode==1?count:mode==2?1:(int)Math.Ceiling(Math.Sqrt(count));
        int rows=(count+columns-1)/columns;
        if(mode==0&&area.Height>area.Width){int t=rows;rows=columns;columns=t;}
        var result=new Rectangle[count];
        int gap=Math.Min(8,Math.Min(area.Width/columns,area.Height/rows)/24);
        for(int i=0;i<count;i++){
            int r=i/columns,c=i%columns;
            int across=Math.Min(columns,count-r*columns);
            int x=area.Left+(area.Width-gap)*c/across+gap;
            int y=area.Top+(area.Height-gap)*r/rows+gap;
            int right=area.Left+(area.Width-gap)*(c+1)/across;
            int bottom=area.Top+(area.Height-gap)*(r+1)/rows;
            result[i]=Rectangle.FromLTRB(x,y,right,bottom);
        }
        return result;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct DockRect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)]
    struct DockPlacement {
        public int Length,Flags,Show;
        public Point Min,Max;
        public DockRect Normal;
    }
    [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr h,ref DockPlacement placement);
    [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr h,ref DockPlacement placement);
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out DockRect rect);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int LayoutWindowStyle(IntPtr h,int index);
    class DockTarget {
        public int Slot;
        public int Pid;
        public long Stamp;
        public IntPtr Handle;
        public string Name;
        public DockPlacement Placement;
    }
    List<DockTarget> layoutUndo=new List<DockTarget>();
    static bool readDockTarget(DockTarget target,bool first){
        try{
            using(var p=Process.GetProcessById(target.Pid)){
                if(p.StartTime.ToUniversalTime().Ticks!=target.Stamp||p.HasExited)return false;
                if(!new[]{"RobloxPlayerBeta","RobloxPlayer","Roblox"}.Contains(p.ProcessName,StringComparer.OrdinalIgnoreCase))return false;
                IntPtr h=p.MainWindowHandle;
                uint pid;
                if(h==IntPtr.Zero||(!first&&h!=target.Handle)||!IsWindowVisible(h)||
                    GetWindowThreadProcessId(h,out pid)==0||pid!=target.Pid||
                    p.MainWindowTitle.IndexOf("Roblox",StringComparison.OrdinalIgnoreCase)<0)return false;
                DockRect bounds;
                if(!GetWindowRect(h,out bounds))return false;
                var screen=Screen.FromHandle(h).Bounds;
                bool covers=bounds.L<=screen.Left&&bounds.T<=screen.Top&&bounds.R>=screen.Right&&bounds.B>=screen.Bottom;
                if(!IsIconic(h)&&covers&&(!IsZoomed(h)||(LayoutWindowStyle(h,-16)&0x00C00000)==0))return false;
                if(first){
                    target.Handle=h;
                    target.Placement.Length=Marshal.SizeOf(typeof(DockPlacement));
                    if(!GetWindowPlacement(h,ref target.Placement))return false;
                }
                return true;
            }
        }catch(Exception){return false;}
    }
    List<DockTarget> layoutCandidates(){
        var result=new List<DockTarget>();
        if(testing)return result;
        foreach(var a in accounts.Where(a=>a.Pid>0)){
            var t=new DockTarget{Slot=a.Slot,Pid=a.Pid,Stamp=a.Stamp,Name=displayName(a)};
            if(readDockTarget(t,true)&&!result.Any(s=>s.Handle==t.Handle))result.Add(t);
        }
        return result;
    }
    static bool sameDockTargets(List<DockTarget> a,List<DockTarget> b){
        return a.Count==b.Count&&a.Zip(b,(x,y)=>x.Slot==y.Slot&&x.Pid==y.Pid&&x.Handle==y.Handle&&x.Stamp==y.Stamp).All(v=>v);
    }
    sealed class LayoutPreset4 {
        public string Name,Monitor;
        public int Mode;
        public int[] Slots;
        public override string ToString(){return Name;}
        public string Line(){return Name+"\t"+Monitor+"\t"+Mode+"\t"+String.Join(",",Slots);}
        public static LayoutPreset4 FromLine(string line){
            var f=line.Split('\t');int mode;
            if(f.Length!=4||clean(f[0],30)!=f[0]||f[0].Length==0||String.IsNullOrWhiteSpace(f[1])||
                !int.TryParse(f[2],out mode)||mode<0||mode>2)return null;
            var ids=new List<int>();
            if(f[3]!="")foreach(string s in f[3].Split(',')){
                int id;
                if(!int.TryParse(s,out id)||id<0||ids.Contains(id))return null;
                ids.Add(id);
            }
            return new LayoutPreset4{Name=f[0],Monitor=f[1],Mode=mode,Slots=ids.ToArray()};
        }
        public List<DockTarget> Order(List<DockTarget> targets){
            return targets.OrderBy(t=>{int i=Array.IndexOf(Slots,t.Slot);return i<0?int.MaxValue:i;}).ToList();
        }
    }
    string layoutPresetFile{get{return Path.Combine(root,"layouts4.tsv");}}
    List<LayoutPreset4> loadLayouts4(){
        if(!File.Exists(layoutPresetFile))return new List<LayoutPreset4>();
        return File.ReadLines(layoutPresetFile).Take(100).Select(LayoutPreset4.FromLine).Where(p=>p!=null).ToList();
    }
    bool saveLayouts4(Form owner,List<LayoutPreset4> saved){
        try{
            Directory.CreateDirectory(root);
            safeWrite(layoutPresetFile,saved.Select(p=>p.Line()));return true;
        }catch(Exception ex){MessageBox.Show(owner,ex.Message,"Could not save layouts");return false;}
    }
#if TEST
    void testLayouts4(){
        var preset=new LayoutPreset4{Name="Desk",Monitor="Display 2",Mode=2,Slots=new[]{5,9,2}};
        var restored=LayoutPreset4.FromLine(preset.Line());
        if(restored==null||restored.Line()!=preset.Line()||LayoutPreset4.FromLine("oops\tDisplay\t3\t2")!=null)throw new Exception("Layout preset");
        var reordered=restored.Order(new List<DockTarget>{new DockTarget{Slot=1},new DockTarget{Slot=2},new DockTarget{Slot=5}});
        if(!reordered.Select(t=>t.Slot).SequenceEqual(new[]{5,2,1}))throw new Exception("Layout order");
        var area=new Rectangle(-1920,0,1920,1040);
        if(layoutRects(area,3,restored.Mode).Any(r=>!area.Contains(r)))throw new Exception("Monitor bounds");
    }
#endif
    void showLayouts(){
        using(var d=new Form{Text="OrbitDock   /   Window layouts",BackColor=ink,ForeColor=Color.White,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,AutoScaleMode=AutoScaleMode.None,ClientSize=new Size(580,528),MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,Icon=Icon}){
            Func<string,int,int,int,int,Color,Label> caption=(text,x,y,w,h,color)=>{
                var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,Font=new Font("Segoe UI",10)};
                d.Controls.Add(l);return l;
            };
            Func<string,int,int,int,Button> action=(text,x,y,w)=>{
                var b=new ClearButton{Text=text,Bounds=new Rectangle(x,y,w,40),BackColor=shade,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand};
                d.Controls.Add(b);return b;
            };
            caption("Arrange windows",24,15,330,38,Color.White).Font=new Font("Segoe UI",17,FontStyle.Bold);
            var summary=caption("",365,18,191,32,mint);summary.TextAlign=ContentAlignment.MiddleRight;
            var screens=Screen.AllScreens;
            var monitors=new ComboBox{Bounds=new Rectangle(24,66,532,32),DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,Font=new Font("Segoe UI",11)};
            d.Controls.Add(monitors);
            foreach(var s in screens)monitors.Items.Add("Display "+(monitors.Items.Count+1).ToString()+"   •   "+s.WorkingArea.Width+" × "+s.WorkingArea.Height+(s.Primary?"   •   Primary":""));
            monitors.SelectedIndex=Math.Max(0,Array.FindIndex(screens,s=>s.DeviceName==Screen.FromControl(this).DeviceName));
            int mode=0;
            Button[] modes={action("Grid",24,110,172),action("Columns",204,110,172),action("Rows",384,110,172)};
            var presets=new ComboBox{Bounds=new Rectangle(24,168,300,32),DropDownStyle=ComboBoxStyle.DropDown,MaxLength=30,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,Font=new Font("Segoe UI",10),AccessibleName="Choose or name a layout"};
            d.Controls.Add(presets);
            var savePreset=action("Save as",332,160,108);
            var deletePreset=action("Delete",448,160,108);
            var preview=new Panel{Bounds=new Rectangle(24,212,532,178),BackColor=panel};
            d.Controls.Add(preview);
            var note=caption("",24,396,532,58,muted);
            var undo=action("Undo last",24,466,140);
            var refreshList=action("Refresh",174,466,110);
            var apply=action("Apply layout",362,466,194);apply.BackColor=mint;apply.ForeColor=ink;
            List<LayoutPreset4> stored;
            try{stored=loadLayouts4();}
            catch(Exception ex){stored=new List<LayoutPreset4>();presets.Enabled=savePreset.Enabled=deletePreset.Enabled=false;MessageBox.Show(d,ex.Message,"Could not load layouts");}
            presets.Items.AddRange(stored.ToArray());
            LayoutPreset4 selected=null;
            Func<List<DockTarget>> candidates=()=>selected==null?layoutCandidates():selected.Order(layoutCandidates());
            var list=candidates();
            Rectangle area=Rectangle.Empty;
            Rectangle[] rects=new Rectangle[0];
            Action update=delegate{
                bool missing=monitors.SelectedIndex<0;
                area=missing?Rectangle.Empty:screens[monitors.SelectedIndex].WorkingArea;
                rects=layoutRects(area,list.Count,mode);
                for(int i=0;i<3;i++){modes[i].BackColor=i==mode?accent:shade;modes[i].ForeColor=i==mode?ink:Color.White;}
                bool small=rects.Any(r=>r.Width<320||r.Height<200);
                apply.Enabled=!missing&&list.Count>0&&!small;
                savePreset.Enabled=presets.Enabled&&!missing;
                deletePreset.Enabled=presets.SelectedIndex>=0;
                undo.Enabled=layoutUndo.Count>0;
                summary.Text=list.Count+" linked "+(list.Count==1?"window":"windows");
                note.Text=list.Count==0?"Link a windowed Roblox player, then refresh. Fullscreen windows may be skipped.":small?"These tiles are too small. Try another layout or a larger display.":"Only the windows shown will move. Minimized players will reopen. Undo restores the last arrangement.";
                if(missing)note.Text="The saved monitor is unavailable. Choose another display to preview this layout.";
                preview.Invalidate();
            };
            preview.Paint+=(sender,e)=>{
                if(list.Count==0||area.IsEmpty){
                    TextRenderer.DrawText(e.Graphics,area.IsEmpty?"Choose a display":"No linked windows available",preview.Font,preview.ClientRectangle,muted,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);return;
                }
                double k=Math.Min((preview.Width-22.0)/area.Width,(preview.Height-22.0)/area.Height);
                int x0=(preview.Width-(int)(area.Width*k))/2,y0=(preview.Height-(int)(area.Height*k))/2;
                for(int i=0;i<rects.Length;i++){
                    var r=rects[i];
                    var box=new Rectangle(x0+(int)((r.X-area.X)*k)+1,y0+(int)((r.Y-area.Y)*k)+1,(int)(r.Width*k)-2,(int)(r.Height*k)-2);
                    if(box.Width<3||box.Height<3)continue;
                    rounded(e.Graphics,i%2==0?chosenColor:Color.FromArgb(32,65,68),box,Math.Min(6,Math.Min(box.Width,box.Height)/2));
                    TextRenderer.DrawText(e.Graphics,list[i].Name,preview.Font,box,i%2==0?accent:mint,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                }
            };
            for(int j=0;j<3;j++){int index=j;modes[j].Click+=delegate{mode=index;update();};}
            d.Shown+=delegate{SendMessage(presets.Handle,0x1703,IntPtr.Zero,"Choose or name a layout");};
            presets.SelectionChangeCommitted+=delegate{
                selected=presets.SelectedItem as LayoutPreset4;
                if(selected==null)return;
                mode=selected.Mode;list=candidates();
                monitors.SelectedIndex=Array.FindIndex(screens,s=>s.DeviceName==selected.Monitor);
                update();
            };
            presets.TextChanged+=delegate{deletePreset.Enabled=presets.SelectedIndex>=0;};
            savePreset.Click+=delegate{
                string name=clean(presets.Text,30);
                if(name==""){note.Text="Type a name in the layout box first.";presets.Focus();return;}
                if(monitors.SelectedIndex<0)return;
                var old=stored.FirstOrDefault(p=>String.Equals(name,p.Name,StringComparison.OrdinalIgnoreCase));
                if(old!=null&&MessageBox.Show(d,"Replace the saved layout “"+old.Name+"”?","Save layout",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                if(old==null&&stored.Count>=100){note.Text="Delete a layout before adding another. The limit is 100.";return;}
                var preset=new LayoutPreset4{Name=name,Monitor=screens[monitors.SelectedIndex].DeviceName,Mode=mode,Slots=list.Select(t=>t.Slot).ToArray()};
                var next=stored.Where(item=>item!=old).Concat(new[]{preset}).ToList();
                if(!saveLayouts4(d,next))return;
                stored=next;selected=preset;
                presets.Items.Clear();presets.Items.AddRange(stored.ToArray());presets.SelectedItem=preset;
                update();note.Text="Layout saved. Select a preset to preview it before applying.";
            };
            deletePreset.Click+=delegate{
                var target=presets.SelectedItem as LayoutPreset4;
                if(target==null||MessageBox.Show(d,"Delete the layout “"+target.Name+"”?","Delete layout",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                var next=stored.Where(item=>item!=target).ToList();
                if(!saveLayouts4(d,next))return;
                stored=next;presets.Items.Remove(target);presets.SelectedIndex=-1;presets.Text="";
                selected=null;list=candidates();update();
            };
            monitors.SelectedIndexChanged+=delegate{update();};
            refreshList.Click+=delegate{list=candidates();update();};
            apply.Click+=delegate{
                if(testing)return;
                var currentTargets=candidates();
                if(!sameDockTargets(list,currentTargets)){list=currentTargets;update();note.Text="The window list changed. Review the preview and apply again.";return;}
                if(!Screen.AllScreens.Any(s=>s.DeviceName==screens[monitors.SelectedIndex].DeviceName&&s.WorkingArea==area)){note.Text="Your displays changed. Reopen Window layouts to update the list.";return;}
                var saved=new List<DockTarget>();int moved=0;
                for(int i=0;i<currentTargets.Count;i++){
                    var t=currentTargets[i];var r=rects[i];
                    if(!readDockTarget(t,false))continue;
                    if(IsZoomed(t.Handle)||IsIconic(t.Handle)){
                        var normal=t.Placement;normal.Show=1;normal.Flags=0;
                        if(!SetWindowPlacement(t.Handle,ref normal))continue;
                    }
                    saved.Add(t);
                    if(SetWindowPos(t.Handle,IntPtr.Zero,r.X,r.Y,r.Width,r.Height,0x0014))moved++;
                }
                if(saved.Count!=0)layoutUndo=saved;
                update();note.Text="Applied to "+moved+" of "+list.Count+" windows. Roblox may enforce a minimum window size.";
            };
            undo.Click+=delegate{
                if(testing)return;
                int count=layoutUndo.Count;
                var remaining=new List<DockTarget>();
                foreach(var t in layoutUndo){
                    if(!accounts.Any(a=>a.Pid==t.Pid&&a.Stamp==t.Stamp)||!readDockTarget(t,false)||!SetWindowPlacement(t.Handle,ref t.Placement))remaining.Add(t);
                }
                layoutUndo=remaining;list=candidates();update();
                note.Text="Restored "+(count-remaining.Count)+" of "+count+" windows. Closed, unlinked or fullscreen players are skipped.";
            };
            d.KeyPreview=true;d.KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.Escape)d.Close();};
            update();fit(d,580,528,scale,false);d.ShowDialog(this);
        }
    }
}

