using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Nota {
 public partial class MainWindow {
  void ShowLocations(){OpenDialog(BuildLocations());}
  public NotaDialog BuildLocations() {
   var w=CreateDialog("Cartelle e dati",600,420,true);w.MinHeight=380;w.MinWidth=480;
   var layout=new Grid {Margin=new Thickness(24,12,24,24)};w.Body=layout;
   layout.RowDefinitions.Add(new RowDefinition());layout.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   var body=new StackPanel();var scroll=new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};layout.Children.Add(scroll);
   string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
   var appPath=LocationRow(body,w,"Applicazione",Path.GetDirectoryName(exe));
   var dataPath=LocationRow(body,w,"Dati e immagini",store.Root);
   var hint=new TextBlock {Text="Le cartelle possono essere separate. Nota copia i dati nella nuova posizione e conserva gli originali.",TextWrapping=TextWrapping.Wrap,FontSize=12,LineHeight=20,Margin=new Thickness(0,2,0,12)};hint.SetResourceReference(TextBlock.ForegroundProperty,"Muted");body.Children.Add(hint);
   var error=new TextBlock {TextWrapping=TextWrapping.Wrap,FontSize=12};error.SetResourceReference(TextBlock.ForegroundProperty,"Muted");body.Children.Add(error);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,15,0,0)};Grid.SetRow(actions,1);layout.Children.Add(actions);
   var cancel=DialogButton("Annulla");cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);
   var apply=DialogButton("Applica e riavvia",true);actions.Children.Add(apply);
   apply.Click+=delegate {
    try {
     string appFolder=appPath.Text.Trim(),dataFolder=dataPath.Text.Trim();
     if(string.IsNullOrWhiteSpace(appFolder)||string.IsNullOrWhiteSpace(dataFolder))throw new IOException("Scegli entrambe le cartelle.");
     if(LocationTransfer.Same(appFolder,Path.GetDirectoryName(exe)) && LocationTransfer.Same(dataFolder,store.Root)){w.Close();return;}
     LocationTransfer.Validate(Path.GetDirectoryName(exe),store.Root,appFolder,dataFolder);
     draftTimer.Stop();if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;
     apply.IsEnabled=false;cancel.IsEnabled=false;error.Text="Copia e verifica in corso…";
     // Flush paint, while the dedicated shortcut thread remains responsive during disk I/O.
     w.Dispatcher.Invoke(new Action(()=>{}),System.Windows.Threading.DispatcherPriority.Render);
     string settings=Path.Combine(appFolder,AppLocationSettings.FileName);byte[] old=File.Exists(settings)?File.ReadAllBytes(settings):null;
     string next=LocationTransfer.Prepare(exe,store.Root,appFolder,dataFolder);
     try {Installation.UpdateLocation(Path.GetDirectoryName(exe),appFolder);Process.Start(new ProcessStartInfo(next,"--wait-for "+Process.GetCurrentProcess().Id) {WorkingDirectory=Path.GetDirectoryName(next),UseShellExecute=true});}
     catch {Installation.UpdateLocation(appFolder,Path.GetDirectoryName(exe));if(old!=null)File.WriteAllBytes(settings,old);else File.Delete(settings);throw;}
     Quit();
    }catch(Exception e){error.Text=e.Message;apply.IsEnabled=true;cancel.IsEnabled=true;}
   };
   return w;
  }
  TextBox LocationRow(StackPanel body,Window owner,string label,string initial) {
   body.Children.Add(new TextBlock {Text=label,Margin=new Thickness(0,0,0,8)});
   var row=new Grid {Margin=new Thickness(0,0,0,22)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});body.Children.Add(row);
   var path=new TextBox {Text=initial,MinWidth=200,Padding=new Thickness(9),FontSize=12,VerticalContentAlignment=VerticalAlignment.Center};System.Windows.Automation.AutomationProperties.SetName(path,label);row.Children.Add(path);
   var browse=new Button {Content="Scegli…",Margin=new Thickness(9,0,0,0),Padding=new Thickness(12,8,12,8)};Grid.SetColumn(browse,1);row.Children.Add(browse);
   browse.Click+=delegate{var picker=BuildFolderPicker(path.Text);if(OpenDialog(picker,owner))path.Text=(string)picker.Result;};return path;
  }
  public NotaDialog BuildFolderPicker(string initial) {
   var w=CreateDialog("Scegli cartella",640,470,true);w.MinWidth=460;w.MinHeight=350;
   var layout=new Grid {Margin=new Thickness(20,8,20,20)};w.Body=layout;
   for(int i=0;i<5;i++)layout.RowDefinitions.Add(new RowDefinition {Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto});
   var top=new Grid {Margin=new Thickness(0,0,0,10)};top.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});top.ColumnDefinitions.Add(new ColumnDefinition());layout.Children.Add(top);
   var up=new Button {Content="↑",Width=34,ToolTip="Cartella superiore"};top.Children.Add(up);
   var path=new TextBox {Text=initial,FontSize=12,Margin=new Thickness(8,0,0,0),ToolTip="Percorso · Invio per aprire"};Grid.SetColumn(path,1);top.Children.Add(path);
   var favorites=new WrapPanel {Margin=new Thickness(0,0,0,10)};Grid.SetRow(favorites,1);layout.Children.Add(favorites);
   var list=new ListBox {DisplayMemberPath="Name"};Grid.SetRow(list,2);layout.Children.Add(list);
   var info=new TextBlock {Text="Puoi scrivere anche il percorso di una nuova cartella.",FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)};info.SetResourceReference(TextBlock.ForegroundProperty,"Muted");Grid.SetRow(info,3);layout.Children.Add(info);
   var actions=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetRow(actions,4);layout.Children.Add(actions);
   var cancel=DialogButton("Annulla");cancel.Click+=delegate{w.Close();};actions.Children.Add(cancel);
   var select=DialogButton("Usa cartella",true);actions.Children.Add(select);
   string current=null;
   Action<string> navigate=delegate(string folder){try{var directory=new DirectoryInfo(folder);var children=directory.GetDirectories().Where(d=>(d.Attributes&(FileAttributes.Hidden|FileAttributes.System))==0).OrderBy(d=>d.Name).ToList();list.ItemsSource=children;current=directory.FullName;path.Text=current;info.Text="Puoi scrivere anche il percorso di una nuova cartella.";}catch(Exception e){info.Text=e.Message;}};
   foreach(var pair in new[]{new[]{"Desktop",Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)},new[]{"Documenti",Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)}}) {string target=pair[1];var b=new Button {Content=pair[0],FontSize=12,Padding=new Thickness(9,5,9,5)};b.Click+=delegate{navigate(target);};favorites.Children.Add(b);}
   foreach(var drive in DriveInfo.GetDrives().Where(d=>d.IsReady)) {string target=drive.RootDirectory.FullName;var b=new Button {Content=target,FontSize=12,Padding=new Thickness(9,5,9,5)};b.Click+=delegate{navigate(target);};favorites.Children.Add(b);}
   up.Click+=delegate{if(current!=null){var parent=Directory.GetParent(current);if(parent!=null)navigate(parent.FullName);}};
   list.MouseDoubleClick+=delegate{if(list.SelectedItem is DirectoryInfo)navigate(((DirectoryInfo)list.SelectedItem).FullName);};
   list.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter&&list.SelectedItem is DirectoryInfo){navigate(((DirectoryInfo)list.SelectedItem).FullName);e.Handled=true;}};
   path.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter){navigate(path.Text);e.Handled=true;}};
   select.Click+=delegate{try{string chosen=path.Text.Trim();if(string.IsNullOrWhiteSpace(chosen))throw new IOException("Scrivi il percorso della cartella.");if(current!=null&&LocationTransfer.Same(chosen,current)&&list.SelectedItem is DirectoryInfo)chosen=((DirectoryInfo)list.SelectedItem).FullName;if(File.Exists(chosen))throw new IOException("Seleziona una cartella, non un file.");w.Accept(Path.GetFullPath(chosen));}catch(Exception e){info.Text=e.Message;}};
   if(Directory.Exists(initial))navigate(initial);else navigate(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));return w;
  }
 }
}
