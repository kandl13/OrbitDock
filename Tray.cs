using System;
using System.Windows.Forms;
using System.Threading;

partial class Crew {
 const string wakeName=@"Local\OrbitDock.Restore.2.1";
 NotifyIcon notification;
 ContextMenuStrip trayMenu;
 EventWaitHandle restoreSignal;
 bool exiting,explained;
 bool trayReady;
 static bool requestRestore(string name){
    try{using(var signal=EventWaitHandle.OpenExisting(name))return signal.Set();}
    catch(WaitHandleCannotBeOpenedException){return false;}
    catch(UnauthorizedAccessException){return false;}
 }
 void initTray(){
    Shown+=delegate{
        if(testing)return;
        try{
            restoreSignal=new EventWaitHandle(false,EventResetMode.AutoReset,wakeName);
        }catch(UnauthorizedAccessException){}catch(WaitHandleCannotBeOpenedException){}
        createNotification(true);
    };
    FormClosing+=delegate(object sender,FormClosingEventArgs e){
        if(e.Cancel||exiting||!trayReady||e.CloseReason!=CloseReason.UserClosing)return;
        e.Cancel=true;
        if(palette!=null&&!palette.IsDisposed)palette.Close();if(dashboard!=null&&!dashboard.IsDisposed)dashboard.Close();
        Hide();
        adjustInterval();
        if(!explained&&!testing){
            explained=true;
            try{notification.ShowBalloonTip(4500,"OrbitDock is still running","Double-click the tray icon to reopen. Right-click it to exit.",ToolTipIcon.Info);}
            catch(System.ComponentModel.Win32Exception){}
        }
    };
    FormClosed+=delegate{disposeNotification();};
    Disposed+=delegate{disposeNotification();};
 }
 void createNotification(bool publish){
    trayMenu=ownedMenu();
    menuAction(trayMenu,"Open OrbitDock",restoreDock);
    menuAction(trayMenu,"Window switcher",delegate{if(Enabled)showSessions();else restoreDock();});
    menuAction(trayMenu,"Exit OrbitDock",exitDock);
    notification=new NotifyIcon{Icon=Icon,Text="OrbitDock 4.0",ContextMenuStrip=trayMenu};
    notification.MouseDoubleClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)restoreDock();};
    notification.BalloonTipClicked+=delegate{restoreDock();};
    try{
        notification.Visible=publish;
        trayReady=publish?notification.Visible:testing;
    }catch(System.ComponentModel.Win32Exception){trayReady=false;}
    catch(InvalidOperationException){trayReady=false;}
 }
 void adjustInterval(){
    int next=Visible||waiting.Count>0||linking!=null||(palette!=null&&!palette.IsDisposed)?1000:2500;
    if(refresh.Interval!=next)refresh.Interval=next;
 }
 void pulse(){
    if(restoreSignal!=null&&restoreSignal.WaitOne(0))restoreDock();
    pollUpdates();pollHistory();
    adjustInterval();
    check();
 }
 void restoreDock(){
    if(exiting||IsDisposed||Disposing)return;
    if(!Visible)Show();
    if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
    Activate();BringToFront();
    adjustInterval();
 }
 void exitDock(){
    if(exiting||IsDisposed||Disposing)return;
    if(!Enabled){restoreDock();return;}
    exiting=true;
    Close();
    if(!IsDisposed)exiting=false;
 }
 void disposeNotification(){
    trayReady=false;
    if(notification!=null){notification.Visible=false;notification.Dispose();notification=null;}
    if(restoreSignal!=null){restoreSignal.Dispose();restoreSignal=null;}
 }
#if TEST
 static int testTray(){
    using(var view=new Crew()){
        view.StartPosition=FormStartPosition.Manual;view.Location=new System.Drawing.Point(-4100,-3100);
        view.ShowInTaskbar=false;view.Show();Application.DoEvents();
        view.createNotification(false);
        string name="OrbitTest"+Guid.NewGuid().ToString("N");
        view.restoreSignal=new EventWaitHandle(false,EventResetMode.AutoReset,name);
        for(int k=0;k<10;k++){
            view.Close();Application.DoEvents();
            if(view.Visible||view.IsDisposed||!view.refresh.Enabled||view.refresh.Interval!=2500)return 90;
            if(k%2==0){view.trayMenu.Items[0].PerformClick();}
            else{if(!requestRestore(name))return 91;view.pulse();}
            Application.DoEvents();
            if(!view.Visible||view.refresh.Interval!=1000)return 92;
        }
        view.watch(view.accounts[0]);
        view.Close();Application.DoEvents();
        if(view.refresh.Interval!=1000)return 93;
        view.trayMenu.Items[2].PerformClick();Application.DoEvents();
        if(!view.IsDisposed||view.notification!=null||view.restoreSignal!=null||requestRestore(name))return 94;
    }
    Console.WriteLine("Tray lifecycle: 10 restores, pending launch cadence and full exit passed.");
    return 0;
 }
#endif
}





