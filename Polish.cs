using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class Crew {
 // Controls outlive each individual menu opening. Selected items stay legible
 // even with high-contrast Windows settings or after a theme change.
 sealed class DockRenderer : ToolStripProfessionalRenderer{
     public DockRenderer(){RoundedEdges=false;}
     protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(tile);}
     protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
        using(var p=new Pen(Color.FromArgb(75,80,115)))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
     }
     protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
        if(e.Item.Selected)rounded(e.Graphics,chosenColor,new Rectangle(1,1,e.Item.Width-2,e.Item.Height-2),6);
     }
     protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        e.TextColor=e.Item.Selected?Color.FromArgb(204,196,255):Color.White;
        base.OnRenderItemText(e);
     }
 }
 void styleMenu(ContextMenuStrip menu){
    menu.Renderer=new DockRenderer();menu.BackColor=tile;menu.ForeColor=Color.White;
    menu.ShowImageMargin=false;menu.ShowCheckMargin=false;
    menu.Font=players.Font;menu.Padding=new Padding(px(6));
    menu.ItemAdded+=(o,e)=>{e.Item.Padding=new Padding(px(10),px(9),px(10),px(9));};
 }
 Timer deferredSave=new Timer{Interval=450};
 void queueSelectionSave(){
    if(testing||damaged)return;
    deferredSave.Stop();deferredSave.Start();
 }
 void flushSelection(){
    if(!deferredSave.Enabled)return;
    deferredSave.Stop();persist();
 }
 Dictionary<string,Entry[]> byGame=new Dictionary<string,Entry[]>();
 Dictionary<string,Entry> byKey=new Dictionary<string,Entry>();
 static readonly Entry[] none=new Entry[0];
 void refreshIndex(){
    byKey.Clear();
    int index=0;foreach(var entry in catalog){entry.ColorId=index++;byKey[entry.Key]=entry;}
    byGame=catalog.Where(e=>invite(e.Url)&&publicGame(e)!=null)
        .GroupBy(e=>publicGame(e)).ToDictionary(g=>g.Key,g=>g.ToArray());
 }
 Entry[] forGame(Entry e){
    if(e==null)return none;
    if(invite(e.Url))return new[]{e};
    Entry[] list;return byGame.TryGetValue(e.Url,out list)?list:none;
 }
 static string stored(Entry e){
    if(!invite(e.Url))return e.Url;
    if(e.Sealed==null)e.Sealed=encode(e.Url);
    return e.Sealed;
 }
 void setupShortcuts(){
    deferredSave.Tick+=delegate{flushSelection();};
    FormClosing+=delegate{flushSelection();};
    FormClosed+=delegate{deferredSave.Dispose();disposeBadges();};
    KeyDown+=handleKeys4;
    tips.SetToolTip(shareButton,"Import or export public game links");
 }
}
