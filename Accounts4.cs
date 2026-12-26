using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Crew {
    readonly HashSet<Account> favorites4=new HashSet<Account>();
    ContextMenuStrip accountMenu4;
    string favoriteFile4 {get{return Path.Combine(root,"account-favorites.tsv");}}

    // Account order already lives in accounts.tsv. Keep slot IDs unchanged when moving rows.
    static HashSet<int> readFavoriteSlots4(string path){
        var result=new HashSet<int>();
        if(File.Exists(path))foreach(var line in File.ReadLines(path).Take(10000)){
            int slot;
            if(int.TryParse(line,out slot)&&slot>=0)result.Add(slot);
        }
        return result;
    }
    void saveFavorites4(){
        try{
            Directory.CreateDirectory(root);
            safeWrite(favoriteFile4,accounts.Where(favorites4.Contains).Select(a=>a.Slot.ToString()));
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Could not save favorites");}
    }
    void forgetFavorite(Account a){
        if(favorites4.Remove(a))saveFavorites4();
    }
    void favorite4(Account a){
        if(a==null||!accounts.Contains(a))return;
        if(!favorites4.Remove(a))favorites4.Add(a);
        accounts.Remove(a);
        accounts.Insert(favorites4.Contains(a)?0:accounts.Count(favorites4.Contains),a);
        saveFavorites4();
        commitOrder4(a);notice4(favorites4.Contains(a)?"Added to favorites":"Removed from favorites");
    }
    void commitOrder4(Account a){
        save();
        showGroup(filterGroup,a.Slot);
        persist();
        roster.Focus();
    }
    static bool reorder4(List<Account> all,Account[] visible,Account a,int to){
        int from=Array.IndexOf(visible,a);
        if(from<0||to<0||to>=visible.Length||from==to)return false;
        // Hidden groups keep their place, even when the visible group has gaps.
        var positions=visible.Select(v=>all.IndexOf(v)).ToArray();
        if(positions.Any(i=>i<0))return false;
        int step=to>from?1:-1;
        for(int i=from;i!=to;i+=step)all[positions[i]]=visible[i+step];
        all[positions[to]]=a;
        return true;
    }
    void move4(Account a,int to){
        if(a==null||to<0||to>=roster.Items.Count)return;
        if(favorites4.Contains(a)!=favorites4.Contains((Account)roster.Items[to])){
            tips.Show("Favorites stay at the top. Change a favorite with Ctrl+D.",roster,4,4,2500);
            return;
        }
        if(reorder4(accounts,roster.Items.Cast<Account>().ToArray(),a,to))commitOrder4(a);
    }
    void initAccounts4(){
        try{
            var ids=readFavoriteSlots4(favoriteFile4);
            foreach(var a in accounts)if(ids.Contains(a.Slot))favorites4.Add(a);
            if(favorites4.Count>0){
                accounts=accounts.OrderByDescending(favorites4.Contains).ToList();
                showGroup(filterGroup,active);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        tips.SetToolTip(roster,"Right-click for options. Drag to reorder. Ctrl+D toggles a favorite.");
        roster.DrawItem+=favoriteBadge4;
        roster.KeyDown+=(s,e)=>{
            if(e.KeyData==Keys.Apps||e.KeyData==(Keys.Shift|Keys.F10))accountOptions();
            else if(e.KeyData==(Keys.Control|Keys.D))favorite4(current);
            else if(e.KeyData==(Keys.Control|Keys.Up))move4(current,roster.SelectedIndex-1);
            else if(e.KeyData==(Keys.Control|Keys.Down))move4(current,roster.SelectedIndex+1);
            else return;
            e.SuppressKeyPress=true;
        };
        Account candidate=null,dragging=null;
        Rectangle start=Rectangle.Empty;
        roster.MouseDown+=(s,e)=>{
            candidate=null;
            int i=roster.IndexFromPoint(e.Location);
            if(i<0)return;
            if(e.Button==MouseButtons.Right){roster.SelectedIndex=i;roster.Focus();return;}
            if(e.Button!=MouseButtons.Left||e.Clicks>1)return;
            candidate=(Account)roster.Items[i];
            var size=SystemInformation.DragSize;
            start=new Rectangle(e.X-size.Width/2,e.Y-size.Height/2,size.Width,size.Height);
        };
        roster.MouseUp+=(s,e)=>{
            candidate=null;
            if(e.Button==MouseButtons.Right&&roster.IndexFromPoint(e.Location)>=0)accountOptions();
        };
        // Only an opaque marker is placed on the drag clipboard. The account stays in memory.
        roster.AllowDrop=true;
        roster.MouseMove+=(s,e)=>{
            if(candidate==null||e.Button!=MouseButtons.Left||start.Contains(e.Location))return;
            dragging=candidate;candidate=null;
            try{roster.DoDragDrop(new DataObject("OrbitDock.LocalMove","move"),DragDropEffects.Move);}
            finally{dragging=null;}
        };
        long scrollAfter=0;
        roster.DragOver+=(s,e)=>{
            if(dragging==null)return;
            var p=roster.PointToClient(new Point(e.X,e.Y));
            if(pollClock.ElapsedMilliseconds>=scrollAfter){
                if(p.Y<px(16)&&roster.TopIndex>0)roster.TopIndex--;
                else if(p.Y>roster.Height-px(16)&&roster.TopIndex+1<roster.Items.Count)roster.TopIndex++;
                scrollAfter=pollClock.ElapsedMilliseconds+160;
            }
            int i=roster.IndexFromPoint(p);
            e.Effect=i>=0&&favorites4.Contains(dragging)==favorites4.Contains((Account)roster.Items[i])?DragDropEffects.Move:DragDropEffects.None;
        };
        roster.DragDrop+=(s,e)=>{
            if(dragging!=null)move4(dragging,roster.IndexFromPoint(roster.PointToClient(new Point(e.X,e.Y))));
        };
    }
    void favoriteBadge4(object sender,DrawItemEventArgs e){
        if(e.Index<0||e.Index>=roster.Items.Count||!favorites4.Contains((Account)roster.Items[e.Index]))return;
        var g=e.Graphics;var state4=g.Save();
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(px(18),e.Bounds.Top+px(18));
        g.ScaleTransform((float)scale,(float)scale);
        using(var fill=new SolidBrush(ink))g.FillEllipse(fill,-9,-9,18,18);
        using(var fill=new SolidBrush(mint))g.FillPolygon(fill,new[]{new Point(0,-7),new Point(2,-2),new Point(7,-2),new Point(3,1),new Point(4,6),new Point(0,3),new Point(-4,6),new Point(-3,1),new Point(-7,-2),new Point(-2,-2)});
        g.Restore(state4);
    }
    void accountOptions(){
        var a=current;
        if(a==null){easyAdd();return;}
        if(accountMenu4==null)accountMenu4=ownedMenu();
        var menu=accountMenu4;
        if(menu.Visible)return;
        while(menu.Items.Count!=0)menu.Items[0].Dispose();
        Action<string,Action> add=(title4,run)=>menuAction(menu,title4,delegate{if(current==a)run();});
        add((favorites4.Contains(a)?"Remove favorite":"Add favorite")+"     Ctrl+D",()=>favorite4(a));
        int i=roster.SelectedIndex;
        if(i>0&&favorites4.Contains(a)==favorites4.Contains((Account)roster.Items[i-1]))
            add("Move up     Ctrl+Up",()=>move4(a,i-1));
        if(i>=0&&i+1<roster.Items.Count&&favorites4.Contains(a)==favorites4.Contains((Account)roster.Items[i+1]))
            add("Move down     Ctrl+Down",()=>move4(a,i+1));
        if(!streamer)add("Edit profile…",delegate{if(modify.Visible)modify.PerformClick();else accountDialog(false);});
        add("Remove profile…",delegate{
            if(remove.Visible)remove.PerformClick();
            else if(MessageBox.Show(this,"Remove the selected profile from OrbitDock? Its Edge sign-in and any open game will remain. Sign out in Edge first on a shared PC.","Remove profile",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)drop();
        });
        var row=i<0?roster.ClientRectangle:roster.GetItemRectangle(i);
        menu.Show(roster,new Point(roster.ClientSize.Width/2,Math.Max(0,Math.Min(row.Bottom,roster.ClientSize.Height))));
    }

    void easyAdd(){
        bool login=false;
        using(var d=dialogBox("Add account",316)){
            note(d,"Name on this PC",20,24,mint);
            var name=textField(d,"",48,26);name.AccessibleName="Local profile name";
            note(d,"Pick a name you’ll recognize. Sign in on Roblox in a separate Edge window. Never enter your password here.",84,48,muted);
            note(d,"Avatar ID or Roblox profile link (optional)",140,24,mint);
            var id=textField(d,"",168,180);id.AccessibleName="Optional avatar ID or public profile link";
            var message=note(d,"The avatar only changes the picture. You can add it later.",208,44,muted);
            Action<bool> submit=signin=>{
                string label4=clean(name.Text,26),user=profileId(id.Text);
                if(label4==""||accounts.Any(a=>String.Equals(a.Name,label4,StringComparison.OrdinalIgnoreCase))){
                    message.Text="Enter a unique profile name.";message.ForeColor=hex("EAB5AD");name.Focus();return;
                }
                if(user==""&&id.Text.Trim()!=""){
                    message.Text="Use a numeric ID or roblox.com/users/…/profile, or leave this blank.";
                    message.ForeColor=hex("EAB5AD");id.Focus();return;
                }
                var added=new Account{Slot=newSlot(),Name=label4,Group=filterGroup,UserId=user};
                accounts.Add(added);rebuild(added.Slot);login=signin;d.Close();
            };
            d.CancelButton=actionButton(d,"Cancel",24,256,96,false,()=>d.Close());
            actionButton(d,"Save only",132,256,116,false,()=>submit(false));
            d.AcceptButton=actionButton(d,"Save and sign in",260,256,216,true,()=>submit(true));
            fit(d,500,316,scale,false);
            #if TEST
            if(testing){name.Text="Sky";capture4(d,"add");return;}
            #endif
            d.ShowDialog(this);
        }
        if(login&&current!=null)sign.PerformClick();
    }

#if TEST
    void testAccounts4(){
        Account a=new Account{Slot=8},b=new Account{Slot=14},c=new Account{Slot=12};
        var all=new List<Account>{a,b,c};
        if(!reorder4(all,new[]{a,c},c,0)||all[0]!=c||all[1]!=b||all[2]!=a||c.Slot!=12||reorder4(all,new[]{c,a},a,-1))
            throw new Exception("Filtered profile reorder failed");
        Directory.CreateDirectory(root);
        var path=Path.Combine(root,"test-favorites.tsv");
        safeWrite(path,new[]{"12","invalid","12","-1"});
        if(!readFavoriteSlots4(path).SetEquals(new[]{12}))throw new Exception("Favorite reload failed");
        Console.WriteLine("Filtered reorder, stable account slots and favorite reload passed");
    }
#endif
}

