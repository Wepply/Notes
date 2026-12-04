using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Nota;

// Routed input only, on a separate desktop. Never move the real pointer or send keys.
class InteractionCheck {
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder buffer,int length,out int needed);
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static int failures;
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,Private).Invoke(w,args);}
 static IEnumerable<DependencyObject> Nodes(DependencyObject node){for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){var child=VisualTreeHelper.GetChild(node,i);yield return child;foreach(var next in Nodes(child))yield return next;}}
 static void Check(bool good,string label){Console.WriteLine((good?"PASS ":"FAIL ")+label);if(!good)failures++;}
 static void Pump(int milliseconds=30){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static Button Button(Grid root,string tag){return Nodes(root).OfType<Button>().Single(b=>Equals(b.Tag,tag));}
 static void Click(Grid root,string tag){Button(root,tag).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));root.UpdateLayout();Pump();}
 static void Drop(FrameworkElement target,string key){
  var constructor=typeof(DragEventArgs).GetConstructors(Private).Single();
  var args=(DragEventArgs)constructor.Invoke(new object[]{new DataObject("Nota.Action",key),DragDropKeyStates.LeftMouseButton,DragDropEffects.Move,target,new Point(2,2)});
  args.RoutedEvent=DragDrop.DropEvent;target.RaiseEvent(args);Pump();
 }
 static void Hover(Button button){typeof(UiMotion).GetMethod("Hover",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{button,true});Pump(140);}
 static Color Paint(Button button){return ((SolidColorBrush)((Border)button.Template.FindName("B",button)).Background).Color;}
 [STAThread]static int Main(){var log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"interaction.log");using(var output=new StreamWriter(log)){output.AutoFlush=true;Console.SetOut(output);Console.SetError(output);try{
  var desktop=new StringBuilder(256);int needed;GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,desktop,512,out needed);if(!desktop.ToString().StartsWith("Nota-QA-"))throw new Exception("Test consentito solo nel desktop isolato");
  new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};typeof(UiMotion).GetField("preferenceOverride",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,true);
  var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"interaction-"+Guid.NewGuid().ToString("N")));var window=new MainWindow(store);window.Show();Pump(200);var root=(Grid)window.Content;
  var dialog=(NotaDialog)Call(window,"BuildAppearanceWindow");dialog.Show();Pump(150);var settings=(Grid)dialog.Content;Click(settings,"appearance-advanced");Click(settings,"custom:actions");
  var source=Button(settings,"arrange:quote");int normal=0,preview=0;source.MouseMove+=delegate{normal++;};source.PreviewMouseMove+=delegate{preview++;};
  source.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.PreviewMouseMoveEvent});source.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseMoveEvent});
  Check(preview>0,"Il movimento del puntatore raggiunge il designer");
  var eventStore=typeof(UIElement).GetProperty("EventHandlersStore",Private).GetValue(source,null);var handlers=(Array)eventStore.GetType().GetMethod("GetRoutedEventHandlers",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).Invoke(eventStore,new object[]{Mouse.PreviewMouseMoveEvent});
  Check(handlers.Length>=2,"Il designer ascolta il movimento prima che il Button lo consumi");
  store.Save();Drop((FrameworkElement)VisualTreeHelper.GetParent(Button(settings,"arrange:quote")),"share");Check(store.Data.Preferences.HoverActions[0]=="share","Drop riordina la barra anche dopo un salvataggio in background");
  store.Save();Drop(Nodes(settings).OfType<WrapPanel>().Single(p=>Equals(p.Tag,"available-actions")),"edit");Check(!store.Data.Preferences.HoverActions.Contains("edit"),"Drop sotto la barra nasconde l'azione");
  store.Save();Drop((FrameworkElement)VisualTreeHelper.GetParent(Button(settings,"arrange:share")),"edit");Check(store.Data.Preferences.HoverActions[0]=="edit","Drop dall'area disponibile reinserisce l'azione");
  Drop(Nodes(settings).OfType<WrapPanel>().Single(p=>Equals(p.Tag,"available-actions")),"more");Check(store.Data.Preferences.HoverActions.Contains("more"),"I tre puntini restano disponibili");
  Click(settings,"designer:extra");store.Save();Drop((FrameworkElement)VisualTreeHelper.GetParent(Button(settings,"arrange:quote")),"copy");Check(store.Data.Preferences.ExtraActions[0]=="copy","Drop riordina Altre azioni dopo un salvataggio in background");
  Click(settings,"appearance-save");var loaded=new Store(store.Root);Check(loaded.Data.Preferences.HoverActions[0]=="edit"&&loaded.Data.Preferences.ExtraActions[0]=="copy","Salva conserva entrambi gli ordini al riavvio");
  var button=new Button{Content="Prova",Width=100,Height=40,Style=(Style)root.Resources[typeof(Button)]};var host=new Grid();host.Resources.MergedDictionaries.Add(root.Resources);host.Children.Add(button);var probe=new Window{Content=host,Width=200,Height=150};probe.Show();Pump(100);
  Hover(button);button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));Pump(180);Check(Paint(button).A==0,"Un pulsante momentaneo non trattiene l'hover dopo il clic");
  Call(window,"SetButtonActive",button,true);Hover(button);Call(window,"SetButtonActive",button,false);Pump(180);Check(Paint(button).A==0,"Chiudere un menu ripristina lo stato normale del pulsante");
  Call(window,"SetButtonActive",button,true);button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));Pump(180);Check(Paint(button)==((SolidColorBrush)root.Resources["Selection"]).Color,"Una selezione reale mantiene la propria evidenziazione");
  Call(window,"SetButtonActive",button,false);Hover(button);button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.LostMouseCaptureEvent});Pump(180);Check(Paint(button).A==0,"Perdita della cattura non lascia un hover congelato");
  Hover(button);button.Visibility=Visibility.Collapsed;button.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseLeaveEvent});button.Visibility=Visibility.Visible;Pump(180);Check(Paint(button).A==0,"Nascondere e riaprire un controllo non conserva il vecchio hover");
  probe.Close();if(failures>0)throw new Exception(failures+" verifiche fallite");Console.WriteLine("INTERACTION CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}}
}
