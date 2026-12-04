using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Nota {
 public class DetectedApp {public string Id,Name,Target,IconPath,Executable;public bool Found{get{return !string.IsNullOrEmpty(Target);}}}
 public static class IntegrationDiscovery {
  public static string Name(string id){return id=="codex"?"Codex":id=="claude"?"Claude":"Teams";}
  public static DetectedApp Detect(string id){
   var result=new DetectedApp{Id=id,Name=Name(id)};string packageName=id=="codex"?"OpenAI.Codex":id=="claude"?"Claude":"MSTeams";
   try{var manager=new Windows.Management.Deployment.PackageManager();foreach(var package in manager.FindPackagesForUser("").Where(p=>p.Id.Name.Equals(packageName,StringComparison.OrdinalIgnoreCase)||(id=="claude"&&p.Id.Name.EndsWith(".Claude",StringComparison.OrdinalIgnoreCase)))){
    string folder=package.InstalledLocation.Path;var xml=new XmlDocument{XmlResolver=null};xml.Load(Path.Combine(folder,"AppxManifest.xml"));var applications=xml.SelectNodes("//*[local-name()='Applications']/*[local-name()='Application']").Cast<XmlElement>().ToList();var application=applications.FirstOrDefault(e=>e.GetAttribute("Id")== (id=="teams"?"MSTeams":id=="claude"?"Claude":"App"))??applications.FirstOrDefault(e=>e.SelectSingleNode("*[local-name()='VisualElements']")!=null);if(application==null)continue;
    result.Target="shell:AppsFolder\\"+package.Id.FamilyName+"!"+application.GetAttribute("Id");result.Executable=Path.Combine(folder,application.GetAttribute("Executable"));var logo=xml.SelectSingleNode("//*[local-name()='Properties']/*[local-name()='Logo']");if(logo!=null){string icon=Path.Combine(folder,logo.InnerText.Replace('/',Path.DirectorySeparatorChar));if(File.Exists(icon))result.IconPath=icon;else {string dir=Path.GetDirectoryName(icon);if(Directory.Exists(dir))result.IconPath=Directory.GetFiles(dir,Path.GetFileNameWithoutExtension(icon)+"*.png").OrderByDescending(f=>f.Contains("256")||f.Contains("200")).FirstOrDefault();}}return result;
   }}catch(Exception e){if(!(e is UnauthorizedAccessException)&&!(e is System.Runtime.InteropServices.COMException)&&!(e is IOException)&&!(e is XmlException))throw;}
   var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);var roaming=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);string exe=id=="claude"?"Claude.exe":id=="codex"?"Codex.exe":"ms-teams.exe";
   foreach(string path in new[]{Path.Combine(local,"Programs",Name(id),exe),Path.Combine(local,Name(id),exe),Path.Combine(local,"AnthropicClaude",exe),Path.Combine(roaming,Name(id),exe)})if(File.Exists(path)){result.Target=result.Executable=path;return result;}
   return result;
  }
  public static bool ValidTarget(string target){return !string.IsNullOrEmpty(target)&&(System.Text.RegularExpressions.Regex.IsMatch(target,@"^shell:AppsFolder\\[A-Za-z0-9._-]+![A-Za-z0-9._-]+$")||(Path.IsPathRooted(target)&&Path.GetExtension(target).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(target)));}
  public static void Launch(string id,string configured){var app=Detect(id);string target=app.Found?app.Target:configured;if(!ValidTarget(target))throw new IOException(L.T("Could not find ")+Name(id)+L.T(". Reconnect the app from Settings → Integrations."));if(target.StartsWith("shell:AppsFolder\\",StringComparison.Ordinal))Process.Start(new ProcessStartInfo("explorer.exe",target){UseShellExecute=true});else Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
 }
 public partial class MainWindow {
  readonly Dictionary<string,DetectedApp> detectedApps=new Dictionary<string,DetectedApp>();
  UIElement IntegrationIcon(string id,double size){
   if(id=="codex"){var icon=new Image{Width=size,Height=size,Stretch=Stretch.Uniform};icon.SetResourceReference(Image.SourceProperty,"OpenAIBlossom");return icon;}
   DetectedApp app;if(detectedApps.TryGetValue(id,out app)&&!string.IsNullOrEmpty(app.IconPath))try{var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.UriSource=new Uri(app.IconPath);bitmap.DecodePixelWidth=(int)(size*2);bitmap.EndInit();bitmap.Freeze();return new Image{Source=bitmap,Width=size,Height=size,Stretch=Stretch.Uniform};}catch{}
   if(id=="claude"){var image=new Image{Width=size,Height=size,Stretch=Stretch.Uniform};image.Source=(ImageSource)root.Resources["ClaudeIcon"];return image;}
   return new Image{Source=(ImageSource)root.Resources["TeamsIcon"],Width=size,Height=size,Stretch=Stretch.Uniform};
  }
  void BuildIntegrationSettings(Panel body,Action rebuild){
   SettingsHeading(body,L.T("Integrations"),L.T("Connect only the apps you want to share with."));
   foreach(string id in new[]{"codex","claude"}){
    string key=id;var option=store.Data.Preferences.Integrations[key];var card=new StackPanel();var top=new Grid();top.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(36)});top.ColumnDefinitions.Add(new ColumnDefinition());top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});top.Children.Add(IntegrationIcon(key,24));var title=SettingsText(IntegrationDiscovery.Name(key),14);title.FontWeight=FontWeights.SemiBold;title.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(title,1);top.Children.Add(title);card.Children.Add(top);
    var status=SettingsText(option.Enabled?L.T("Connected · ")+(key=="teams"?L.T("prepare a draft"):L.T("send immediately")):(detectedApps.ContainsKey(key)?(detectedApps[key].Found?L.T("Installation found"):L.T("Not found on this PC")):L.T("Not connected")),11,true);status.Margin=new Thickness(0,8,0,0);card.Children.Add(status);
    var connect=new Button{Content=option.Enabled?L.T("Disconnect"):L.T("Connect"),Tag="integration:"+key,FontSize=12,Padding=new Thickness(10,6,10,6)};connect.SetResourceReference(Button.ForegroundProperty,"Accent");Grid.SetColumn(connect,2);top.Children.Add(connect);
    connect.Click+=async delegate{if(option.Enabled){option.Enabled=false;ApplyPreferences();rebuild();return;}connect.IsEnabled=false;status.Text=L.T("Finding the installation…");try{var owner=Window.GetWindow(body);var found=await System.Threading.Tasks.Task.Run(()=>IntegrationDiscovery.Detect(key));if(owner!=null&&!owner.IsVisible)return;detectedApps[key]=found;if(found.Found){option.LaunchTarget=found.Target;option.Enabled=true;ApplyPreferences();rebuild();}else {rebuild();}}catch(Exception e){status.Text=e.Message;connect.IsEnabled=true;}};
    var manual=new TextBox{Text=option.LaunchTarget??"",FontSize=11,Margin=new Thickness(0,10,0,0),ToolTip=L.T("Full executable path if automatic detection fails"),Visibility=detectedApps.ContainsKey(key)&&!detectedApps[key].Found?Visibility.Visible:Visibility.Collapsed};System.Windows.Automation.AutomationProperties.SetName(manual,L.T("Path ")+IntegrationDiscovery.Name(key));card.Children.Add(manual);manual.TextChanged+=delegate{if(IntegrationDiscovery.ValidTarget(manual.Text)){option.LaunchTarget=manual.Text;option.Enabled=true;ApplyPreferences();status.Text=L.T("Connected · custom path");connect.Content=L.T("Disconnect");}};
    body.Children.Add(SettingsCard(card));
   }
   body.Children.Add(SettingsText(L.T("Teams is always available in Share: prepares text, quotes and images in the open chat. Outlook and other apps use the Windows share panel."),11,true));
   BuildNearbySettings(body);
  }
  void InitializeIntegrations(){Find<Button>("CancelShare").Click+=delegate{shareUserCancelled=true;if(shareCancellation!=null)shareCancellation.Cancel();};foreach(string name in new[]{"Claude","Teams"})using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){var icon=new BitmapImage();icon.BeginInit();icon.CacheOption=BitmapCacheOption.OnLoad;icon.StreamSource=stream;icon.EndInit();icon.Freeze();root.Resources[name+"Icon"]=icon;}ApplyPreferences();}

  void ApplyPreferences(){
   store.Data.Preferences.Normalize();root.Resources["CodexEnabled"]=store.Data.Preferences.Connected("codex");root.Resources["ClaudeEnabled"]=store.Data.Preferences.Connected("claude");
   Find<Button>("SelectedCodex").Visibility=store.Data.Preferences.Connected("codex")?Visibility.Visible:Visibility.Collapsed;
   foreach(string id in new[]{"quote","share","codex","claude","edit","toggle","more"})root.Resources["Action:"+id]=store.Data.Preferences.HoverActions.Contains(id)&&(id!="codex"&&id!="claude"||store.Data.Preferences.Connected(id))?Visibility.Visible:Visibility.Collapsed;
   // Templates are replaced only when settings change; normal edits keep their containers.
   if(entries!=null){entries.ItemTemplate=MakeEntryTemplate();}
  }
  void BuildHoverSettings(Panel body,Action rebuild){BuildActionDesigner(body,rebuild);}
 }
}
