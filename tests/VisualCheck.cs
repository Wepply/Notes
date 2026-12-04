using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Nota;
class VisualCheck {
 [STAThread] static int Main() {
  try {
   var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
   var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"visual-qa-"+Guid.NewGuid().ToString("N"));
   var s=new Store(dir);var c=s.Data.Chats[0];c.Name="Appunti";
   c.Entries.Add(new Entry {Text="Un pensiero da tenere a portata di mano.",Created=DateTime.Today.AddHours(10).ToUniversalTime()});
   c.Entries.Add(new Entry {Text="E una seconda nota, con il suo spazio.",Created=DateTime.Today.AddHours(10).AddMinutes(1).ToUniversalTime()});
   c.Entries.Add(new Entry {Text="Un altro punto di vista. Doppio Invio e il messaggio cambia lato, con un colore diverso.",IsLeft=true,Created=DateTime.Today.AddHours(10).AddMinutes(2).ToUniversalTime()});
   using(var bitmap=new System.Drawing.Bitmap(200,80)) {using(var g=System.Drawing.Graphics.FromImage(bitmap)){g.Clear(System.Drawing.Color.SlateBlue);} bitmap.Save(s.ImagePath("fixture.png"),System.Drawing.Imaging.ImageFormat.Png);}
   c.Entries[2].Images.Add("fixture.png");s.Save();
   var w=new MainWindow(s); var root=(Grid)w.Content;
   Render(root,800,640,"dark");
   Check(c.Entries[0].ShowTime==false && c.Entries[1].ShowTime && c.Entries[2].ShowTime,"Orari raggruppati per lato dopo costruzione della UI");
   var items=(ListBox)root.FindName("Entries");var box=(ListBoxItem)items.ItemContainerGenerator.ContainerFromIndex(2);
   Check(box!=null,"Bubble sinistra renderizzata");
   var borders=Descendants(box).OfType<Border>().Where(b=>b.Name=="Bubble").ToList();
   Check(borders.Count==1 && ((FrameworkElement)borders[0].Parent).HorizontalAlignment==HorizontalAlignment.Left,"Allineamento sinistro effettivo della bubble");
   Check(w.WindowStyle==WindowStyle.None && System.Windows.Shell.WindowChrome.GetWindowChrome(w).CaptionHeight==54,"Chrome integrato senza barra titolo nativa");
   s.Data.Appearance.Mode="Light";typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   Render(root,800,640,"light");
   Check(((SolidColorBrush)root.Resources["AppBg"]).Color.ToString()=="#FFF7F7F8","Tema chiaro applicato alle risorse");
   s.Data.SidebarCollapsed=true;typeof(MainWindow).GetMethod("ApplySidebar",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   Render(root,490,390,"narrow");
   Check(root.ColumnDefinitions[0].Width.Value==0,"Sidebar chiusa nel layout compatto");
   var scroll=Descendants(items).OfType<ScrollViewer>().First();
   var scrollbar=Descendants(items).OfType<System.Windows.Controls.Primitives.ScrollBar>().First(b=>b.Orientation==Orientation.Vertical);
   var track=(System.Windows.Controls.Primitives.Track)scrollbar.Template.FindName("PART_Track",scrollbar);
   scroll.ScrollToTop();root.Dispatcher.Invoke(new Action(()=>root.UpdateLayout()),System.Windows.Threading.DispatcherPriority.Background);
   double offset=scroll.VerticalOffset;
   ((System.Windows.Input.RoutedCommand)track.IncreaseRepeatButton.Command).Execute(null,track.IncreaseRepeatButton);
   root.Dispatcher.Invoke(new Action(()=>root.UpdateLayout()),System.Windows.Threading.DispatcherPriority.Background);
   Check(scroll.VerticalOffset>offset,"Clic sulla pista della scrollbar scorre i messaggi");
   scroll.ScrollToTop();root.Dispatcher.Invoke(new Action(()=>root.UpdateLayout()),System.Windows.Threading.DispatcherPriority.Background);
   track.Thumb.RaiseEvent(new System.Windows.Controls.Primitives.DragStartedEventArgs(0,0) {RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragStartedEvent});
   track.Thumb.RaiseEvent(new System.Windows.Controls.Primitives.DragDeltaEventArgs(0,40) {RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragDeltaEvent});
   track.Thumb.RaiseEvent(new System.Windows.Controls.Primitives.DragCompletedEventArgs(0,40,false) {RoutedEvent=System.Windows.Controls.Primitives.Thumb.DragCompletedEvent});
   root.Dispatcher.Invoke(new Action(()=>root.UpdateLayout()),System.Windows.Threading.DispatcherPriority.Background);
   Console.WriteLine("SCROLL offset="+scroll.VerticalOffset+" max="+scrollbar.Maximum+" viewport="+scrollbar.ViewportSize+" delta40="+track.ValueFromDistance(0,40));
   Check(scroll.VerticalOffset>0,"Trascinamento del cursore collegato allo scorrimento");
   var editor=(TextBox)root.FindName("Composer");editor.Text="Test doppio Invio reale";
   var handler=typeof(MainWindow).GetMethod("ComposerKey",BindingFlags.NonPublic|BindingFlags.Instance);
   using(var input=new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Nota test input") {Width=0,Height=0,WindowStyle=0})) {
    int count=c.Entries.Count;
    handler.Invoke(w,new object[]{editor,new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,input,0,System.Windows.Input.Key.Enter) {RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent}});
    Check(c.Entries.Count==count+1 && !c.Entries.Last().IsLeft,"Primo Invio crea un messaggio a destra");
    handler.Invoke(w,new object[]{editor,new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,input,1,System.Windows.Input.Key.Enter) {RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent}});
    Check(c.Entries.Count==count+1 && c.Entries.Last().IsLeft && new Store(dir).Data.Chats[0].Entries.Last().IsLeft,"Secondo Invio sposta lo stesso messaggio a sinistra e persiste il lato");
   }
   s.Data.Appearance.Mode="Dark";typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   var settings=(Window)typeof(MainWindow).GetMethod("BuildAppearanceWindow",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   Render((Grid)settings.Content,700,650,"appearance");
   var light=Descendants((Grid)settings.Content).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Chiaro");light.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(s.Data.Appearance.Mode=="Light","Selettore tema aggiorna l'anteprima");
   settings.Close();Check(s.Data.Appearance.Mode=="Dark","Annullare l'aspetto ripristina il tema precedente");
   var notice=w.BuildNotice("Elimina chat","Eliminare «Appunti» e le sue 4 note?\nPuoi annullare l'ultima eliminazione.","Elimina");
   Render((Grid)notice.Content,450,240,"confirm-dark");
   var cancelNotice=Descendants((Grid)notice.Content).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Annulla");
   Check(cancelNotice.IsDefault,"Conferma distruttiva: Invio predefinito su Annulla");cancelNotice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(!notice.Accepted,"Annulla chiude senza confermare l'eliminazione");
   var accepted=w.BuildNotice("Elimina chat","Conferma di prova","Elimina");
   DescendantsAfterLayout(accepted).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Elimina").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(accepted.Accepted,"Solo il pulsante Elimina conferma l'azione");
   s.Data.Appearance.Mode="Light";typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   var lightNotice=w.BuildNotice("Operazione non riuscita","Il file selezionato non è un'immagine supportata.");Render((Grid)lightNotice.Content,450,240,"notice-light");lightNotice.Close();
   s.Data.Appearance.Mode="Dark";typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   var colors=w.BuildColorPicker("#5482FF");Render((Grid)colors.Content,420,420,"color-picker");
   var colorText=Descendants((Grid)colors.Content).OfType<TextBox>().Single();var use=Descendants((Grid)colors.Content).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Usa colore");
   colorText.Text="#ZZZZZZ";Check(!use.IsEnabled,"Colore non valido blocca la conferma");colorText.Text="#69BAB4";use.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(colors.Accepted&&(string)colors.Result=="#69BAB4","Selettore colore restituisce il valore scelto");
   var fixtureDir=Path.Combine(dir,"selezione");Directory.CreateDirectory(fixtureDir);File.Copy(s.ImagePath("fixture.png"),Path.Combine(fixtureDir,"fixture.png"));File.Copy(Path.Combine(fixtureDir,"fixture.png"),Path.Combine(fixtureDir,"seconda.png"));File.WriteAllText(Path.Combine(fixtureDir,"non-immagine.txt"),"fixture");Directory.CreateDirectory(Path.Combine(fixtureDir,"Cartella"));
   var files=w.BuildImagePicker(fixtureDir);for(int wait=0;wait<50&&DescendantsAfterLayout(files).OfType<ListBox>().Single().Items.Count==0;wait++){System.Threading.Thread.Sleep(20);files.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.Background);}Render((Grid)files.Content,650,510,"image-picker");
   var fileList=Descendants((Grid)files.Content).OfType<ListBox>().Single();Check(fileList.Items.Count==3,"Selettore immagini mostra cartelle e immagini, esclude altri file");
   foreach(var item in fileList.Items.Cast<object>().Where(x=>!(bool)x.GetType().GetProperty("Folder").GetValue(x,null)))fileList.SelectedItems.Add(item);
   Descendants((Grid)files.Content).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Aggiungi immagini (2)").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(files.Accepted&&((string[])files.Result).Length==2,"Selettore immagini mantiene la selezione multipla");
   s.Data.Appearance.LogoMode="Custom";s.Data.Appearance.LogoColor="#5482FF";s.Data.Appearance.LogoSecondaryColor="#F2C879";s.Data.Appearance.LogoBackground=true;
   typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   var logo=(DrawingImage)root.Resources["BrandLogo"];var drawings=((DrawingGroup)logo.Drawing).Children.Cast<GeometryDrawing>().ToList();
   Check(drawings.Count==4&&((SolidColorBrush)drawings[1].Brush).Color.ToString()=="#FF5482FF"&&((SolidColorBrush)drawings[2].Brush).Color.ToString()=="#FFF2C879"&&((SolidColorBrush)drawings[3].Brush).Color.ToString()=="#FFA3A5BC"&&((SolidColorBrush)drawings[0].Brush).Color.ToString()=="#FF1A1A1A","Nuovo logo con due colori indipendenti, sovrapposizione miscelata e sfondo invariato");
   Render(root,800,640,"logo-custom");
   var logoSettings=(Window)typeof(MainWindow).GetMethod("BuildAppearanceWindow",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(w,null);
   Render((Grid)logoSettings.Content,700,650,"logo-settings");
   Descendants((Grid)logoSettings.Content).OfType<ScrollViewer>().First().ScrollToBottom();logoSettings.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.Background);Render((Grid)logoSettings.Content,700,650,"logo-settings");logoSettings.Close();
   var locations=w.BuildLocations();Render((Grid)locations.Content,600,420,"locations");
   var paths=Descendants((Grid)locations.Content).OfType<TextBox>().ToList();Check(paths.Count==2&&paths.Any(p=>p.Text==s.Root),"Cartelle app e dati configurabili separatamente");locations.Close();
   var folders=w.BuildFolderPicker(dir);Render((Grid)folders.Content,640,470,"folder-picker");
   var folderList=Descendants((Grid)folders.Content).OfType<ListBox>().Single();Check(folderList.Items.Cast<DirectoryInfo>().All(d=>Directory.Exists(d.FullName)),"Selettore cartelle mostra solo directory");
   var destination=Path.Combine(dir,"nuova-cartella");Descendants((Grid)folders.Content).OfType<TextBox>().Single().Text=destination;
   Descendants((Grid)folders.Content).OfType<Button>().First(b=>Convert.ToString(b.Content)=="Usa cartella").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Check(folders.Accepted&&(string)folders.Result==destination&&!Directory.Exists(destination),"Scelta di una cartella nuova senza crearla prima di Applica");
   Console.WriteLine("VISUAL CHECK PASSED"); return 0;
  } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
 }
 static void Render(Grid root,int width,int height,string name){
  root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();
  root.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.Background);root.UpdateLayout();
  var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);image.Render(root);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-"+name+".png")))png.Save(f);
 }
 static System.Collections.Generic.IEnumerable<DependencyObject> DescendantsAfterLayout(Window w){var root=(Grid)w.Content;root.Measure(new Size(w.Width,w.Height));root.Arrange(new Rect(0,0,w.Width,w.Height));root.UpdateLayout();return Descendants(root);}
 static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root){for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var c=VisualTreeHelper.GetChild(root,i);yield return c;foreach(var d in Descendants(c))yield return d;}}
 static void Check(bool value,string message){if(!value)throw new Exception(message);Console.WriteLine("PASS "+message);}
}
