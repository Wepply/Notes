using System;using System.IO;using System.Text;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Collections.Generic;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Interop;using System.Windows.Media;using System.Windows.Threading;using Nota;
class NativeOrbCheck {
 class Probe:MainWindow {public Color Backdrop=Colors.Black;public int Samples;public Rect Bounds;public Probe(Store store):base(store){}protected override Color[] ReadDesktopLogoSurroundings(Rect bounds){Samples++;Bounds=bounds;return new[]{Backdrop,Backdrop,Backdrop};}}
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder buffer,int length,out int needed);
 [DllImport("user32.dll")]static extern IntPtr GetFocus();
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(MainWindow w,string method,params object[] args){return typeof(MainWindow).GetMethod(method,Private).Invoke(w,args);}
 static T Field<T>(MainWindow w,string name){return (T)typeof(MainWindow).GetField(name,Private).GetValue(w);}
 static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Check(bool good,string message){if(!good)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static Color Logo(Probe w){return ((SolidColorBrush)((GeometryDrawing)((DrawingGroup)((DrawingImage)Field<Image>(w,"desktopOrbLogo").Source).Drawing).Children[0]).Brush).Color;}
 [STAThread]static int Main(){using(var log=new StreamWriter(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-orb.log"))){log.AutoFlush=true;Console.SetOut(log);Console.SetError(log);try{
  var desktop=new StringBuilder(256);int needed;GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,desktop,512,out needed);if(!desktop.ToString().StartsWith("Nota-QA-"))throw new Exception("Desktop di test isolato richiesto");
  new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};typeof(UiMotion).GetField("preferenceOverride",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
  var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-orb-"+Guid.NewGuid().ToString("N")));store.Data.Appearance.DesktopCollapsedPreview=true;store.Data.Appearance.DesktopLogoMode="Auto";store.Save();
  var w=new Probe(store);w.Show();Pump(100);Call(w,"EnterDesktopMode",true);Pump(150);Call(w,"CollapseDesktopOrb");Pump(420);Call(w,"UpdateAutomaticDesktopLogo");Pump(100);
  Check(w.Samples>0&&w.Bounds.Width>0&&Logo(w)==Colors.White,"Logo automatico bianco su sfondo scuro, con coordinate native valide");
  w.Backdrop=Colors.White;Call(w,"UpdateAutomaticDesktopLogo");Pump(150);Check(Logo(w)==Colors.Black,"Il logo diventa nero quando cambia lo sfondo");
  var peer=Guid.NewGuid().ToString("N");var chat=new Chat{Name="Chat di prova",Kind="direct",Members=new List<string>{store.Data.Profile.Id,peer}};var note=new Entry{SenderId=peer,SenderName="Giulia",Text="Apri questa chat",IsLeft=true};chat.Entries.Add(note);store.Data.Chats.Add(chat);
  Call(w,"IncomingMessage",new WireEvent{Kind="message",ChatId=chat.Id,Message=note});Pump(180);var preview=Field<Border>(w,"orbPreview");Check(preview.IsVisible&&!note.SeenLocally,"Anteprima visibile senza confermare la lettura");
  preview.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,0,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonUpEvent});Pump(350);
  var host=Field<Window>(w,"desktopWindow");var input=(TextBox)((Grid)host.Content).FindName("Composer");
  Check(store.Data.Selected==chat.Id&&!Field<bool>(w,"desktopCollapsed")&&input.IsKeyboardFocused&&GetFocus()==new WindowInteropHelper(host).Handle,"Clic sulla notifica: chat corretta e focus nativo immediato per scrivere");
  Check(!Field<DispatcherTimer>(w,"orbToneTimer").IsEnabled,"Il rilevamento si ferma quando la barra è aperta");Console.WriteLine("NATIVE ORB CHECK PASSED (synthetic backdrop only)");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}}
}
