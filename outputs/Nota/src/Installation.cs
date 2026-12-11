using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;

namespace Nota {
 public static class Installation {
  public const string RegistryPath=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Nota";
  public static string DefaultApp {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Nota");}}
  public static string DefaultData {get{return Path.Combine(SuiteLocation.Root,"notes","conversations");}}
  public static string Registered {get{try{using(var key=Registry.CurrentUser.OpenSubKey(RegistryPath))return key==null?null:key.GetValue("InstallLocation") as string;}catch(System.Security.SecurityException){return null;}catch(UnauthorizedAccessException){return null;}}}
  public static bool HasArchive(string folder){return File.Exists(Path.Combine(folder,"note.json"))||File.Exists(Path.Combine(folder,"archivio.json"));}
  static string Arg(string[] args,string name,string fallback){int at=Array.IndexOf(args,name);return at>=0&&at+1<args.Length?args[at+1]:fallback;}
  public static bool Handle(string[] args){
   string exe=Assembly.GetExecutingAssembly().Location,folder=Path.GetDirectoryName(exe);
   if(args.Contains("--install-silent")){Install(exe,Arg(args,"--app",DefaultApp),Arg(args,"--data",DefaultData),Arg(args,"--import",null),true);return true;}
   if(args.Contains("--uninstall")){Uninstall();return true;}
   string registered=Registered;if(!args.Contains("--setup")&&!args.Contains("--wait-for")&&!args.Contains("--data")&&Path.GetFileName(exe).Equals("Nota.exe",StringComparison.OrdinalIgnoreCase)&&registered!=null&&!LocationTransfer.Same(folder,registered)&&File.Exists(Path.Combine(registered,"Nota.exe"))&&File.Exists(Path.Combine(folder,AppLocationSettings.FileName))&&LocationTransfer.Same(AppLocationSettings.DataPath(folder),AppLocationSettings.DataPath(registered))){Process.Start(new ProcessStartInfo(Path.Combine(registered,"Nota.exe"),args.Contains("--background")?"--background":""){UseShellExecute=true,WindowStyle=args.Contains("--background")?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal});return true;}
   if(args.Contains("--setup")||Path.GetFileName(exe).Equals("Nota-Setup.exe",StringComparison.OrdinalIgnoreCase)||(!args.Contains("--data")&&!File.Exists(Path.Combine(folder,AppLocationSettings.FileName))&&!HasArchive(Path.Combine(folder,"Dati")))){
    RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var w=BuildWizard(exe);w.Closed+=delegate{app.Shutdown();};w.Show();app.Run();return true;
   }
   return false;
  }
  static ResourceDictionary Resources(){var assembly=Assembly.GetExecutingAssembly();ResourceDictionary resources;using(var stream=assembly.GetManifestResourceStream("Main.xaml"))using(var reader=new StreamReader(stream))resources=((Grid)XamlReader.Parse(reader.ReadToEnd().Replace("_ASSEMBLY_",assembly.GetName().Name))).Resources;
   foreach(var pair in new[]{new[]{"AppBg","#1C1C1E"},new[]{"Text","#F2F2F7"},new[]{"Muted","#A0A0A4"},new[]{"Surface","#29292D"},new[]{"Line","#3F3F43"},new[]{"Hover","#36363A"},new[]{"Accent","#006DDB"},new[]{"AccentText","#FFFFFF"},new[]{"Selection","#16344F"},new[]{"ComposerFocus","#006DDB"},new[]{"ScrollGrip","#8F8F94"}})resources[pair[0]]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(pair[1]));using(var stream=assembly.GetManifestResourceStream("Brand.xaml"))resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(stream));resources["BrandLogo"]=resources["BrandOnDark"];return resources;
  }
  public static NotaDialog BuildWizard(string exe){
   var resources=Resources();var w=new NotaDialog(L.T("Install Nota"),resources,new FontFamily("Segoe UI"),(ImageSource)resources["BrandLogo"]){Width=620,Height=540,WindowStartupLocation=WindowStartupLocation.CenterScreen};
   string installed=Registered,appFolder=installed??DefaultApp,dataFolder=installed==null?DefaultData:AppLocationSettings.DataPath(installed),oldData=null;
   if(installed!=null&&!AppLocationSettings.SuiteInitialized(installed)&&LocationTransfer.Same(dataFolder,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nota","Dati")))dataFolder=DefaultData;
   try{string previous=AppLocationSettings.DataPath(installed??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Nota"));if(HasArchive(previous))oldData=previous;}catch{}
   Action render=null;render=delegate{
    w.Title=L.T("Install Nota");var body=new StackPanel{Margin=new Thickness(26,12,26,24)};w.Body=body;
    body.Children.Add(new TextBlock{Text=L.T("A place for your thoughts."),FontSize=22,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)});
    body.Children.Add(new TextBlock{Text=L.T("A personal installation, with no administrator rights needed.\nApp and data live in separate folders."),FontSize=12,LineHeight=20,Margin=new Thickness(0,0,0,16)});
    var languages=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,18)};body.Children.Add(languages);
    foreach(var spec in new[]{new[]{"it","Italiano"},new[]{"en","English"}}){string language=spec[0];var choice=new Button{Content=spec[1],Tag="setup-language:"+language,Padding=new Thickness(16,7,16,7),Margin=new Thickness(0,0,8,0)};choice.SetResourceReference(Button.BackgroundProperty,L.Language==language?"Accent":"Surface");choice.SetResourceReference(Button.ForegroundProperty,L.Language==language?"AccentText":"Text");choice.Click+=delegate{L.Language=language;render();};languages.Children.Add(choice);}
    var appPath=PathRow(body,L.T("Application"),appFolder);var dataPath=PathRow(body,L.T("Data and images"),dataFolder);appPath.TextChanged+=delegate{appFolder=appPath.Text;};dataPath.TextChanged+=delegate{dataFolder=dataPath.Text;};
    var hint=new TextBlock{Text=oldData==null?L.T("Integrations and network discovery start turned off."):L.T("Existing archive found: it will be kept. If you change the data folder, a verified copy will be created."),TextWrapping=TextWrapping.Wrap,FontSize=12,LineHeight=20,Margin=new Thickness(0,2,0,12)};hint.SetResourceReference(TextBlock.ForegroundProperty,"Muted");body.Children.Add(hint);
    var error=new TextBlock{TextWrapping=TextWrapping.Wrap,FontSize=11,Margin=new Thickness(0,0,0,12)};body.Children.Add(error);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};body.Children.Add(buttons);
    var portable=new Button{Content=L.T("Use portable version"),FontSize=12,Padding=new Thickness(12,9,12,9),Margin=new Thickness(0,0,10,0)};buttons.Children.Add(portable);
    portable.Click+=delegate{try{string folder=Path.GetDirectoryName(exe),data=Path.Combine(folder,"Dati");SaveLanguage(data);AppLocationSettings.Save(folder,data);Process.Start(new ProcessStartInfo(exe,"--portable"){UseShellExecute=true});w.Close();}catch(Exception e){error.Text=e.Message;}};
    if(Path.GetFileName(exe).Equals("Nota-Setup.exe",StringComparison.OrdinalIgnoreCase))portable.Visibility=Visibility.Collapsed;
    var install=new Button{Content=L.T("Install and open"),Padding=new Thickness(18,9,18,9),FontSize=13};install.SetResourceReference(Button.BackgroundProperty,"Accent");install.SetResourceReference(Button.ForegroundProperty,"AccentText");buttons.Children.Add(install);
    install.Click+=delegate{try{install.IsEnabled=false;string target=Install(exe,appFolder,dataFolder,oldData!=null&&LocationTransfer.Same(oldData,dataFolder)?null:oldData,true);SaveLanguage(dataFolder);Process.Start(new ProcessStartInfo(target){UseShellExecute=true});w.Close();}catch(Exception e){error.Text=e.Message;install.IsEnabled=true;}};
   };render();return w;
  }
  static void SaveLanguage(string folder){var data=new Store(folder);data.Data.Preferences.Language=L.Language;data.Save();}
  static TextBox PathRow(Panel body,string label,string value){body.Children.Add(new TextBlock{Text=label,FontSize=12,Margin=new Thickness(0,0,0,7)});var box=new TextBox{Text=value,FontSize=12,Margin=new Thickness(0,0,0,16)};System.Windows.Automation.AutomationProperties.SetName(box,label);body.Children.Add(box);return box;}
  public static string Install(string source,string appFolder,string dataFolder,string import,bool register){
   appFolder=Path.GetFullPath(appFolder);dataFolder=Path.GetFullPath(dataFolder);if(LocationTransfer.Same(appFolder,dataFolder)||LocationTransfer.Full(appFolder).StartsWith(LocationTransfer.Full(dataFolder),StringComparison.OrdinalIgnoreCase))throw new IOException(L.T("Choose separate folders for the app and data."));
   string target=Path.Combine(appFolder,"Nota.exe");if(File.Exists(target)&&!LocationTransfer.Same(appFolder,Registered??DefaultApp)&&!LocationTransfer.Same(appFolder,Path.GetDirectoryName(source)))throw new IOException(L.T("The folder already contains another Nota copy."));
   foreach(var process in Process.GetProcessesByName("Nota"))using(process){try{if(process.Id!=Process.GetCurrentProcess().Id&&(LocationTransfer.Same(Path.GetDirectoryName(process.MainModule.FileName),appFolder)||(import!=null&&AppLocationSettings.DataPath(Path.GetDirectoryName(process.MainModule.FileName))==import)))throw new IOException(L.T("Quit Nota from the tray icon before installing."));}catch(System.ComponentModel.Win32Exception){}}
   if(import!=null&&!LocationTransfer.Same(import,dataFolder)){if(HasArchive(dataFolder))throw new IOException(L.T("The destination already contains an archive. Choose an empty folder to import."));LocationTransfer.CopyArchive(import,dataFolder);}
   new Store(dataFolder);Directory.CreateDirectory(appFolder);if(!string.Equals(Path.GetFullPath(source),target,StringComparison.OrdinalIgnoreCase)){string tmp=target+".installing";File.Copy(source,tmp,true);if(File.Exists(target))File.Replace(tmp,target,target+".previous");else File.Move(tmp,target);}
   File.WriteAllText(target+".config","<?xml version=\"1.0\"?><configuration><startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\"/></startup><runtime><AppContextSwitchOverrides value=\"Switch.System.Windows.DoNotScaleForDpiChanges=false;Switch.System.Windows.DoNotUsePresentationDpiCapabilityTier2OrGreater=false\"/></runtime></configuration>");AppLocationSettings.Save(appFolder,dataFolder);
   using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Uninstall.ps1"))using(var output=File.Create(Path.Combine(appFolder,"Uninstall.ps1")))stream.CopyTo(output);
   if(register){Register(appFolder,target);CreateShortcut(target);}return target;
  }
  public static void UpdateLocation(string previousFolder,string newFolder){if(Registered==null||!LocationTransfer.Same(previousFolder,Registered)||LocationTransfer.Same(previousFolder,newFolder))return;using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Uninstall.ps1"))using(var file=File.Create(Path.Combine(newFolder,"Uninstall.ps1")))stream.CopyTo(file);Register(newFolder,Path.Combine(newFolder,"Nota.exe"));CreateShortcut(Path.Combine(newFolder,"Nota.exe"));}
  public static void RefreshVersion(){string folder=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);if(Registered!=null&&LocationTransfer.Same(folder,Registered))Register(folder,Path.Combine(folder,"Nota.exe"));}
  static void Register(string folder,string exe){using(var key=Registry.CurrentUser.CreateSubKey(RegistryPath)){key.SetValue("DisplayName","Nota");key.SetValue("DisplayVersion",AppVersion.Name);key.SetValue("Publisher","Nota");key.SetValue("InstallLocation",folder);key.SetValue("DisplayIcon",exe);key.SetValue("UninstallString","\""+exe+"\" --uninstall");key.SetValue("NoModify",1,RegistryValueKind.DWord);key.SetValue("NoRepair",1,RegistryValueKind.DWord);}}
  static void CreateShortcut(string exe){object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));object link=null;try{string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"Nota.lnk");link=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});link.GetType().InvokeMember("TargetPath",BindingFlags.SetProperty,null,link,new object[]{exe});link.GetType().InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,link,new object[]{Path.GetDirectoryName(exe)});link.GetType().InvokeMember("IconLocation",BindingFlags.SetProperty,null,link,new object[]{exe+",0"});link.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);}finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}}
  static void Uninstall(){var app=new Application();var resources=Resources();var w=new NotaDialog(L.T("Remove Nota"),resources,new FontFamily("Segoe UI"),(ImageSource)resources["BrandLogo"]){Width=420,Height=230,WindowStartupLocation=WindowStartupLocation.CenterScreen};var body=new StackPanel{Margin=new Thickness(24)};body.Children.Add(new TextBlock{Text=L.T("Remove the app? Your notes and images will remain\nin the data folder."),FontSize=13,LineHeight=22});var remove=new Button{Content=L.T("Remove Nota"),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0)};remove.Click+=delegate{string folder=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);foreach(var p in Process.GetProcessesByName("Nota"))using(p){try{if(p.Id!=Process.GetCurrentProcess().Id&&LocationTransfer.Same(Path.GetDirectoryName(p.MainModule.FileName),folder)){((TextBlock)body.Children[0]).Text=L.T("Quit Nota from the tray icon,\nthen click Remove Nota again.");return;}}catch(System.ComponentModel.Win32Exception){}}Process.Start(new ProcessStartInfo("powershell.exe","-NoProfile -ExecutionPolicy Bypass -File \""+Path.Combine(folder,"Uninstall.ps1")+"\" -WaitFor "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});w.Close();};body.Children.Add(remove);w.Body=body;app.Run(w);}
 }
}
