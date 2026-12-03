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
   try{var manager=new Windows.Management.Deployment.PackageManager();foreach(var package in manager.FindPackagesForUser("").Where(p=>p.Id.Name==packageName)){
    string folder=package.InstalledLocation.Path;var xml=new XmlDocument{XmlResolver=null};xml.Load(Path.Combine(folder,"AppxManifest.xml"));var applications=xml.SelectNodes("//*[local-name()='Applications']/*[local-name()='Application']").Cast<XmlElement>().ToList();var application=applications.FirstOrDefault(e=>e.GetAttribute("Id")== (id=="teams"?"MSTeams":id=="claude"?"Claude":"App"))??applications.FirstOrDefault(e=>e.SelectSingleNode("*[local-name()='VisualElements']")!=null);if(application==null)continue;
    result.Target="shell:AppsFolder\\"+package.Id.FamilyName+"!"+application.GetAttribute("Id");result.Executable=Path.Combine(folder,application.GetAttribute("Executable"));var logo=xml.SelectSingleNode("//*[local-name()='Properties']/*[local-name()='Logo']");if(logo!=null){string icon=Path.Combine(folder,logo.InnerText.Replace('/',Path.DirectorySeparatorChar));if(File.Exists(icon))result.IconPath=icon;else {string dir=Path.GetDirectoryName(icon);if(Directory.Exists(dir))result.IconPath=Directory.GetFiles(dir,Path.GetFileNameWithoutExtension(icon)+"*.png").OrderByDescending(f=>f.Contains("256")||f.Contains("200")).FirstOrDefault();}}return result;
   }}catch(Exception e){if(!(e is UnauthorizedAccessException)&&!(e is System.Runtime.InteropServices.COMException)&&!(e is IOException)&&!(e is XmlException))throw;}
   var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);var roaming=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);string exe=id=="claude"?"Claude.exe":id=="codex"?"Codex.exe":"ms-teams.exe";
   foreach(string path in new[]{Path.Combine(local,"Programs",Name(id),exe),Path.Combine(local,Name(id),exe),Path.Combine(local,"AnthropicClaude",exe),Path.Combine(roaming,Name(id),exe)})if(File.Exists(path)){result.Target=result.Executable=path;return result;}
   return result;
  }
  public static bool ValidTarget(string target){return !string.IsNullOrEmpty(target)&&(System.Text.RegularExpressions.Regex.IsMatch(target,@"^shell:AppsFolder\\[A-Za-z0-9._-]+![A-Za-z0-9._-]+$")||(Path.IsPathRooted(target)&&Path.GetExtension(target).Equals(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(target)));}
  public static void Launch(string id,string configured){var app=Detect(id);string target=app.Found?app.Target:configured;if(!ValidTarget(target))throw new IOException("Non trovo "+Name(id)+". Ricollega l'app da Impostazioni → Integrazioni.");if(target.StartsWith("shell:AppsFolder\\",StringComparison.Ordinal))Process.Start(new ProcessStartInfo("explorer.exe",target){UseShellExecute=true});else Process.Start(new ProcessStartInfo(target){UseShellExecute=true});}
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
   SettingsHeading(body,"Integrazioni","Collega solo le app che vuoi usare per condividere.");
   foreach(string id in new[]{"codex","claude","teams"}){
    string key=id;var option=store.Data.Preferences.Integrations[key];var card=new StackPanel();var top=new Grid();top.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(36)});top.ColumnDefinitions.Add(new ColumnDefinition());top.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});top.Children.Add(IntegrationIcon(key,24));var title=SettingsText(IntegrationDiscovery.Name(key),14);title.FontWeight=FontWeights.SemiBold;title.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(title,1);top.Children.Add(title);card.Children.Add(top);
    var status=SettingsText(option.Enabled?"Collegata · "+(key=="teams"?"prepara una bozza":"invio immediato"):(detectedApps.ContainsKey(key)?(detectedApps[key].Found?"Installazione trovata":"Non trovata su questo PC"):"Non collegata"),11,true);status.Margin=new Thickness(0,8,0,0);card.Children.Add(status);
    var connect=new Button{Content=option.Enabled?"Scollega":"Collega",Tag="integration:"+key,FontSize=12,Padding=new Thickness(10,6,10,6)};connect.SetResourceReference(Button.ForegroundProperty,"Accent");Grid.SetColumn(connect,2);top.Children.Add(connect);
    connect.Click+=async delegate{if(option.Enabled){option.Enabled=false;ApplyPreferences();rebuild();return;}connect.IsEnabled=false;status.Text="Cerco l'installazione…";try{var owner=Window.GetWindow(body);var found=await System.Threading.Tasks.Task.Run(()=>IntegrationDiscovery.Detect(key));if(owner!=null&&!owner.IsVisible)return;detectedApps[key]=found;if(found.Found){option.LaunchTarget=found.Target;option.Enabled=true;ApplyPreferences();rebuild();}else {rebuild();}}catch(Exception e){status.Text=e.Message;connect.IsEnabled=true;}};
    var manual=new TextBox{Text=option.LaunchTarget??"",FontSize=11,Margin=new Thickness(0,10,0,0),ToolTip="Percorso completo dell'eseguibile, se il rilevamento automatico non riesce",Visibility=detectedApps.ContainsKey(key)&&!detectedApps[key].Found?Visibility.Visible:Visibility.Collapsed};System.Windows.Automation.AutomationProperties.SetName(manual,"Percorso "+IntegrationDiscovery.Name(key));card.Children.Add(manual);manual.TextChanged+=delegate{if(IntegrationDiscovery.ValidTarget(manual.Text)){option.LaunchTarget=manual.Text;option.Enabled=true;ApplyPreferences();status.Text="Collegata · percorso personalizzato";connect.Content="Scollega";}};
    body.Children.Add(SettingsCard(card));
   }
   body.Children.Add(SettingsText("Outlook e le altre destinazioni restano disponibili tramite Condividi → Altre app.",11,true));
   BuildNearbySettings(body);
  }
  void InitializeIntegrations(){foreach(string name in new[]{"Claude","Teams"})using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){var icon=new BitmapImage();icon.BeginInit();icon.CacheOption=BitmapCacheOption.OnLoad;icon.StreamSource=stream;icon.EndInit();icon.Freeze();root.Resources[name+"Icon"]=icon;}ApplyPreferences();}

  void ApplyPreferences(){
   store.Data.Preferences.Normalize();root.Resources["CodexEnabled"]=store.Data.Preferences.Connected("codex");root.Resources["ClaudeEnabled"]=store.Data.Preferences.Connected("claude");
   Find<Button>("SelectedCodex").Visibility=store.Data.Preferences.Connected("codex")?Visibility.Visible:Visibility.Collapsed;
   foreach(string id in new[]{"quote","share","codex","claude","edit","toggle","more"})root.Resources["Action:"+id]=store.Data.Preferences.HoverActions.Contains(id)&&(id!="codex"&&id!="claude"||store.Data.Preferences.Connected(id))?Visibility.Visible:Visibility.Collapsed;
   // Templates are replaced only when settings change; normal edits keep their containers.
   if(entries!=null){entries.ItemTemplate=MakeEntryTemplate();}
  }
  void BuildHoverSettings(Panel body,Action rebuild){
   body.Children.Add(SettingsText("Scegli le azioni e il loro ordine. I tre puntini restano sempre disponibili.",12,true));
   var prefs=store.Data.Preferences;foreach(string id in prefs.HoverActions.Concat(new[]{"quote","share","codex","claude","edit","toggle","more"}.Except(prefs.HoverActions)).ToList()){
    string key=id;var row=new Grid{Margin=new Thickness(0,10,0,0)};row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});bool on=prefs.HoverActions.Contains(key);string label=key=="quote"?"Citazione":key=="share"?"Condividi":key=="codex"?"Codex":key=="claude"?"Claude":key=="edit"?"Modifica":key=="toggle"?"Fatto / da fare":"Altre azioni";
    var toggle=SettingsToggle(label,on,v=>{if(v)prefs.HoverActions.Add(key);else prefs.HoverActions.Remove(key);ApplyPreferences();rebuild();});toggle.IsEnabled=key!="more";row.Children.Add(toggle);
    for(int dir=-1;dir<=1;dir+=2){int delta=dir;var button=new Button{Content=dir<0?"↑":"↓",FontSize=13,Padding=new Thickness(7,4,7,4),IsEnabled=on&&(dir<0?prefs.HoverActions.IndexOf(key)>0:prefs.HoverActions.IndexOf(key)<prefs.HoverActions.Count-1),ToolTip=dir<0?"Sposta prima":"Sposta dopo"};Grid.SetColumn(button,dir<0?1:2);button.Click+=delegate{int at=prefs.HoverActions.IndexOf(key);prefs.HoverActions.RemoveAt(at);prefs.HoverActions.Insert(at+delta,key);ApplyPreferences();rebuild();};row.Children.Add(button);}body.Children.Add(row);
   }
   var note=SettingsText("Codex e Claude compaiono solo dopo averli collegati in Integrazioni.",11,true);note.Margin=new Thickness(0,18,0,0);body.Children.Add(note);
  }
 }
}
