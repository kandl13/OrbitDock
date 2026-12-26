#if TEST
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
partial class Crew {
 static void capture4(Form f,string name){
    if(!f.Visible){f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-3900,-3200);f.ShowInTaskbar=false;f.Show();}
    Application.DoEvents();
    using(var pic=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(pic,new Rectangle(Point.Empty,f.Size));pic.Save("work/preview/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);}
 }
 static void runExtraTests(){
   using(var v=new Crew()){
      v.refresh.Stop();v.testAccounts4();v.testLibrary4();v.testHistory4();v.testLayouts4();v.testReleases4();v.testKeys4();
      v.fit(v,1056,714,1,false);
      v.repaintBadge4("g2753915549");v.repaintBadge4("u1");
      v.ready=true;v.controlsForJoin();v.snowEnabled=false;v.updateSnow();
      v.ClientSize=new Size(1280,820);capture4(v,"wide");
      if(v.library.Right!=v.ClientSize.Width-24||v.reason.Bottom>v.ClientSize.Height)throw new Exception("Resize");
      v.togglePrivacy();v.light=true;v.applyTheme();capture4(v,"light");
      if(v.selection.Text.Contains(v.current.Name)||!v.displayName(v.current).StartsWith("Player "))throw new Exception("Privacy mask");
      v.togglePrivacy();v.light=false;v.saveExtra();
      var sw=System.Diagnostics.Stopwatch.StartNew();
      for(int i=0;i<1000;i++)v.controlsForJoin();
      Console.WriteLine("Resize and privacy passed. 1000 launch state refreshes in "+sw.ElapsedMilliseconds+" ms");
   }
 }
}
#endif
