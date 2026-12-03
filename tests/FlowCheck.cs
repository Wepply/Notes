using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections;using System.Collections.Generic;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Media;using System.Windows.Media.Animation;using System.Windows.Media.Imaging;using System.Windows.Threading;using Nota;
class FlowCheck {
 static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,Private).Invoke(w,args);}
 static IEnumerable<DependencyObject> Nodes(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var n in Nodes(c))yield return n;}}
 static void Check(bool good,string message){if(!good)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Layout(Grid root,int width=900,int height=680){root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();root.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ContextIdle);root.UpdateLayout();}
 static void Measure(Grid root){root.Measure(new Size(900,680));root.Arrange(new Rect(0,0,900,680));root.UpdateLayout();}
 static void Seek(int ms){var dict=(IDictionary)typeof(UiMotion).GetField("clocks",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);var clocks=dict.Values.Cast<AnimationClock>().ToList();foreach(var c in clocks)c.Controller.Pause();Pump(25);foreach(var c in clocks)c.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ms),TimeSeekOrigin.BeginTime);if(ms>=300)foreach(var c in clocks)c.Controller.Resume();Pump(25);}
 static ScrollViewer Scroll(ListBox entries){return Nodes(entries).OfType<ScrollViewer>().First();}
 static ListBoxItem FirstVisible(ListBox entries){return Nodes(entries).OfType<ListBoxItem>().Where(r=>r.TranslatePoint(new Point(),entries).Y+r.ActualHeight>0&&r.TranslatePoint(new Point(),entries).Y<entries.ActualHeight).OrderBy(r=>r.TranslatePoint(new Point(),entries).Y).First();}
 static void Capture(Grid root,string name){var b=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);b.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-flow-"+name+".png")))png.Save(f);}
 [STAThread] static int Main(){var forced=typeof(UiMotion).GetField("preferenceOverride",BindingFlags.Static|BindingFlags.NonPublic);try{
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};forced.SetValue(null,false);
  var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"flow-qa-"+Guid.NewGuid().ToString("N"));var store=new Store(path);var a=store.Data.Chats[0];a.Name="Idee";
  for(int i=0;i<90;i++)a.Entries.Add(new Entry{Text=i%4==0?"Una piccola idea da tenere a mente.\nPrendere il tempo per rifinire i dettagli.":"Appunto "+(i+1)+": una cosa da ricordare.",Created=DateTime.UtcNow.AddMinutes(-90+i),IsLeft=i%3==0});
  var b=store.AddChat("Personale");b.Entries.Add(new Entry{Text="Un posto per i miei pensieri."});store.Data.Selected=a.Id;store.Save();
  var w=new MainWindow(store);var root=(Grid)w.Content;Layout(root);Call(w,"ApplyPreset","blue");
  var entries=(ListBox)root.FindName("Entries");var composer=(TextBox)root.FindName("Composer");var frame=(ComposerFrame)root.FindName("ComposerArea");var scroll=Scroll(entries);var latest=(Button)root.FindName("LatestMessage");
  Check(scroll.ScrollableHeight-scroll.VerticalOffset<2,"La prima apertura di una chat mostra le note più recenti");
  scroll.ScrollToVerticalOffset(950);Layout(root);var row=FirstVisible(entries);var note=(Entry)row.DataContext;var source=entries.ItemsSource;double before=scroll.VerticalOffset;double anchorY=row.TranslatePoint(new Point(),entries).Y;
  Call(w,"ActOnEntry","toggle",note);Layout(root);
  Check(ReferenceEquals(entries.ItemsSource,source)&&ReferenceEquals(entries.ItemContainerGenerator.ContainerFromItem(note),row),"Spuntare una nota conserva lista e contenitore della bubble");
  Check(Nodes(row).OfType<TextBlock>().Any(t=>t.Text==note.Text&&t.TextDecorations!=null&&t.TextDecorations.Any(d=>d.Location==TextDecorationLocation.Strikethrough)),"La spunta aggiorna il testo barrato attraverso il binding esistente");
  Check(Math.Abs(scroll.VerticalOffset-before)<2,"La spunta non sposta il punto di lettura");
  composer.Text="Una bozza da continuare";composer.Select(4,5);Call(w,"Switch",b);Layout(root);composer.Text="La mia seconda bozza";composer.CaretIndex=3;Call(w,"Switch",a);Layout(root);
  row=(ListBoxItem)entries.ItemContainerGenerator.ContainerFromItem(note);
  Check(row!=null&&Math.Abs(row.TranslatePoint(new Point(),entries).Y-anchorY)<2,"Tornare in una chat ripristina lo stesso messaggio e la stessa posizione");
  Check(composer.Text=="Una bozza da continuare"&&composer.SelectionStart==4&&composer.SelectionLength==5,"Cambio chat conserva bozza e selezione del testo");
  Check(latest.Visibility==Visibility.Visible,"La freccia verso l'ultimo messaggio appare solo quando si legge più in alto");
  source=entries.ItemsSource;Call(w,"ActOnEntry","edit",note);composer.Text=note.Text+" Modificato.";Call(w,"Submit");Layout(root);
  Check(scroll.ScrollableHeight-scroll.VerticalOffset>200,"Modificare una vecchia nota non porta in fondo alla chat");
  Check(ReferenceEquals(entries.ItemsSource,source),"Anche la modifica del testo conserva la lista esistente");
  var currentSource=entries.ItemsSource;row=FirstVisible(entries);var anchor=(Entry)row.DataContext;anchorY=row.TranslatePoint(new Point(),entries).Y;
  Call(w,"DeleteEntries",new List<Entry>{a.Entries[2]});Layout(root);row=(ListBoxItem)entries.ItemContainerGenerator.ContainerFromItem(anchor);
  Check(ReferenceEquals(currentSource,entries.ItemsSource)&&row!=null&&Math.Abs(row.TranslatePoint(new Point(),entries).Y-anchorY)<2,"Eliminare una nota precedente conserva l'ancora di lettura senza ricreare l'elenco");
  Call(w,"Switch",b);Call(w,"Switch",a);Call(w,"Switch",b);Layout(root);
  Check(entries.Items.Cast<Entry>().SequenceEqual(b.Entries)&&composer.Text=="La mia seconda bozza"&&composer.CaretIndex==3,"Cambi rapidi di chat non applicano ripristini o bozze alla chat sbagliata");
  Call(w,"Switch",a);Layout(root);latest.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Layout(root);
  Check(scroll.ScrollableHeight-scroll.VerticalOffset<2&&latest.Visibility==Visibility.Collapsed,"Vai all'ultimo raggiunge il fondo e scompare senza spostare il layout");
  scroll.ScrollToVerticalOffset(950);Layout(root);row=FirstVisible(entries);var searchAnchor=(Entry)row.DataContext;double searchY=row.TranslatePoint(new Point(),entries).Y;var search=(TextBox)root.FindName("Search");search.Text="Appunto 38:";Layout(root);Check(entries.Items.Count==1,"La ricerca continua a filtrare le note");search.Clear();Layout(root);Check(entries.Items.Count==a.Entries.Count,"Chiudere la ricerca ripristina tutte le note");row=(ListBoxItem)entries.ItemContainerGenerator.ContainerFromItem(searchAnchor);Check(row!=null&&Math.Abs(row.TranslatePoint(new Point(),entries).Y-searchY)<2,"Chiudere la ricerca riporta al punto da cui si era partiti");
  Call(w,"GoToEntry",a.Entries[70].Id);Layout(root);Check(entries.ItemContainerGenerator.ContainerFromItem(a.Entries[70])!=null,"Il salto a una citazione non viene annullato da un ripristino in coda");
  // Exercise actual clocks without opening a native window.
  forced.SetValue(null,true);composer.Clear();Layout(root);Seek(350);Layout(root);double single=frame.ActualHeight;
  composer.Text="Una riga\nUna seconda riga\nE una terza";Measure(root);Seek(0);Measure(root);double start=frame.ActualHeight;Seek(70);Measure(root);double middle=frame.ActualHeight;Seek(350);Layout(root);double end=frame.ActualHeight;
  Check(Math.Abs(start-single)<2&&middle>start&&middle<end&&end>single+20,"Il composer cresce in modo continuo, senza scalare il testo");
  Capture(root,"composer-expanded");composer.Text="Di nuovo una sola riga";Layout(root);Seek(350);Layout(root);Check(Math.Abs(frame.ActualHeight-single)<2,"Il composer torna esattamente all'altezza di una riga");
  latest.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Layout(root);Seek(350);Layout(root);composer.Text="Un pensiero\nche prende spazio\ne poi diventa una nota.";Layout(root);Seek(350);Layout(root);Call(w,"Submit");Layout(root);Seek(350);Layout(root);
  Check(scroll.ScrollableHeight-scroll.VerticalOffset<2,"Dopo un invio multilinea l'ultima bubble resta visibile mentre il composer si richiude");
  var host=(FrameworkElement)Call(w,"MessageHost",a.Entries.Last());host.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseEnterEvent});Pump(90);
  Check(HoverIntent.GetIsActive(host),"La toolbar riconosce l'hover intenzionale");host.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,0){RoutedEvent=Mouse.MouseLeaveEvent});Pump(60);Check(HoverIntent.GetIsActive(host),"La toolbar rimane disponibile durante il passaggio del puntatore");Pump(140);Check(!HoverIntent.GetIsActive(host),"La toolbar si richiude dopo l'uscita senza restare selezionata");
  var chatList=(ListBox)root.FindName("Chats");var selectedRow=Nodes(chatList).OfType<ListBoxItem>().First(r=>r.DataContext==a);selectedRow.IsSelected=false;Pump(160);selectedRow.IsSelected=true;var selectionBorder=(Border)selectedRow.Template.FindName("B",selectedRow);var firstColor=((SolidColorBrush)selectionBorder.Background).Color;var selectedColor=((SolidColorBrush)root.Resources["SidebarSelection"]).Color;Pump(180);
  Check(firstColor!=selectedColor&&((SolidColorBrush)selectionBorder.Background).Color==selectedColor,"La selezione della chat passa gradualmente al colore finale e non resta attiva dopo il clic");
  Seek(350);Layout(root);Capture(root,"dark");store.Data.Appearance.Mode="Light";Call(w,"ApplyAppearance");Layout(root);Capture(root,"light");
  store.Data.Appearance.ReduceMotion=true;Call(w,"ApplyAppearance");composer.Text="Uno\nDue\nTre\nQuattro";Layout(root);Check(frame.ActualHeight>single+30,"Riduci animazioni applica subito l'altezza del composer");
  Layout(root,490,390);Capture(root,"narrow");var composerBounds=frame.TransformToAncestor(root).TransformBounds(new Rect(frame.RenderSize));Check(composerBounds.Right<=root.ActualWidth+.5&&composerBounds.Bottom<=root.ActualHeight+.5,"Il composer resta contenuto anche nella finestra minima");
  var running=(IDictionary)typeof(UiMotion).GetField("clocks",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);Seek(350);Check(running.Count==0,"Le transizioni non lasciano clock attivi dopo il completamento");
  Check(!w.IsVisible,"Tutte le interazioni verificate senza aprire Nota sul desktop");Console.WriteLine("FLOW CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{forced.SetValue(null,null);}}
}
