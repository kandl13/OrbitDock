using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
partial class Crew {
 FlowLayoutPanel coverPanel;
 void coverView(){
   var entries=library.Items.Cast<Entry>().ToArray();
   if(entries.Length==0){tips.Show(((CrewList)library).Empty,coversButton,0,0,2500);return;}
   int h=entries.Length<=4?360:564;
   using(var d=dialogBox("OrbitDock   /   Covers",h)){
      d.ClientSize=new Size(752,h);
      var head=note(d,"Choose a game",16,32,mint);
      var flow=new FlowLayoutPanel{Bounds=new Rectangle(20,58,716,h-146),AutoScroll=true,BackColor=ink};
      d.Controls.Add(flow);coverPanel=flow;
      int page=Math.Max(0,library.SelectedIndex)/8;
      var prev=actionButton(d,"Previous",24,h-64,128,false,delegate{});
      var next=actionButton(d,"Next",164,h-64,128,false,delegate{});
      d.CancelButton=actionButton(d,"Cancel",592,h-64,132,false,()=>d.Close());
      fit(d,752,h,scale,false);
      Action render=delegate{
         flow.SuspendLayout();
         while(flow.Controls.Count>0)flow.Controls[0].Dispose();
         head.Text="Choose a game     /     "+(page+1)+" of "+((entries.Length+7)/8);
         prev.Visible=next.Visible=entries.Length>8;prev.Enabled=page>0;next.Enabled=page*8+8<entries.Length;
         foreach(var entry in entries.Skip(page*8).Take(8)){
            var item=entry;
            var b=new Button{AccessibleName=displayGame(item),Size=new Size(px(164),px(196)),Margin=new Padding(px(4)),BackColor=panel,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
            b.FlatAppearance.BorderColor=chosen==item?mint:edgeLine;
            b.Paint+=(o,e)=>{
               var g=e.Graphics;
               bool locked=invite(item.Url);
               var r=new Rectangle(px(12),px(10),px(140),px(140));
               if(locked||!drawArt(g,r,"g"+place(item.Url)))drawOrbitBadge(g,r,item.Title,item.ColorId,false,locked);
               TextRenderer.DrawText(g,displayGame(item),players.Font,new Rectangle(px(8),px(152),px(148),px(40)),textInk,TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
               if(b.Focused)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(b.ClientRectangle,-4,-4),mint,panel);
            };
            b.Click+=delegate{library.SelectedItem=item;queueSelectionSave();d.Close();};
            flow.Controls.Add(b);
         }
         flow.ResumeLayout();
      };
      prev.Click+=delegate{page--;render();};next.Click+=delegate{page++;render();};
      try{
         render();
         #if TEST
         if(testing){capture4(d,"covers");return;}
         #endif
         d.ShowDialog(this);
      }finally{coverPanel=null;}
   }
 }
}
