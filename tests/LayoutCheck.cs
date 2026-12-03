using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Nota;
class LayoutCheck {
 class Fixture : MainWindow {
  public ShareContent Packet;public int TeamsCalls;
  public Fixture(Store s):base(s){}
  protected override System.Threading.Tasks.Task PrepareTeams(ShareContent content){Packet=content;TeamsCalls++;return System.Threading.Tasks.Task.FromResult(true);}
 }
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,args);}
 static IEnumerable<DependencyObject> Children(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var d in Children(c))yield return d;}}
 static void Check(bool value,string message){if(!value)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static void Layout(Grid root,int width,int height){root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();root.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.Background);root.UpdateLayout();}
 static void Capture(Grid root,string name){var bitmap=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-layout-"+name+".png")))png.Save(f);}
 [STAThread] static int Main(){try{
  var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"layout-qa-"+Guid.NewGuid().ToString("N"));var store=new Store(folder);store.Data.SidebarWidth=172;var chat=store.Data.Chats[0];chat.Name="Progetti e pensieri da tenere sempre a portata di mano, riunioni e appuntamenti della settimana";
  for(int i=0;i<12;i++)store.AddEntry(chat,"Un pensiero utile da ritrovare. Messaggio "+(i+1),new string[0]);
  foreach(string file in new[]{"originale.png","risposta.png"})using(var b=new System.Drawing.Bitmap(60,30)){using(var g=System.Drawing.Graphics.FromImage(b))g.Clear(System.Drawing.Color.SlateBlue);b.Save(store.ImagePath(file),System.Drawing.Imaging.ImageFormat.Png);}
  var quoted=new Entry {Text="Citazione completata <non perdere>",Done=true,Images=new List<string>{"originale.png"}};
  var done=store.AddEntry(chat,"Risposta completata con immagine",new[]{"risposta.png"});done.Done=true;done.Quote=Quote.From(quoted);store.Save();
  store.Data.Preferences.Integrations["codex"].Enabled=true;store.Data.Preferences.Integrations["teams"].Enabled=true;var w=new Fixture(store);var root=(Grid)w.Content;Layout(root,800,640);
  var composer=(TextBox)root.FindName("Composer");var area=(Border)root.FindName("ComposerArea");var attach=(Button)root.FindName("Attach");
  Check(area.ActualHeight<=44&&composer.ActualHeight<=30,"Composer vuoto alto una sola riga");
  Check(attach.TranslatePoint(new Point(),root).X<composer.TranslatePoint(new Point(),root).X&&Math.Abs(attach.TranslatePoint(new Point(),root).Y-composer.TranslatePoint(new Point(),root).Y)<2,"Pulsante immagine a sinistra del testo sulla stessa riga");Capture(root,"normal");
  composer.Text="Prima riga\nSeconda riga\nTerza riga";Layout(root,800,640);Check(area.ActualHeight>70&&composer.ActualHeight<=145,"Composer cresce con le righe e mantiene un'altezza massima");composer.Clear();
  var divider=(Thumb)root.FindName("SidebarResize");divider.RaiseEvent(new DragDeltaEventArgs(100,0){RoutedEvent=Thumb.DragDeltaEvent});divider.RaiseEvent(new DragCompletedEventArgs(100,0,false){RoutedEvent=Thumb.DragCompletedEvent});Layout(root,800,640);
  Check(root.ColumnDefinitions[0].Width.Value==272&&new Store(folder).Data.SidebarWidth==272,"Sidebar allargabile e larghezza conservata al riavvio");Capture(root,"wide-sidebar");
  Layout(root,490,390);Check(root.ColumnDefinitions[0].Width.Value==172,"La sidebar si adatta alle finestre strette senza tagliare la chat");Layout(root,800,640);Check(root.ColumnDefinitions[0].Width.Value==272,"La larghezza preferita torna quando c'è spazio");
  Check(((Border)root.FindName("TitleViewport")).OpacityMask!=null,"Titolo lungo sfuma senza ellissi");
  var list=(ListBox)root.FindName("Entries");var scroll=Children(list).OfType<ScrollViewer>().First();scroll.ScrollToVerticalOffset(45);Layout(root,800,640);
  Check(((Grid)root.FindName("TimelineViewport")).OpacityMask is LinearGradientBrush,"I messaggi scorrono sotto una sfumatura superiore");Capture(root,"fade");
  var collapse=store.Data.SidebarCollapsed;Call(w,"ToggleChatLock");Layout(root,(int)w.Width,(int)w.Height);
  Check(w.IsChatLocked&&w.Topmost&&w.Width==440&&root.ColumnDefinitions[0].Width.Value==0,"Lucchetto attiva finestra compatta, sempre in primo piano e senza sidebar");
  Check(((FrameworkElement)root.FindName("WindowButtons")).Visibility==Visibility.Collapsed&&((Button)root.FindName("LockChat")).Visibility==Visibility.Visible,"Vista bloccata con pochi controlli e pulsante per sbloccarla");
  var args=new object[]{IntPtr.Zero,0x112,new IntPtr(0xf020),IntPtr.Zero,false};typeof(MainWindow).GetMethod("WndProc",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,args);Check((bool)args[4],"Riduzione nativa bloccata nella modalità con lucchetto");
  Call(w,"ToggleSidebar");Check(root.ColumnDefinitions[0].Width.Value==0,"Ctrl+B non apre accidentalmente la sidebar nella vista bloccata");Capture(root,"locked");
  Call(w,"ToggleChatLock");Layout(root,800,640);Check(!w.IsChatLocked&&!w.Topmost&&w.Width==800&&root.ColumnDefinitions[0].Width.Value==272&&store.Data.SidebarCollapsed==collapse,"Sbloccare ripristina dimensioni, sidebar e comportamento normale");
  Call(w,"ShareEntries",new List<Entry>{done},"teams");Check(w.TeamsCalls==1&&w.Packet.Text.StartsWith("FATTO |")&&w.Packet.Text.Contains(quoted.Text)&&w.Packet.Text.Contains(done.Text)&&w.Packet.Files.Count==2,"Condivisione Teams conserva FATTO, citazione, testo e immagini in un'unica bozza");
  Check(w.Packet.Html.Contains("&lt;non perdere&gt;")&&w.Packet.Html.Contains("<blockquote>"),"HTML di condivisione mantiene la citazione e protegge il testo");
  Check(new Store(folder).Data.Chats[0].Entries.Last().Quote.Done,"Stato della citazione conservato nell'archivio");
  Check(!w.IsVisible,"Nessuna finestra o chat reale usata durante i controlli");Console.WriteLine("LAYOUT AND SHARING CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
