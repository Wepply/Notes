using System;using System.IO;using System.Linq;using System.Reflection;using System.Collections;using System.Collections.Generic;using System.Runtime.InteropServices;using System.Windows;using System.Windows.Controls;using System.Windows.Controls.Primitives;using System.Windows.Interop;using System.Windows.Media;using System.Windows.Media.Animation;using System.Windows.Media.Imaging;using System.Windows.Threading;using Nota;
class DesktopCheck {
 class ProbeWindow:MainWindow {
  public int Activations,Shared;public Window ActivatedWindow;public ShareContent Packet;
  public ProbeWindow(Store s):base(s){}
  protected override void ActivateDesktopWindow(Window window){Activations++;ActivatedWindow=window;}
  protected override System.Threading.Tasks.Task SendToCodex(ShareContent content){Shared++;Packet=content;return System.Threading.Tasks.Task.FromResult(0);}
 }
 static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(MainWindow w,string name,params object[] args){return typeof(MainWindow).GetMethod(name,Private).Invoke(w,args);}
 static T Field<T>(MainWindow w,string name){return (T)typeof(MainWindow).GetField(name,Private).GetValue(w);}
 static IEnumerable<DependencyObject> Nodes(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var n in Nodes(c))yield return n;}}
 static void Check(bool good,string message){if(!good)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=delegate{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
 static void Layout(Grid root,int width=400,int height=360){root.Measure(new Size(width,height));root.Arrange(new Rect(0,0,width,height));root.UpdateLayout();root.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ContextIdle);root.UpdateLayout();}
 static void Seek(int ms){var dict=(IDictionary)typeof(UiMotion).GetField("clocks",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);var clocks=dict.Values.Cast<AnimationClock>().ToList();foreach(var c in clocks)c.Controller.Pause();Pump(25);foreach(var c in clocks)c.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(ms),TimeSeekOrigin.BeginTime);if(ms>=300)foreach(var c in clocks)c.Controller.Resume();Pump(25);}
 static RenderTargetBitmap Capture(Grid root,string name){var b=new RenderTargetBitmap(400,360,96,96,PixelFormats.Pbgra32);b.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-desktop-"+name+".png")))png.Save(f);return b;}
 static byte Alpha(RenderTargetBitmap bitmap,int x,int y){var pixel=new byte[4];bitmap.CopyPixels(new Int32Rect(x,y,1,1),pixel,4,0);return pixel[3];}
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 [STAThread] static int Main(){var forced=typeof(UiMotion).GetField("preferenceOverride",BindingFlags.Static|BindingFlags.NonPublic);ProbeWindow w=null;try{
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};forced.SetValue(null,false);
  var folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"desktop-qa-"+Guid.NewGuid().ToString("N"));var s=new Store(folder);var c=s.Data.Chats[0];c.Name="Idee";
  for(int i=0;i<18;i++)c.Entries.Add(new Entry{Text=i==17?"Un pensiero al volo, sempre a portata di mano.":"Appunto "+(i+1)+": una piccola idea da ricordare.",Created=DateTime.UtcNow.AddMinutes(i-18),IsLeft=i%4==0});
  using(var bitmap=new System.Drawing.Bitmap(120,60)){using(var g=System.Drawing.Graphics.FromImage(bitmap))g.Clear(System.Drawing.Color.SlateBlue);bitmap.Save(s.ImagePath("fixture.png"),System.Drawing.Imaging.ImageFormat.Png);}
  var last=c.Entries.Last();last.Images.Add("fixture.png");last.Quote=Quote.From(c.Entries[2]);last.Done=true;var second=s.AddChat("Lavoro");second.Entries.Add(new Entry{Text="La mia seconda chat."});s.Data.Selected=c.Id;s.Save();
  s.Data.Preferences.Integrations["codex"].Enabled=true;s.Data.Preferences.Integrations["teams"].Enabled=true;w=new ProbeWindow(s);var root=(Grid)w.Content;Layout(root,900,680);Call(w,"ApplyPreset","blue");
  var composer=(TextBox)root.FindName("Composer");composer.Text="La mia bozza";composer.CaretIndex=4;bool sidebar=s.Data.SidebarCollapsed;double width=w.Width,height=w.Height;
  var source=((ListBox)root.FindName("Entries")).ItemsSource;Call(w,"EnterDesktopMode",false);Call(w,"FocusDesktop",false);Layout(root);
  var host=Field<Window>(w,"desktopWindow");var area=(Border)root.FindName("ComposerArea");var timeline=(Grid)root.FindName("TimelineViewport");var restore=(Button)root.FindName("RestoreDesktop");
  Check(w.IsDesktopMode&&!w.IsChatLocked&&host.Topmost&&host.AllowsTransparency&&host.WindowStyle==WindowStyle.None&&!host.ShowInTaskbar,"Modalità desktop separata dal lucchetto, trasparente e sempre in primo piano");
  Check(w.Content==null&&ReferenceEquals(host.Content,root)&&ReferenceEquals(source,((ListBox)root.FindName("Entries")).ItemsSource),"La stessa chat viene trasferita senza duplicare elenco, immagini o dati");
  Check(composer.Text=="La mia bozza"&&composer.CaretIndex==4,"Entrare nella modalità desktop conserva testo e cursore della bozza");
  Check(root.Background==null&&root.RowDefinitions[0].Height.Value==0&&root.ColumnDefinitions[0].Width.Value==0&&s.Data.SidebarCollapsed==sidebar,"Sfondo, barra titolo e sidebar spariscono senza alterare la preferenza salvata");
  Check(restore.Visibility==Visibility.Visible&&restore.TranslatePoint(new Point(),root).X<composer.TranslatePoint(new Point(),root).X,"Il pulsante di ritorno è a sinistra della casella di testo");
  Check(ReferenceEquals(Call(w,"DialogOwner"),host),"Dialoghi e selettori appartengono alla finestra desktop attiva");
  var menu=(ContextMenu)Call(w,"BuildDesktopMenu");Check(menu.Items.OfType<MenuItem>().Count()==5&&menu.Items.OfType<MenuItem>().All(i=>i.Icon!=null),"Chat, ricerca, aspetto, opzioni e ritorno restano raggiungibili dal menu compatto");
  var chatMenu=(ContextMenu)Call(w,"BuildDesktopChats");Check(chatMenu.Items.OfType<MenuItem>().Count()==3,"Il selettore conserva tutte le chat e la creazione di nuove chat");
  var entries=(ListBox)root.FindName("Entries");var scroll=Nodes(entries).OfType<ScrollViewer>().First();scroll.ScrollToVerticalOffset(60);Layout(root);double offset=scroll.VerticalOffset;Check(offset>0&&scroll.ScrollableHeight>offset,"La chat desktop resta scorribile");
  forced.SetValue(null,true);Call(w,"RestDesktop");Seek(0);Check(timeline.Opacity>.99,"Il fade parte dall'opacità corrente");Seek(50);Check(timeline.Opacity>0&&timeline.Opacity<1,"Il fade rapido dei messaggi ha un fotogramma intermedio");Seek(350);
  Check(timeline.Opacity==0&&!timeline.IsHitTestVisible&&area.Opacity>.6&&area.Opacity<.75,"A riposo i messaggi spariscono e il campo rimane visibile e semitrasparente");
  var idle=Capture(root,"idle");Check(Alpha(idle,200,40)==0&&((Grid)root.FindName("ChatBody")).Background==null,"L'area nascosta è realmente trasparente e non ha un rettangolo opaco");
  Call(w,"SetDesktopHover",true);Seek(350);Check(timeline.Opacity==1&&area.Opacity==1,"Passare sul campo ripristina l'opacità della chat");
  Call(w,"SetDesktopHover",false);Call(w,"HoldDesktop",true);Call(w,"EvaluateDesktopVisibility");Seek(350);Check(timeline.Opacity==1,"I menu aperti mantengono leggibili i messaggi anche fuori hover");Call(w,"HoldDesktop",false);Call(w,"EvaluateDesktopVisibility");Seek(350);
  Call(w,"Toggle");Seek(350);Check(w.Activations==1&&w.ActivatedWindow==host&&timeline.Opacity==1&&w.IsDesktopMode,"Doppio Ctrl destro indirizza il focus alla mini chat senza nasconderla");Call(w,"Toggle");Check(w.Activations==2&&w.IsDesktopMode,"Ripetere la scorciatoia mantiene la modalità desktop");
  Call(w,"ActOnEntry","codex",last);Check(w.Shared==1&&w.Packet.Text.StartsWith("FATTO |")&&w.Packet.Text.Contains(last.Quote.Text)&&w.Packet.Files.Count==1,"Condivisione desktop conserva citazione, testo completato e immagine senza invii reali");
  Call(w,"ActOnEntry","quote",last);composer.Text="Una nuova nota dalla mini chat.";var added=(Entry)Call(w,"Submit");Layout(root);Seek(350);Check(added.Quote!=null&&c.Entries.Contains(added),"Invio e citazione funzionano nella stessa chat desktop");
  Call(w,"StartSelection",last);Layout(root);Seek(350);Check(area.Visibility==Visibility.Visible&&((Border)root.FindName("SelectionArea")).Visibility==Visibility.Visible,"Anche la selezione multipla mantiene visibile la casella di testo");Call(w,"SetSelectedDone",false);Layout(root);Check(!last.Done,"Le azioni collettive restano operative nella mini chat");
  var pending=Field<List<string>>(w,"pending");pending.AddRange(Enumerable.Repeat("fixture.png",13));Call(w,"RenderPending");Call(w,"ActOnEntry","quote",last);composer.Text=string.Join("\n",Enumerable.Repeat("Una riga della bozza",10));Call(w,"StartSelection",last);Layout(root);Seek(350);
  Check(area.TransformToAncestor(root).TransformBounds(new Rect(area.RenderSize)).Bottom<=root.ActualHeight+.5&&((ScrollViewer)root.FindName("PendingImagesViewport")).ActualHeight<=60,"Input lungo e molti allegati restano contenuti anche durante la selezione multipla");
  Call(w,"EndSelection");pending.Clear();composer.Clear();c.DraftQuote=null;Call(w,"RenderReply");Call(w,"RenderPending");
  Call(w,"Switch",second);Layout(root);Check(entries.Items.Count==1&&((Entry)entries.Items[0])==second.Entries[0],"Cambiare chat nel desktop riusa la stessa vista");Check(Math.Abs(entries.TranslatePoint(new Point(),timeline).Y+entries.ActualHeight-timeline.ActualHeight)<1,"Le chat brevi rimangono appoggiate sopra il campo di scrittura");Call(w,"Switch",c);Layout(root);Seek(350);Capture(root,"active");
  var physical=WindowSupport.DesktopBounds(new Rect(-1920,0,1920,1040),1.5);Check(physical.Right==-18&&physical.Bottom==1022&&physical.Width==600&&physical.Height==540,"Posizionamento sopra la taskbar corretto su monitor secondario e DPI 150%");
  var narrow=WindowSupport.DesktopBounds(new Rect(48,0,752,560),1);Check(narrow.Left>=48&&narrow.Right<800&&narrow.Bottom<560,"Il posizionamento rispetta anche la barra laterale e l'area di lavoro piccola");
  var hwnd=new WindowInteropHelper(host).EnsureHandle();Check(hwnd!=IntPtr.Zero&&(GetWindowLong(hwnd,-20)&0x80000)!=0&&!host.IsVisible,"La finestra nativa usa trasparenza per pixel senza essere mostrata sul desktop");
  s.Data.Appearance.Mode="Light";Call(w,"ApplyAppearance");Layout(root);Seek(350);Capture(root,"light");Check(((SolidColorBrush)area.Background).Color.A<255,"Cambiare tema conserva la trasparenza del composer");
  s.Data.Appearance.ReduceMotion=true;Call(w,"ApplyAppearance");Call(w,"RestDesktop");Check(timeline.Opacity==0&&Math.Abs(area.Opacity-.68)<.01,"Riduci animazioni applica subito lo stato di riposo desktop");
  composer.Text="Bozza al ritorno";Call(w,"ExitDesktopMode",false);Layout(root,900,680);
  Check(!w.IsDesktopMode&&ReferenceEquals(w.Content,root)&&root.Background!=null&&root.RowDefinitions[0].Height.Value==54&&area.Opacity==1&&timeline.Opacity==1,"Uscire ripristina la finestra normale senza trasparenze residue");
  Check(w.Width==width&&w.Height==height&&s.Data.SidebarCollapsed==sidebar&&composer.Text=="Bozza al ritorno","Ritorno conserva dimensioni, sidebar e contenuto in scrittura");
  Call(w,"ToggleChatLock");Call(w,"EnterDesktopMode",false);Call(w,"FocusDesktop",false);Layout(root);Check(w.IsDesktopMode&&!w.IsChatLocked,"Entrando dal lucchetto le due modalità rimangono distinte");Call(w,"ExitDesktopMode",false);Layout(root,900,680);
  Call(w,"SafeSaveDraft");var reopened=new Store(folder);Check(reopened.Data.Chats.First(x=>x.Id==c.Id).Draft=="Bozza al ritorno"&&reopened.Data.Chats.First(x=>x.Id==c.Id).Entries.Count==c.Entries.Count,"Il passaggio tra modalità non perde bozze o messaggi salvati");
  Check(!w.IsVisible&&!host.IsVisible&&!menu.IsOpen,"Verifiche complete senza aprire interfacce o usare il mouse del PC");Console.WriteLine("DESKTOP CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(w!=null&&w.IsDesktopMode)Call(w,"ExitDesktopMode",false);forced.SetValue(null,null);}}
}
