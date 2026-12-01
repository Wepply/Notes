using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections.Generic;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;using Nota;
class ChatMenuCheck {
 static object Call(MainWindow w,string method,params object[] args){return typeof(MainWindow).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,args);}
 static IEnumerable<DependencyObject> Nodes(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var n in Nodes(c))yield return n;}}
 static void Check(bool good,string message){if(!good)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static ContextMenu Render(MainWindow w,string name){var menu=(ContextMenu)Call(w,"BuildChatMenu");menu.Visibility=Visibility.Visible;menu.Measure(new Size(300,400));menu.Arrange(new Rect(new Point(),menu.DesiredSize));menu.UpdateLayout();var b=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);b.Render(menu);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-chat-menu-"+name+".png")))png.Save(f);return menu;}
 [STAThread] static int Main(){try{
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"chat-menu-qa-"+Guid.NewGuid().ToString("N")));var w=new MainWindow(store);
  var menu=Render(w,"dark");Check(menu.Items.OfType<MenuItem>().Count()==4&&menu.Items.OfType<Separator>().Count()==1,"Menu superiore renderizzato con quattro azioni e separatore senza eccezioni");
  Check(Nodes(menu).OfType<ContentPresenter>().Count(p=>p.Name=="MenuIcon"&&p.Visibility==Visibility.Visible)==4,"Tutte le voci mantengono le icone e lo stile dell'app");
  var pin=menu.Items.OfType<MenuItem>().First();pin.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Check(store.Data.Chats[0].Pinned,"Fissa chat funziona dal menu superiore");
  menu=Render(w,"pinned");Check(Convert.ToString(menu.Items.OfType<MenuItem>().First().Header)=="Rimuovi dalle fissate","Il menu si aggiorna quando la chat è fissata");
  store.Data.Appearance.Mode="Light";Call(w,"ApplyAppearance");menu=Render(w,"light");Check(menu.ActualHeight>100&&menu.ActualWidth>100,"Menu superiore renderizzato anche nel tema chiaro");
  for(int i=0;i<10;i++)menu=Render(w,"repeat");Check(!menu.IsOpen&&!w.IsVisible,"Costruzione ripetuta verificata fuori schermo senza aprire popup");
  Console.WriteLine("CHAT MENU CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
