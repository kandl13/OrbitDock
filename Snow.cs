using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;

partial class Crew {
 bool snowEnabled=DateTime.Today.Month==12 && SystemInformation.IsMenuAnimationEnabled && !SystemInformation.HighContrast;
 readonly Timer snowTimer=new Timer{Interval=50};
 readonly Stopwatch snowTime=new Stopwatch();
 Button snowButton;
 void initSnow(){
    snowButton=button(208,18,78,"",false,delegate{
       snowEnabled=!snowEnabled;updateSnow();storeSettings();
    });
    tips.SetToolTip(snowButton,"Toggle falling snow");
    snowTimer.Tick+=delegate{Invalidate(new Rectangle(0,0,ClientSize.Width,px(94)));};
    VisibleChanged+=delegate{updateSnow();};
    Resize+=delegate{updateSnow();};
    Disposed+=delegate{snowTimer.Dispose();};
    updateSnow();
 }
 void updateSnow(){
    if(Disposing||IsDisposed)return;
    snowButton.Text=snowEnabled?"Snow on":"Snow off";
    snowButton.ForeColor=snowEnabled?activeInk:quietFg;
    bool animate=snowEnabled&&Visible&&WindowState!=FormWindowState.Minimized;
    if(animate)snowTime.Start();else snowTime.Stop();
    snowTimer.Enabled=animate;
    Invalidate(new Rectangle(0,0,ClientSize.Width,px(94)));
 }
 void paintSnow(Graphics g){
    if(!snowEnabled||g.ClipBounds.Top>=px(94))return;
    var saved=g.Save();
    g.ScaleTransform((float)scale,(float)scale);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    double seconds=snowTime.Elapsed.TotalSeconds;
    using(var dot=new SolidBrush(Color.White))
    using(var pen=new Pen(Color.White,1.1f)){
       for(int i=0;i<98;i++){
          float x=(float)((i*439+17)%1056+6*Math.Sin(i+seconds*.74));
          float y=(float)(((i*71)%96+seconds*(9+i%12))%96);
          if(x<77&&x>15&&y>9&&y<63)continue;
          int opacity=(int)(Math.Min(1,Math.Min(y,96-y)/13)*(85+i%5*30));
          Color c=light?Color.FromArgb(opacity,75,101,119):Color.FromArgb(opacity,220,239,252);
          if(i%7!=0){
             dot.Color=c;float r=.75f+i%3*.34f;
             g.FillEllipse(dot,x-r,y-r,r*2,r*2);
          }else{
             pen.Color=c;
             var pose=g.Save();g.TranslateTransform(x,y);g.RotateTransform(i+(float)seconds*9);
             for(int arm=0;arm<6;arm++){
                g.DrawLine(pen,0,0,0,5);
                g.DrawLine(pen,0,2.6f,1.4f,3.8f);
                g.DrawLine(pen,0,2.6f,-1.4f,3.8f);
                g.RotateTransform(60);
             }
             g.Restore(pose);
          }
       }
    }
    g.Restore(saved);
 }
}

