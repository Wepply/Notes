using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Nota;

class BarLayoutCheck {
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static int failures;
 static object Call(MainWindow window,string name,params object[] args){return typeof(MainWindow).GetMethod(name,Private).Invoke(window,args);}
 static T Field<T>(MainWindow window,string name){return (T)typeof(MainWindow).GetField(name,Private).GetValue(window);}
 static IEnumerable<DependencyObject> Nodes(DependencyObject node){for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++){var child=VisualTreeHelper.GetChild(node,i);yield return child;foreach(var next in Nodes(child))yield return next;}}
 static void Check(bool result,string name){Console.WriteLine((result?"PASS ":"FAIL ")+name);if(!result)failures++;}
 static void Layout(Grid root,int width,int height=420){root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();root.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ContextIdle);root.UpdateLayout();}
 static void Pump(int milliseconds){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Capture(Grid root,string name){
  var image=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);
  var background=new DrawingVisual();using(var drawing=background.RenderOpen())drawing.DrawRectangle(Brushes.White,null,new Rect(0,0,root.ActualWidth,root.ActualHeight));image.Render(background);image.Render(root);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using(var file=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-bar-"+name+".png")))png.Save(file);
 }
 [STAThread] static int Main(){try{
  new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var motion=typeof(UiMotion).GetField("preferenceOverride",BindingFlags.Static|BindingFlags.NonPublic);motion.SetValue(null,false);
  var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bar-layout-"+Guid.NewGuid().ToString("N")));
  var chat=store.Data.Chats[0];chat.Kind="direct";chat.Name="Giulia";string peer=Guid.NewGuid().ToString("N");chat.Members=new List<string>{store.Data.Profile.Id,peer};
  chat.Entries.Add(new Entry{Text="Un appunto da ricordare.",SenderId=peer,SenderName="Giulia",IsLeft=true,SeenLocally=true});
  chat.Entries.Add(new Entry{Text="Una nuova idea.",SenderId=peer,SenderName="Giulia",IsLeft=true});store.Save();
  var window=new MainWindow(store);var root=(Grid)window.Content;Layout(root,900,680);Call(window,"EnterDesktopMode",false);Call(window,"SetDesktopRevealed",true);Layout(root,400);
  foreach(string mode in new[]{"Dark","Light"}){
   store.Data.Appearance.Mode=mode;Call(window,"ApplyAppearance");Layout(root,400);
   var divider=Nodes(root).OfType<Grid>().Single(g=>g.Name=="UnreadDivider"&&g.Visibility==Visibility.Visible);
   var label=Nodes(divider).OfType<TextBlock>().Single(t=>t.Text=="Nuovi messaggi");var pill=(Border)VisualTreeHelper.GetParent(label);
   var timeline=(Grid)root.FindName("TimelineViewport");double x=divider.TranslatePoint(new Point(),timeline).X;
   Check(x>=0&&x+divider.ActualWidth<=timeline.ActualWidth,"Separatore contenuto nella barra "+mode);
   Check(pill.Background==null,"Nessun fondino dietro Nuovi messaggi "+mode);
   Check(divider.ColumnDefinitions.Count==3,"Le linee laterali non attraversano l'etichetta "+mode);Capture(root,"divider-"+mode);
  }
  var composer=(TextBox)root.FindName("Composer");composer.Text="Bozza da conservare";
  foreach(int width in new[]{320,400,720})foreach(double position in new[]{0.0,.25,.5,.75,1.0}){
   store.Data.Appearance.DesktopWidth=width;store.Data.Appearance.DesktopPosition=position;Call(window,"PositionDesktop");Layout(root,width);
   Call(window,"CollapseDesktopOrb");Layout(root,width);var orb=Field<Button>(window,"desktopOrb");double left=orb.TranslatePoint(new Point(),root).X;
   double expected=8+(width-16-orb.ActualWidth)*position;
   Check(Math.Abs(left-expected)<1,"Cerchio ancorato alla posizione "+position+" con larghezza "+width);
   if(width==400&&(position==0||position==.5||position==1))Capture(root,"orb-"+position);
   Call(window,"ExpandDesktopOrb",false);Layout(root,width);Check(composer.Text=="Bozza da conservare","Riapertura conserva bozza "+position+" / "+width);
  }
  // Width can change while collapsed (DPI/work area changes). Keep the same anchor.
  store.Data.Appearance.DesktopPosition=1;Call(window,"CollapseDesktopOrb");Layout(root,400);Layout(root,560);
  var resizedOrb=Field<Button>(window,"desktopOrb");Check(Math.Abs(resizedOrb.TranslatePoint(new Point(),root).X+resizedOrb.ActualWidth-552)<1,"Cerchio a destra resta ancorato dopo il ridimensionamento");Call(window,"ExpandDesktopOrb",false);
  motion.SetValue(null,true);
  foreach(double position in new[]{0.0,.5,1.0}){
   store.Data.Appearance.DesktopPosition=position;Call(window,"PositionDesktop");Layout(root,400);Call(window,"CollapseDesktopOrb");
   var body=(Grid)root.FindName("ChatBody");Check(Math.Abs(body.RenderTransformOrigin.X-position)<.001,"Chiusura animata verso l'ancora "+position);Pump(260);Layout(root,400);
   Call(window,"ExpandDesktopOrb",false);Check(Math.Abs(body.RenderTransformOrigin.X-position)<.001,"Riapertura animata dalla stessa ancora "+position);Pump(260);
  }
  Call(window,"ExitDesktopMode",false);Check(!window.IsVisible,"Verifica fuori schermo senza usare il desktop dell'utente");
  if(failures>0)throw new Exception(failures+" verifiche fallite");Console.WriteLine("BAR LAYOUT CHECK PASSED");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}}
}
