using System;using System.IO;using System.Text;using System.Reflection;using System.Runtime.InteropServices;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Interop;using System.Windows.Threading;using Nota;
class NativeFocusCheck {
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder buffer,int length,out int needed);
 [DllImport("user32.dll")]static extern IntPtr GetFocus();
 [DllImport("user32.dll")]static extern IntPtr SetFocus(IntPtr window);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr handle,int msg,IntPtr w,IntPtr l);
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,args);}
 static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 [STAThread]static int Main(string[] args){var log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-focus.log");try{
  var name=new StringBuilder(256);int needed;GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out needed);if(!name.ToString().StartsWith("Nota-QA-"))throw new Exception("Test consentito solo nel desktop di prova isolato");

  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-focus-"+Guid.NewGuid().ToString("N")));var w=new MainWindow(store);app.MainWindow=w;w.Show();Pump(100);var root=(Grid)w.Content;var composer=(TextBox)root.FindName("Composer");composer.Text="prova ";composer.CaretIndex=composer.Text.Length;
  Call(w,"EnterDesktopMode",true);Pump(150);var host=(Window)typeof(MainWindow).GetField("desktopWindow",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(w);
  var other=new Window{Content=new TextBox(),Width=200,Height=100,ShowInTaskbar=false};other.Show();other.Activate();((TextBox)other.Content).Focus();Pump(100);
  File.WriteAllText(log,"Native keyboard focus check on isolated desktop (not the user's input desktop)."+Environment.NewLine);
  Call(w,"Toggle");Pump(200);File.AppendAllText(log,"desktop="+name+" active="+host.IsActive+" visible="+composer.IsVisible+" enabled="+composer.IsEnabled+" keyboard="+ReferenceEquals(Keyboard.FocusedElement,composer)+" logical="+ReferenceEquals(FocusManager.GetFocusedElement(host),composer)+" native="+GetFocus()+" host="+new WindowInteropHelper(host).Handle+Environment.NewLine);
  PostMessage(GetFocus(),0x102,new IntPtr('x'),IntPtr.Zero);Pump(100);File.AppendAllText(log,"text="+composer.Text+Environment.NewLine);bool typed=composer.Text=="prova x";
  for(int i=0;i<5;i++){Call(w,"RestDesktop");SetFocus(IntPtr.Zero);Pump(250);Call(w,"Toggle");Pump(150);PostMessage(GetFocus(),0x102,new IntPtr('y'),IntPtr.Zero);Pump(50);}typed=typed&&composer.Text=="prova xyyyyy";
  other.Close();Call(w,"Quit");if(!typed)throw new Exception("La scorciatoia non porta la scrittura nel composer");File.AppendAllText(log,"PASS focus nativo e cinque risvegli dopo perdita del focus, con WM_CHAR nel desktop isolato"+Environment.NewLine);return 0;
 }catch(Exception e){File.AppendAllText(log,e+Environment.NewLine);return 1;}}
}
