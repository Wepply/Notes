using System;using System.IO;using System.Reflection;using System.Text;using System.Runtime.InteropServices;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Interop;using System.Windows.Threading;using Nota;
class NativeRelease110Check {
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder buffer,int length,out int needed);
 [DllImport("user32.dll")]static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
 [DllImport("user32.dll")]static extern int GetAwarenessFromDpiAwarenessContext(IntPtr context);
 static string log;static void Check(bool yes,string text){if(!yes)throw new Exception(text);File.AppendAllText(log,"PASS "+text+Environment.NewLine);}
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,args);}
 static ContextMenu Menu(MainWindow w){return (ContextMenu)typeof(MainWindow).GetField("trayMenu",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w);}
 static void Pump(int ms=80){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 [STAThread]static int Main(){log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-release110.log");File.WriteAllText(log,"");try{
  var name=new StringBuilder(256);int needed;GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out needed);Check(name.ToString().StartsWith("Nota-QA-"),"Running on a never-displayed test desktop");var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native110-"+Guid.NewGuid().ToString("N")));var w=new MainWindow(store);app.MainWindow=w;w.Show();Pump();Check(GetAwarenessFromDpiAwarenessContext(GetWindowDpiAwarenessContext(new WindowInteropHelper(w).Handle))==2,"Native window is per-monitor DPI aware");
  var other=new Window{Width=240,Height=160,Content=new TextBox(),ShowInTaskbar=false};other.Show();Pump();
  for(int i=0;i<3;i++){Call(w,"ShowTrayMenu");Pump();Check(Menu(w)!=null&&Menu(w).IsOpen,"Tray popup opens with an active owner");other.Activate();((TextBox)other.Content).Focus();Pump();Check(Menu(w)==null||!Menu(w).IsOpen,"Activating another window dismisses the tray popup");}
  Call(w,"ShowTrayMenu");Pump();var menu=Menu(w);menu.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(menu),0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent});Pump();Check(Menu(w)==null||!Menu(w).IsOpen,"Escape dismisses the tray popup");
  Call(w,"ShowTrayMenu");Pump();Call(w,"ShowTrayMenu");Pump();Check(Menu(w)==null||!Menu(w).IsOpen,"Second tray click closes the menu");Pump(300);Check(typeof(MainWindow).GetField("trayMenuHost",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w)==null,"Dismissal releases the invisible popup owner");other.Close();Call(w,"Quit");return 0;
 }catch(Exception e){File.AppendAllText(log,e+Environment.NewLine);return 1;}}
}
