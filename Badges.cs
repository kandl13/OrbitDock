using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;
partial class Crew {
 // UI direction informed by Unslop by Damir Sokolovsky (@heydamir), CC BY 4.0.
 static Color textInk=Color.FromArgb(237,239,238),edgeLine=Color.FromArgb(52,55,57),faint=Color.FromArgb(156,162,164);
 static Color foot=Color.FromArgb(27,29,31);
 static Color hex(string s){return ColorTranslator.FromHtml("#"+s);}
 static void mark(Graphics g,Rectangle r,Color c){
   var saved=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/48f,r.Height/48f);
   g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(24,24);g.RotateTransform(-28);
   using(var b=new SolidBrush(c))using(var p=new Pen(c,2.7f)){
    g.DrawEllipse(p,-23,-6,46,12);g.FillEllipse(b,-15,-15,30,30);
    var clip=g.Save();using(var path=new GraphicsPath()){
      path.AddEllipse(-15,-15,30,30);g.SetClip(path,CombineMode.Intersect);
      using(var gap=new Pen(Color.FromArgb(19,21,22),3))g.DrawArc(gap,-23,-5,46,12,0,180);
    }g.Restore(clip);
    g.FillEllipse(b,14,-13,5,5);
   }g.Restore(saved);
 }
 readonly Dictionary<string,Bitmap> orbitBadgeCache=new Dictionary<string,Bitmap>();
 void disposeBadges(){foreach(var b in orbitBadgeCache.Values)b.Dispose();orbitBadgeCache.Clear();}
 static readonly string[][] swatches={
   new[]{"F6C197","FFEAB1","BD705D","744952","273641"},
   new[]{"98CAD6","FFF1D0","588CA4","346378","1B3848"},
   new[]{"B2C9A5","FFF4CF","78957B","42685C","223F38"},
   new[]{"B8BBD0","FAE7CB","878AAC","5A6181","353854"}
 };
 static Bitmap cover(int size,int n,bool locked){
   var b=new Bitmap(size,size);var s=swatches[n%4].Select(hex).ToArray();
   using(var g=Graphics.FromImage(b)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(size/48f,size/48f);
    rounded(g,s[0],new Rectangle(0,0,48,48),8);
    using(var path=new GraphicsPath()){
      path.AddArc(0,0,16,16,180,90);path.AddArc(32,0,16,16,270,90);
      path.AddArc(32,32,16,16,0,90);path.AddArc(0,32,16,16,90,90);path.CloseFigure();g.SetClip(path);
      using(var sun=new SolidBrush(s[1]))g.FillEllipse(sun,n%2==0?24:8,6,15,15);
      using(var bg=new SolidBrush(s[2]))g.FillPolygon(bg,new[]{new Point(-2,25),new Point(12,12),new Point(23,23),new Point(34,18),new Point(50,28),new Point(50,50),new Point(-2,50)});
      using(var mid=new SolidBrush(s[3]))g.FillPolygon(mid,new[]{new Point(-2,20),new Point(12,25),new Point(20,32),new Point(34,27),new Point(49,14),new Point(49,50),new Point(-2,50)});
      using(var front=new SolidBrush(s[4])){
       g.FillPolygon(front,new[]{new Point(-2,27),new Point(13,33),new Point(24,40),new Point(39,36),new Point(51,26),new Point(51,51),new Point(-2,51)});
       if(n%2==1)foreach(int x in new[]{4,9,14,39,44})g.FillPolygon(front,new[]{new Point(x,19+x%8),new Point(x-4,39),new Point(x+4,39)});
       if(locked){
        g.FillEllipse(front,20,20,32,32);using(var pen=new Pen(Color.White,2)){g.DrawArc(pen,31,27,8,10,180,180);g.DrawLine(pen,31,32,31,35);g.DrawLine(pen,39,32,39,35);}
        rounded(g,Color.White,new Rectangle(28,33,14,10),2);
       }
      }
    }
   }return b;
 }
 void drawOrbitBadge(Graphics g,Rectangle badge,string title,int number,bool account,bool isPrivate){
   if(account){
     g.SmoothingMode=SmoothingMode.AntiAlias;
     using(var brush=new SolidBrush(Color.FromArgb(56,61,63)))g.FillEllipse(brush,badge);
     string letters=String.Concat((title??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Take(2).Select(s=>System.Globalization.StringInfo.GetNextTextElement(s))).ToUpperInvariant();
     TextRenderer.DrawText(g,letters,roster.Font,badge,textInk,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
     return;
   }
   int n=isPrivate?3:number%3;string key=badge.Width+"-"+n;Bitmap image;
   if(!orbitBadgeCache.TryGetValue(key,out image)){if(orbitBadgeCache.Count>32)disposeBadges();orbitBadgeCache[key]=image=cover(badge.Width,n,isPrivate);}
   g.DrawImageUnscaled(image,badge.Location);
 }
 void paintShell(Graphics g){
    using(var p=new Pen(light?hex("C5CDCA"):edgeLine)){
      g.DrawLine(p,0,px(72),ClientSize.Width,px(72));
      g.DrawLine(p,px(376),px(96),px(376),footerY-px(24));
      using(var b=new SolidBrush(footerBg))g.FillRectangle(b,0,footerY,ClientSize.Width,ClientSize.Height-footerY);
      g.DrawLine(p,0,footerY,ClientSize.Width,footerY);
    }
    mark(g,new Rectangle(px(24),px(12),px(48),px(48)),activeInk);
    var rect=new Rectangle(px(516),px(96),query.Width+px(44),px(36));
    rounded(g,softBg,rect,px(8));
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var p=new Pen(query.Focused?mint:faint,Math.Max(1,px(2)))){
       g.DrawEllipse(p,px(528),px(106),px(11),px(11));g.DrawLine(p,px(537),px(116),px(542),px(121));
    }
    string[] keys=keyLabels4,words={"Search","Pin","Last game","Switcher"};
    int[] cols={400,548,672,856};
    using(var font=new Font("Segoe UI",px(13),FontStyle.Regular,GraphicsUnit.Pixel)){
       for(int j=0;j<4;j++){
        int x=cols[j];var k=new Rectangle(px(x),footerY-px(48),px(52),px(24));
        rounded(g,softBg,k,px(4));
        TextRenderer.DrawText(g,"Ctrl "+keys[j],font,k,quietFg,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
        TextRenderer.DrawText(g,translate4(words[j]),font,new Rectangle(px(x+60),footerY-px(48),px(92),px(24)),quietFg,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
       }
    }
 }
    static GraphicsPath badgeBox(float x,float y,float w,float h,float r){
        var p=new GraphicsPath(); float d=2*r;
        p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
    }
}