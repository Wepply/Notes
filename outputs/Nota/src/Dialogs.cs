using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;

namespace Nota {
 public class NotaDialog : Window {
  readonly ContentControl body;
  public bool Accepted {get;private set;}
  public object Result {get;set;}
  public UIElement Body {get{return body.Content as UIElement;}set{body.Content=value;}}
  public NotaDialog(string title,ResourceDictionary resources,FontFamily font,ImageSource icon) {
   UiMotion.Register();
   Title=title; FontFamily=font; FontSize=13; Icon=icon; ShowInTaskbar=false;
   WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; WindowStartupLocation=WindowStartupLocation.CenterOwner;
   Resources.MergedDictionaries.Add(resources);
   SetResourceReference(BackgroundProperty,"AppBg");SetResourceReference(ForegroundProperty,"Text");
   WindowChrome.SetWindowChrome(this,new WindowChrome {CaptionHeight=44,ResizeBorderThickness=new Thickness(5),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(10),UseAeroCaptionButtons=false});
   WindowSupport.Attach(this);
   var outer=new Grid(); outer.SetResourceReference(Panel.BackgroundProperty,"AppBg");Content=outer;
   var outline=new Border {BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14)};outline.SetResourceReference(Border.BorderBrushProperty,"Line");outline.SetResourceReference(Border.BackgroundProperty,"AppBg");outer.Children.Add(outline);
   var layout=new Grid {Margin=new Thickness(1)};layout.RowDefinitions.Add(new RowDefinition {Height=new GridLength(43)});layout.RowDefinitions.Add(new RowDefinition());outer.Children.Add(layout);
   var header=new Grid {Margin=new Thickness(16,0,4,0)};header.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});header.ColumnDefinitions.Add(new ColumnDefinition());header.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(38)});layout.Children.Add(header);
   var logo=new Image {Width=18,Height=18,Margin=new Thickness(0,0,9,0)};logo.SetResourceReference(Image.SourceProperty,"BrandLogo");header.Children.Add(logo);
   var caption=new TextBlock {Text=title,FontSize=13,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};Grid.SetColumn(caption,1);header.Children.Add(caption);
   var close=new Button {Content="\uE8BB",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=10,Padding=new Thickness(0),ToolTip="Chiudi"};System.Windows.Automation.AutomationProperties.SetName(close,"Chiudi finestra");Grid.SetColumn(close,2);WindowChrome.SetIsHitTestVisibleInChrome(close,true);header.Children.Add(close);close.Click+=delegate{Close();};
   body=new ContentControl {HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch};Grid.SetRow(body,1);layout.Children.Add(body);
   PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape){e.Handled=true;Close();}};
   Loaded+=delegate{if(UiMotion.Allowed(outer))UiMotion.Enter(outer,0,7,.985,160);};
   bool exiting=false,closeReady=false;
   Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(closeReady||!IsVisible||!UiMotion.Allowed(outer)||Dispatcher.HasShutdownStarted)return;e.Cancel=true;if(exiting)return;exiting=true;IsHitTestVisible=false;UiMotion.Exit(outer,delegate{closeReady=true;Close();});};
  }
  public void Accept(object result) {Result=result;Accepted=true;Close();}
 }
 public partial class MainWindow {
  NotaDialog CreateDialog(string title,double width,double height,bool resize=false) {
   return new NotaDialog(title,root.Resources,FontFamily,Icon) {Width=width,Height=height,MinWidth=Math.Min(width,380),MinHeight=Math.Min(height,200),ResizeMode=resize?ResizeMode.CanResize:ResizeMode.NoResize};
  }
  Window DialogOwner() {var owner=PresentationWindow;return owner.OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.IsVisible)??owner;}
  bool OpenDialog(NotaDialog dialog,Window owner=null) {quickSend.Clear();dialog.Owner=owner??DialogOwner();if(desktopMode)dialog.Loaded+=delegate{WindowSupport.CenterWithinWorkArea(dialog,dialog.Owner);};HoldDesktop(true);try{dialog.ShowDialog();return dialog.Accepted;}finally{HoldDesktop(false);}}
  static Button DialogButton(string label,bool primary=false) {
   var b=new Button {Content=label,Padding=new Thickness(18,8,18,8),MinWidth=86,FontSize=13,Margin=new Thickness(8,0,0,0)};
   b.SetResourceReference(Button.BackgroundProperty,"Surface");b.SetResourceReference(Button.ForegroundProperty,"Text");
   if(primary){b.SetResourceReference(Button.BackgroundProperty,"Accent");b.SetResourceReference(Button.ForegroundProperty,"AccentText");}
   return b;
  }
  public NotaDialog BuildNotice(string title,string message,string confirm=null) {
   var w=CreateDialog("Nota",450,260,true);w.MinHeight=240;w.MaxHeight=Math.Max(260,SystemParameters.WorkArea.Height-80);
   var layout=new Grid {Margin=new Thickness(26,12,26,24)};layout.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});layout.RowDefinitions.Add(new RowDefinition());layout.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});w.Body=layout;
   layout.Children.Add(new TextBlock{Text=title,FontSize=18,FontWeight=FontWeights.SemiBold,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
   var scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(0,0,0,22)};
   scroll.Content=new TextBlock {Text=message,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center,FontSize=13,LineHeight=21};Grid.SetRow(scroll,1);layout.Children.Add(scroll);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};Grid.SetRow(actions,2);layout.Children.Add(actions);
   if(confirm!=null) {var cancel=DialogButton("Annulla");cancel.IsDefault=true;cancel.IsCancel=true;cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);w.Loaded+=delegate{cancel.Focus();};}
   var ok=DialogButton(confirm??"Ho capito",true);ok.IsDefault=confirm==null;ok.Click+=delegate{w.Accept(true);};actions.Children.Add(ok);
   return w;
  }
  void Notice(string title,string message) {OpenDialog(BuildNotice(title,message));}
  bool Confirm(string title,string message,string action) {return OpenDialog(BuildNotice(title,message,action));}

  public NotaDialog BuildColorPicker(string initial) {
   var w=CreateDialog("Scegli colore",420,420);var panel=new StackPanel {Margin=new Thickness(24,10,24,24)};w.Body=panel;
   var preview=new Border {Height=56,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,0,16)};panel.Children.Add(preview);
   var swatches=new WrapPanel {Margin=new Thickness(0,0,0,16)};panel.Children.Add(swatches);
   var sliders=new Slider[3];var values=new TextBlock[3];
   for(int i=0;i<3;i++) {var row=new Grid {Margin=new Thickness(0,0,0,8)};row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(24)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(36)});panel.Children.Add(row);
    row.Children.Add(new TextBlock {Text=new[]{"R","G","B"}[i],VerticalAlignment=VerticalAlignment.Center});
    sliders[i]=new Slider {Minimum=0,Maximum=255,TickFrequency=1,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,12,0)};Grid.SetColumn(sliders[i],1);row.Children.Add(sliders[i]);
    values[i]=new TextBlock {HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};values[i].SetResourceReference(TextBlock.ForegroundProperty,"Muted");Grid.SetColumn(values[i],2);row.Children.Add(values[i]);
   }
   var hex=new TextBox {Text=initial,MaxLength=7,Margin=new Thickness(0,6,0,10)};System.Windows.Automation.AutomationProperties.SetName(hex,"Colore esadecimale");panel.Children.Add(hex);
   var error=new TextBlock {FontSize=11,Height=20};error.SetResourceReference(TextBlock.ForegroundProperty,"Muted");panel.Children.Add(error);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,8,0,0)};panel.Children.Add(actions);
   var cancel=DialogButton("Annulla");cancel.IsCancel=true;cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);
   var apply=DialogButton("Usa colore",true);apply.IsDefault=true;actions.Children.Add(apply);
   bool syncing=false;Action<Color> update=delegate(Color color){syncing=true;sliders[0].Value=color.R;sliders[1].Value=color.G;sliders[2].Value=color.B;values[0].Text=color.R.ToString();values[1].Text=color.G.ToString();values[2].Text=color.B.ToString();hex.Text=string.Format("#{0:X2}{1:X2}{2:X2}",color.R,color.G,color.B);preview.Background=new SolidColorBrush(color);error.Text="";apply.IsEnabled=true;syncing=false;};
   foreach(var slider in sliders)slider.ValueChanged+=delegate{if(!syncing)update(Color.FromRgb((byte)sliders[0].Value,(byte)sliders[1].Value,(byte)sliders[2].Value));};
   hex.TextChanged+=delegate{if(syncing)return;if(Palette.Valid(hex.Text)){update(ParseColor(hex.Text));}else{error.Text="Inserisci un colore nel formato #5482FF.";apply.IsEnabled=false;}};
   foreach(string color in new[]{"#FFFFFF","#181818","#5482FF","#A8BBA4","#F2C879","#D98A96","#9B89D9","#69BAB4","#E4E4E4","#333333","#292B2E","#263C42"}) {string value=color;var b=new Button {Content=new Border {Width=20,Height=20,CornerRadius=new CornerRadius(10),Background=new SolidColorBrush(ParseColor(value)),BorderBrush=(Brush)root.Resources["Line"],BorderThickness=new Thickness(1)},Padding=new Thickness(4),ToolTip=value};b.Click+=delegate{update(ParseColor(value));};swatches.Children.Add(b);}
   apply.Click+=delegate{if(Palette.Valid(hex.Text))w.Accept(hex.Text.ToUpperInvariant());};update(ParseColor(initial));return w;
  }
  class ImageFile {
   public string Path {get;set;}public string Name {get;set;}public bool Folder {get;set;}
   public string Label {get{return (Folder?"▸  ":"    ")+Name;}}
  }
  string imageFolder;
  public NotaDialog BuildImagePicker(string initialFolder) {
   var w=CreateDialog("Aggiungi immagini",650,510,true);w.MinHeight=390;w.MinWidth=480;
   var layout=new Grid {Margin=new Thickness(20,8,20,20)};w.Body=layout;
   for(int i=0;i<5;i++)layout.RowDefinitions.Add(new RowDefinition {Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto});
   var pathRow=new Grid {Margin=new Thickness(0,0,0,10)};pathRow.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});pathRow.ColumnDefinitions.Add(new ColumnDefinition());layout.Children.Add(pathRow);
   var up=new Button {Content="↑",Width=34,ToolTip="Cartella superiore"};pathRow.Children.Add(up);
   var path=new TextBox {Margin=new Thickness(8,0,0,0),ToolTip="Percorso della cartella o del file · Invio per aprire"};Grid.SetColumn(path,1);pathRow.Children.Add(path);
   var favorites=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10)};Grid.SetRow(favorites,1);layout.Children.Add(favorites);
   var list=new ListBox {SelectionMode=SelectionMode.Extended,DisplayMemberPath="Label"};ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);Grid.SetRow(list,2);layout.Children.Add(list);
   var info=new TextBlock {FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,9,0,12)};info.SetResourceReference(TextBlock.ForegroundProperty,"Muted");Grid.SetRow(info,3);layout.Children.Add(info);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetRow(actions,4);layout.Children.Add(actions);
   var cancel=DialogButton("Annulla");cancel.IsCancel=true;cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);
   var add=DialogButton("Aggiungi",true);add.IsDefault=true;add.IsEnabled=false;actions.Children.Add(add);
   string current=null;Action<string> navigate=null;
   navigate=delegate(string target) {
    try {string full=System.IO.Path.GetFullPath(Environment.ExpandEnvironmentVariables(target.Trim().Trim('"')));
     if(File.Exists(full)){if(!IsImage(full)){info.Text="Scegli un'immagine PNG, JPG, GIF, BMP o TIFF.";return;}w.Accept(new[]{full});return;}
     var files=Directory.GetDirectories(full).Select(d=>new ImageFile {Path=d,Name=System.IO.Path.GetFileName(d),Folder=true}).OrderBy(d=>d.Name,StringComparer.CurrentCultureIgnoreCase).Concat(Directory.GetFiles(full).Where(IsImage).Select(f=>new ImageFile {Path=f,Name=System.IO.Path.GetFileName(f)}).OrderBy(f=>f.Name,StringComparer.CurrentCultureIgnoreCase)).ToList();
     current=full;path.Text=full;list.ItemsSource=files;info.Text="Ctrl o Maiusc per selezionare più immagini.";imageFolder=full;
    }catch(Exception e){info.Text="Impossibile aprire la cartella: "+e.Message;}
   };
   foreach(var pair in new[]{new[]{"Immagini",Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)},new[]{"Desktop",Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)},new[]{"Download",System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")}}) {string folder=pair[1];var b=new Button {Content=pair[0],Padding=new Thickness(10,5,10,5),Margin=new Thickness(0,0,5,0)};b.Click+=delegate{navigate(folder);};favorites.Children.Add(b);}
   Action choose=delegate{var selected=list.SelectedItems.Cast<ImageFile>().ToList();var files=selected.Where(f=>!f.Folder).Select(f=>f.Path).ToArray();if(files.Length>0)w.Accept(files);else if(selected.Count==1&&selected[0].Folder)navigate(selected[0].Path);};
   list.SelectionChanged+=delegate{add.IsEnabled=list.SelectedItems.Count>0;add.Content=list.SelectedItems.Count==1&&((ImageFile)list.SelectedItem).Folder?"Apri":"Aggiungi";};
   list.MouseDoubleClick+=delegate(object sender,MouseButtonEventArgs e){var item=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;if(item!=null)choose();};
   add.Click+=delegate{choose();};up.Click+=delegate{if(current!=null){var parent=Directory.GetParent(current);if(parent!=null)navigate(parent.FullName);}};
   path.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;navigate(path.Text);}};
   navigate(initialFolder);return w;
  }
  static bool IsImage(string file) {return new[]{".png",".jpg",".jpeg",".gif",".bmp",".tif",".tiff"}.Contains(Path.GetExtension(file).ToLowerInvariant());}
  void ShowTrayMenu() {
   var menu=CreateMenu();
   foreach(var pair in new[]{new[]{"Apri Nota","open"},new[]{"Aspetto","appearance"},new[]{"Cartelle e dati","locations"},new[]{"Scorciatoie","help"},new[]{"Esci","quit"}}) {string action=pair[1];var item=new MenuItem {Header=pair[0]};item.Click+=delegate{if(action=="quit")Quit();else{ShowWindow();if(action=="appearance")ShowAppearance();if(action=="help")ShowSettings();if(action=="locations")ShowLocations();}};menu.Items.Add(item);}
   menu.Placement=PlacementMode.MousePoint;menu.IsOpen=true;
  }
 }
 public static class StartupNotice {
  public static void Show(string message) {
   var assembly=Assembly.GetExecutingAssembly();ResourceDictionary resources;
   using(var stream=assembly.GetManifestResourceStream("Main.xaml"))resources=((Grid)XamlReader.Load(stream)).Resources;
   foreach(var pair in new[]{new[]{"AppBg","#181818"},new[]{"Text","#E4E4E4"},new[]{"Muted","#999999"},new[]{"Surface","#242424"},new[]{"Line","#444444"},new[]{"Hover","#333333"},new[]{"Accent","#A8BBA4"},new[]{"AccentText","#181818"},new[]{"Selection","#394039"}})resources[pair[0]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(pair[1]));
   using(var stream=assembly.GetManifestResourceStream("Brand.xaml"))resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));resources["BrandLogo"]=resources["BrandOnDark"];
   var dialog=new NotaDialog("Impossibile avviare Nota",resources,new FontFamily("Segoe UI"),(ImageSource)resources["BrandOnDark"]) {Width=460,Height=270,WindowStartupLocation=WindowStartupLocation.CenterScreen};
   var panel=new Grid {Margin=new Thickness(22,10,22,22)};panel.RowDefinitions.Add(new RowDefinition());panel.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});dialog.Body=panel;
   panel.Children.Add(new ScrollViewer {Content=new TextBlock {Text=message,TextWrapping=TextWrapping.Wrap,LineHeight=22},VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,0,0,18)});
   var close=new Button {Content="Chiudi",Padding=new Thickness(20,9,20,9),HorizontalAlignment=HorizontalAlignment.Right,IsDefault=true};close.SetResourceReference(Button.BackgroundProperty,"Accent");close.SetResourceReference(Button.ForegroundProperty,"AccentText");close.Click+=delegate{dialog.Close();};Grid.SetRow(close,1);panel.Children.Add(close);dialog.ShowDialog();
  }
 }
}
