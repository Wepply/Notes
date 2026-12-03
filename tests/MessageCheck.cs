using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Nota;
class MessageCheck {
 class RecordingWindow : MainWindow {
  public ShareContent Sent;public int SendCount,ClaudeCount,PickerCalls,PickedCount;
  public RecordingWindow(Store store):base(store){}
  protected override System.Threading.Tasks.Task SendToCodex(ShareContent content){Sent=content;SendCount++;return System.Threading.Tasks.Task.FromResult(true);}
  protected override System.Threading.Tasks.Task SendToClaude(ShareContent content){Sent=content;ClaudeCount++;return System.Threading.Tasks.Task.FromResult(true);}
  protected override string PickShareDestination(int count){PickerCalls++;PickedCount=count;return "codex";}
 }
 static MainWindow w; static Grid root; static ListBox entries;
 static object Call(string name,params object[] args){return typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(w,args);}
 static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS "+name);}
 static IEnumerable<DependencyObject> Children(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var d in Children(c))yield return d;}}
 static void Layout(int width,int height){root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();root.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.Background);root.UpdateLayout();}
 static ListBoxItem Row(Entry n){entries.ScrollIntoView(n);Layout(800,700);return (ListBoxItem)entries.ItemContainerGenerator.ContainerFromItem(n);}
 static ButtonBase Action(Entry n,string tag){return Children(Row(n)).OfType<ButtonBase>().First(b=>Convert.ToString(b.Tag)==tag);}
 static void Click(ButtonBase b){b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));Layout(800,700);}
 static bool HitContains(Point point,DependencyObject target){var result=VisualTreeHelper.HitTest(root,point);for(var node=result==null?null:result.VisualHit;node!=null;node=VisualTreeHelper.GetParent(node))if(node==target)return true;return false;}
 static void Capture(string name){var image=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,PixelFormats.Pbgra32);image.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-messages-"+name+".png")))png.Save(f);}
 [STAThread] static int Main(){try{
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
  string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"message-qa-"+Guid.NewGuid().ToString("N"));
  var store=new Store(folder);store.Data.Preferences.Integrations["codex"].Enabled=true;store.Data.Preferences.Integrations["teams"].Enabled=true;var chat=store.Data.Chats[0];
  var a=store.AddEntry(chat,"Idea.",new string[0]);
  var b=store.AddEntry(chat,"Una seconda nota, ancora da completare.",new string[0]);b.IsLeft=true;
  using(var image=new System.Drawing.Bitmap(160,80)){using(var g=System.Drawing.Graphics.FromImage(image)){g.Clear(System.Drawing.Color.SlateBlue);}image.Save(store.ImagePath("prova.png"),System.Drawing.Imaging.ImageFormat.Png);}
  var c=store.AddEntry(chat,"Una nota con immagine.",new[]{"prova.png"});store.Save();
  w=new RecordingWindow(store);root=(Grid)w.Content;entries=(ListBox)root.FindName("Entries");Layout(800,700);
  Check(!w.IsVisible,"I controlli sono verificati senza aprire finestre");
  Check(Children(Row(a)).OfType<CheckBox>().All(x=>x.Visibility==Visibility.Collapsed),"Nessuna checkbox permanente nella bubble");
  var shortBubble=Children(Row(a)).OfType<Border>().Single(x=>x.Name=="Bubble");double shortWidth=shortBubble.ActualWidth;Check(shortWidth<120,"La bubble corta segue il testo");a.ActionsOpen=true;Layout(800,700);Check(Math.Abs(shortBubble.ActualWidth-shortWidth)<1,"Aprire le azioni non allarga la bubble");
  var toolbar=Children(Row(a)).OfType<Border>().Single(x=>x.Name=="Actions");
  var shareFlyout=Children(toolbar).OfType<Border>().Single(x=>x.Name=="ShareManyFlyout");
  Check(toolbar.Visibility==Visibility.Visible&&Children(toolbar).OfType<Button>().Count(x=>x.Visibility!=Visibility.Collapsed)==7&&shareFlyout.Visibility==Visibility.Collapsed,"Sei azioni principali e condivisione multipla nascosta finché non si passa sulla freccia");
  Check(Children(toolbar).OfType<Button>().Where(x=>Convert.ToString(x.Tag)!="share-many"&&x.Visibility!=Visibility.Collapsed).All(x=>x.Template.FindName("ButtonBody",x)!=null),"Tutti i pulsanti delle bubble usano il tema di Nota");
  var target=Action(a,"edit");Point point=target.TranslatePoint(new Point(target.ActualWidth/2,target.ActualHeight/2),root);var hitResult=VisualTreeHelper.HitTest(root,point);var hit=hitResult==null?null:hitResult.VisualHit;bool found=false;while(hit!=null){if(hit==target){found=true;break;}hit=VisualTreeHelper.GetParent(hit);}Check(found,"La barra flottante riceve i clic sopra la bubble");
  Capture("actions");
  var blossom=Children(Action(a,"codex")).OfType<Image>().Single();Check(blossom.Source is DrawingImage,"Il pulsante Codex usa il blossom vettoriale");
  bool unclipped=true;for(FrameworkElement element=blossom;element!=null;element=VisualTreeHelper.GetParent(element) as FrameworkElement){var clip=LayoutInformation.GetLayoutClip(element);if(clip!=null&&!clip.Bounds.Contains(blossom.TransformToAncestor(element).TransformBounds(new Rect(blossom.RenderSize))))unclipped=false;if(element is Button)break;}Check(unclipped,"Il blossom resta interamente visibile dentro il pulsante hover");
  Click(Action(a,"codex"));var recording=(RecordingWindow)w;Check(recording.SendCount==1&&recording.Sent.Text==a.Text&&recording.Sent.Files.Count==0,"Il pulsante hover invia solo quel messaggio direttamente, senza selettore o app reali");
  var share=Action(a,"share");Check(HitContains(share.TranslatePoint(new Point(share.ActualWidth/2,share.ActualHeight/2),root),share),"La freccia principale resta cliccabile");
  Click(share);Check(recording.SendCount==2&&recording.PickerCalls==1&&recording.PickedCount==1&&recording.Sent.Text==a.Text,"Clic su Condividi sceglie l'app per un solo messaggio senza menu intermedio");
  shareFlyout.Visibility=Visibility.Visible;Layout(800,700);Capture("share-hover");var many=Action(a,"share-many");var shareGroup=Children(Row(a)).OfType<Grid>().Single(x=>x.Name=="ShareAction");
  Check(many.TranslatePoint(new Point(0,many.ActualHeight),root).Y<share.TranslatePoint(new Point(),root).Y&&HitContains(many.TranslatePoint(new Point(many.ActualWidth/2,many.ActualHeight/2),root),many),"Il pulsante con due frecce è cliccabile sopra la freccia principale");
  Check(HitContains(share.TranslatePoint(new Point(share.ActualWidth/2,-3),root),shareGroup),"L'area tra le due icone mantiene il passaggio del mouse senza chiudersi");
  Click(many);shareFlyout.ClearValue(UIElement.VisibilityProperty);Check(a.IsSelected&&a.IsSelecting&&recording.PickerCalls==1&&recording.SendCount==2,"Due frecce apre la selezione multipla prima di scegliere l'app");
  Click(Action(b,"select"));Click((Button)root.FindName("SelectedShare"));Check(recording.PickerCalls==2&&recording.PickedCount==2&&recording.SendCount==3&&recording.Sent.Text.Contains(a.Text)&&recording.Sent.Text.Contains(b.Text)&&!recording.Sent.Text.Contains(c.Text),"Dopo la selezione, Condividi sceglie l'app per i soli messaggi scelti");
  a.ActionsOpen=false;Layout(800,700);Check(toolbar.Visibility==Visibility.Collapsed,"La barra si richiude quando termina l'interazione");
  Click(Action(a,"quote"));Check(chat.DraftQuote!=null&&chat.DraftQuote.EntryId==a.Id,"Citazione aggiunta alla bozza dal pulsante");
  ((TextBox)root.FindName("Composer")).Text="Rispondo al pensiero precedente.";Call("Submit");Layout(800,700);var quoted=chat.Entries.Last();
  Check(quoted.Quote!=null&&quoted.Quote.Text==a.Text&&chat.DraftQuote==null,"Invio conserva la citazione e pulisce il composer");
  Check(new Store(folder).Data.Chats[0].Entries.Last().Quote.EntryId==a.Id,"Citazione presente dopo riapertura dell'archivio");
  quoted.ActionsOpen=true;Capture("quote");quoted.ActionsOpen=false;
  Call("ActOnEntry","pin",a);Layout(800,700);Check(a.Pinned&&((Button)root.FindName("PinnedMessages")).Visibility==Visibility.Visible,"Messaggio fissato raggiungibile dall'intestazione");
  Call("StartSelection",a);Click(Action(b,"select"));Check(a.IsSelected&&b.IsSelected&&!c.IsSelected,"Selezione multipla tramite checkbox esterne");
  var border=Children(Row(a)).OfType<Border>().Single(x=>x.Name=="Bubble");Check(object.ReferenceEquals(border.BorderBrush,root.Resources["Accent"]),"La selezione evidenzia solo le bubble selezionate");
  Check(((Border)root.FindName("ComposerArea")).Visibility==Visibility.Collapsed&&((Border)root.FindName("SelectionArea")).Visibility==Visibility.Visible,"Azioni collettive al posto del composer durante la selezione");
  Capture("selection");Layout(490,390);Capture("compact");var scroll=Children(entries).OfType<ScrollViewer>().First();Check(Children(entries).OfType<ListBoxItem>().All(x=>x.ActualWidth<=scroll.ViewportWidth),"Bubble e immagini rimangono nella larghezza visibile");
  var selectedBar=(Border)root.FindName("SelectionArea");var bounds=selectedBar.TransformToAncestor(root).TransformBounds(new Rect(selectedBar.RenderSize));Check(bounds.Right<=491&&bounds.Bottom<=391,"Selezione multipla contenuta anche nel layout minimo");
  Click((Button)root.FindName("SelectedDone"));Check(a.Done&&b.Done&&!c.Done&&!a.IsSelecting,"Fatto applicato solo ai messaggi selezionati");
  Call("StartSelection",a);Click((Button)root.FindName("SelectedTodo"));Check(!a.Done&&b.Done,"Da fare applicato solo ai messaggi selezionati");
  Call("StartSelection",b);Call("ActOnEntry","select",c);int beforeMulti=recording.SendCount;Click((Button)root.FindName("SelectedCodex"));Check(recording.SendCount==beforeMulti+1&&recording.Sent.Text.Contains(b.Text)&&recording.Sent.Text.Contains(c.Text)&&!recording.Sent.Text.Contains(a.Text)&&recording.Sent.Files.SequenceEqual(new[]{store.ImagePath("prova.png")}),"Codex multiplo invia solo i messaggi selezionati e le loro immagini");
  Call("StartSelection",b);Call("ActOnEntry","select",b);Check(!((Button)root.FindName("SelectedCodex")).IsEnabled,"Codex multiplo disabilitato senza messaggi selezionati");Call("EndSelection");
  var menu=(ContextMenu)Call("BuildEntryMenu",a);Check(menu.Items.Cast<MenuItem>().All(m=>m.Icon is System.Windows.Shapes.Path),"Tutte le operazioni del menu messaggio hanno un'icona vettoriale");
  menu.Visibility=Visibility.Visible;menu.Measure(new Size(280,250));menu.Arrange(new Rect(new Point(),menu.DesiredSize));menu.UpdateLayout();
  var iconHosts=Children(menu).OfType<ContentPresenter>().Where(p=>p.Name=="MenuIcon").ToList();Check(iconHosts.Count==5&&iconHosts.All(p=>p.Visibility==Visibility.Visible&&p.ActualWidth==16),"Le icone sono renderizzate accanto a tutte le cinque operazioni");
  var menuImage=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);menuImage.Render(menu);var menuPng=new PngBitmapEncoder();menuPng.Frames.Add(BitmapFrame.Create(menuImage));using(var file=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-message-menu.png")))menuPng.Save(file);
  Check(!menu.IsOpen,"Menu verificato fuori schermo senza aprire popup");
  Call("StartSelection",b);Call("ActOnEntry","select",c);Call("DeleteEntries",new List<Entry>{b,c});
  Check(!chat.Entries.Contains(b)&&!chat.Entries.Contains(c)&&chat.Entries.Contains(a),"Eliminazione multipla preserva i messaggi non selezionati");
  store.AddEntry(chat,"Aggiunta dopo l'eliminazione.",new string[0]);Call("UndoDelete");chat=store.Data.Chats.First(x=>x.Id==chat.Id);b=chat.Entries.First(x=>x.Id==b.Id);c=chat.Entries.First(x=>x.Id==c.Id);
  Check(chat.Entries.Any(x=>x.Id==b.Id)&&chat.Entries.Any(x=>x.Id==c.Id)&&chat.Entries.Any(x=>x.Text=="Aggiunta dopo l'eliminazione."),"Annulla ripristina la selezione senza perdere aggiunte successive");
  Call("DeleteEntries",new List<Entry>{a});Check(quoted.Quote.Text==a.Text&&chat.Entries.Contains(quoted),"Citazione conservata dopo la cancellazione dell'originale");
  var content=ShareContent.From(store,chat,new List<Entry>{b,c,quoted});
  Check(content.Text.IndexOf(b.Text)<content.Text.IndexOf(c.Text)&&content.Text.Contains("> "+a.Text)&&content.Files.SequenceEqual(new[]{store.ImagePath("prova.png")}),"Condivisione multipla prepara ordine, citazioni e immagini");
  Check(ShareContent.From(store,chat,new List<Entry>{c,c}).Files.Count==1,"Le immagini condivise non vengono duplicate");
  var single=ShareContent.From(store,chat,new List<Entry>{b});Check(single.Text==(b.Done?"FATTO | ":"")+b.Text,"Condivisione singola conserva testo e stato FATTO");
  store.Data.Preferences.Integrations["claude"].Enabled=true;quoted.Done=true;quoted.Images=new List<string>{"prova.png"};Call("ShareEntries",new List<Entry>{quoted},"claude");Check(recording.ClaudeCount==1&&recording.Sent.Text.StartsWith("FATTO |")&&recording.Sent.Text.Contains(quoted.Text)&&recording.Sent.Text.Contains("> "+a.Text)&&recording.Sent.Files.SequenceEqual(new[]{store.ImagePath("prova.png")}),"Claude riceve subito testo, citazione, stato FATTO e immagine attraverso un invio simulato");
  Call("StartSelection",b);var other=store.AddChat("Seconda chat");Call("Switch",other);Check(!b.IsSelected&&!b.IsSelecting&&((Border)root.FindName("ComposerArea")).Visibility==Visibility.Visible,"Cambio chat chiude la selezione");
  Check(!w.IsVisible,"Nessuna finestra o applicazione esterna aperta durante i test");
  Console.WriteLine("MESSAGE CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
