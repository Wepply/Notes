using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Nota {
 public class ShareContent {
  public string Title {get;set;}
  public string Text {get;set;}
  public string Html {get;set;}
  public List<string> Files {get;set;}
  public static ShareContent From(Store store,Chat chat,IList<Entry> entries) {
   var content=new ShareContent {Title="Nota · "+chat.Name,Files=new List<string>()};var text=new StringBuilder();var html=new StringBuilder();
   foreach(var entry in entries) {
    if(text.Length>0){text.AppendLine().AppendLine("——").AppendLine();html.Append("<hr>");}
    if(entry.Done){text.Append(L.T("DONE | "));html.Append("<p><strong>").Append(L.T("DONE |")).Append("</strong></p>");}
    if(entry.Done&&entry.Quote!=null)text.AppendLine();
    if(entries.Count>1){var stamp=entry.Created.ToLocalTime().ToString("dd/MM/yyyy HH:mm");text.AppendLine(stamp);html.Append("<p>").Append(stamp).Append("</p>");}
    if(entry.Quote!=null){string quote=(entry.Quote.Done?L.T("DONE | "):"")+entry.Quote.Preview;text.AppendLine("> "+quote.Replace("\n","\n> ")).AppendLine();html.Append("<blockquote>").Append(HtmlText(quote)).Append("</blockquote>");}
    text.Append(entry.Text);
    html.Append("<p>").Append(HtmlText(entry.Text)).Append("</p>");
    foreach(var file in (entry.Quote==null?new List<string>():entry.Quote.Images).Concat(entry.Images)) {string path=store.ImagePath(file);if(!File.Exists(path))throw new IOException(L.T("Image not found: ")+file);if(!content.Files.Contains(path))content.Files.Add(path);}
   }
   content.Text=text.ToString();content.Html=html.ToString();return content;
  }
  static string HtmlText(string value){return System.Net.WebUtility.HtmlEncode(value??"").Replace("\r\n","\n").Replace("\n","<br>");}
 }
 public partial class MainWindow {
  DataTransferManager shareManager;
  IntPtr shareOwner;
  void ReleaseShareManager(){if(shareManager!=null){shareManager.DataRequested-=OnShareDataRequested;shareManager=null;}shareOwner=IntPtr.Zero;}
  void OnShareDataRequested(DataTransferManager sender,DataRequestedEventArgs e){try{FillSharePackage(e.Request.Data);}catch(Exception ex){e.Request.FailWithDisplayText(ex.Message);}}
  ShareContent shareContent;
  List<IStorageItem> shareFiles;
  bool sharing,shareUserCancelled;System.Threading.CancellationTokenSource shareCancellation;
  static void ObserveShareCompletion(System.Threading.Tasks.Task operation){operation.ContinueWith(t=>{var ignored=t.Exception;},System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted);}
  async System.Threading.Tasks.Task ShareWithDeadline(System.Threading.Tasks.Task operation){var wait=System.Threading.Tasks.Task.Delay(15000,shareCancellation.Token);if(await System.Threading.Tasks.Task.WhenAny(operation,wait)!=operation){shareCancellation.Cancel();ObserveShareCompletion(operation);if(shareUserCancelled)throw new OperationCanceledException();throw new TimeoutException(L.T("The destination app is not responding. Check its draft before trying again."));}await operation;}
  async void ShareEntries(List<Entry> selected,string destination=null) {
   if(selected.Count==0||sharing)return;sharing=true;string originalChat=chat.Id;shareUserCancelled=false;shareCancellation=new System.Threading.CancellationTokenSource();
   try {
    var content=ShareContent.From(store,chat,selected);
    if(destination==null) {
     destination=PickShareDestination(selected.Count);if(destination==null)return;
    }
    if(new[]{"codex","claude","teams"}.Contains(destination)&&!store.Data.Preferences.Connected(destination)){Notice(L.T("Integration not connected"),L.T("Connect ")+IntegrationDiscovery.Name(destination)+L.T(" from Settings → Integrations."));return;}
    if(destination!="windows"){Find<TextBlock>("ShareActivityText").Text=L.T("Sharing with ")+IntegrationDiscovery.Name(destination)+"…";Find<Grid>("ShareActivity").Visibility=Visibility.Visible;}
    if(destination=="codex") {
     await ShareWithDeadline(SendToCodex(content));if(chat.Id==originalChat)EndSelection();ShowShareStatus(L.T("Send requested in Codex"));
    } else if(destination=="claude") {
     await ShareWithDeadline(SendToClaude(content));if(chat.Id==originalChat)EndSelection();ShowShareStatus(L.T("Send requested in Claude"));
    } else if(destination=="teams") {
     await ShareWithDeadline(PrepareTeams(content));if(chat.Id==originalChat)EndSelection();ShowShareStatus(L.T("Draft ready in Teams · check the recipient and press Send"));
    } else if(destination=="windows") {
     shareContent=content;
     shareFiles=new List<IStorageItem>();foreach(var path in shareContent.Files)shareFiles.Add(await StorageFile.GetFileFromPathAsync(path));
     var ownerHandle=new WindowInteropHelper(PresentationWindow).Handle;
     if(shareManager==null||shareOwner!=ownerHandle) {
      ReleaseShareManager();shareOwner=ownerHandle;
      var interop=(IDataTransferManagerInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(DataTransferManager));var iid=new Guid("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C");
      shareManager=interop.GetForWindow(ownerHandle,ref iid);
      shareManager.DataRequested+=OnShareDataRequested;
     }
     ((IDataTransferManagerInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(DataTransferManager))).ShowShareUIForWindow(ownerHandle);
    }
   }catch(OperationCanceledException){ShowShareStatus(L.T("Sharing cancelled · check the destination draft"));}catch(Exception e){ShowShareStatus(e.Message);}finally{Find<Grid>("ShareActivity").Visibility=Visibility.Collapsed;sharing=false;shareCancellation.Dispose();shareCancellation=null;}
  }
  protected virtual string PickShareDestination(int count) {var picker=BuildSharePicker(count);return OpenDialog(picker)?(string)picker.Result:null;}
  protected virtual System.Threading.Tasks.Task SendToCodex(ShareContent content) {return CodexSharing.SendAsync(content,store.Data.Preferences.Integrations["codex"].LaunchTarget,shareCancellation.Token);}
  protected virtual System.Threading.Tasks.Task SendToClaude(ShareContent content){return new AssistantSession("claude",store.Data.Preferences.Integrations["claude"].LaunchTarget).SendAsync(content,shareCancellation.Token);}
  protected virtual System.Threading.Tasks.Task PrepareTeams(ShareContent content) {return TeamsSharing.PrepareAsync(content,shareCancellation.Token);}
  public NotaDialog BuildSharePicker(int count) {
   var w=CreateDialog(L.T("Share"),420,330);
   var panel=new StackPanel {Margin=new Thickness(22,10,22,22)};w.Body=panel;
   var summary=new TextBlock {Text=count==1?L.T("1 message"):""+count+L.T(" messages"),FontSize=12,Margin=new Thickness(0,0,0,16)};summary.SetResourceReference(TextBlock.ForegroundProperty,"Muted");panel.Children.Add(summary);
   foreach(string id in new[]{"codex","claude","teams"})if(store.Data.Preferences.Connected(id)){string key=id;var button=ShareChoice(IntegrationDiscovery.Name(id),id=="teams"?L.T("Prepare in the open chat"):L.T("Send to the open chat"),IntegrationIcon(id,32),id);button.Click+=delegate{w.Accept(key);};panel.Children.Add(button);}
   w.Height=210+new[]{"codex","claude","teams"}.Count(store.Data.Preferences.Connected)*78;
   var symbol=new TextBlock {Text="\uE72D",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=23,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};symbol.SetResourceReference(TextBlock.ForegroundProperty,"Text");
   var apps=ShareChoice(L.T("Other apps"),L.T("Outlook and others"),symbol,"windows");apps.Click+=delegate{w.Accept("windows");};panel.Children.Add(apps);
   return w;
  }
  System.Windows.Threading.DispatcherTimer shareStatusTimer;
  void ShowShareStatus(string text){var status=Find<TextBlock>("ShareStatus");status.Text=text;status.Visibility=Visibility.Visible;if(MotionActive)UiMotion.Enter(status,0,4,1,130);if(shareStatusTimer==null){shareStatusTimer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};shareStatusTimer.Tick+=delegate{shareStatusTimer.Stop();status.Visibility=Visibility.Collapsed;};}shareStatusTimer.Stop();shareStatusTimer.Start();}
  Button ShareChoice(string title,string detail,UIElement icon,string destination) {
   var button=new Button {Tag=destination,Padding=new Thickness(14,12,14,12),Margin=new Thickness(0,0,0,8),HorizontalContentAlignment=HorizontalAlignment.Stretch};button.SetResourceReference(Button.BackgroundProperty,"Surface");
   System.Windows.Automation.AutomationProperties.SetName(button,title);
   var row=new Grid {Width=320};row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(45)});row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(20)});row.Children.Add(icon);
   var labels=new StackPanel {Margin=new Thickness(4,0,0,0)};Grid.SetColumn(labels,1);row.Children.Add(labels);
   var name=new TextBlock {Text=title,FontSize=14,FontWeight=FontWeights.SemiBold};name.SetResourceReference(TextBlock.ForegroundProperty,"Text");labels.Children.Add(name);
   var description=new TextBlock {Text=detail,FontSize=11,Margin=new Thickness(0,4,0,0)};description.SetResourceReference(TextBlock.ForegroundProperty,"Muted");labels.Children.Add(description);
   var arrow=new TextBlock {Text="›",FontSize=20,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetColumn(arrow,2);row.Children.Add(arrow);button.Content=row;return button;
  }
  void FillSharePackage(DataPackage data) {
   data.Properties.Title=shareContent.Title;data.Properties.Description=shareContent.Text.Length>120?shareContent.Text.Substring(0,120):shareContent.Text;
   if(!string.IsNullOrWhiteSpace(shareContent.Text))data.SetText(shareContent.Text);
   if(!string.IsNullOrWhiteSpace(shareContent.Html))data.SetHtmlFormat(HtmlFormatHelper.CreateHtmlFormat(shareContent.Html));
   if(shareFiles.Count>0)data.SetStorageItems(shareFiles,true);
   data.RequestedOperation=DataPackageOperation.Copy;
  }
  [ComImport,Guid("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  interface IDataTransferManagerInterop {
   DataTransferManager GetForWindow(IntPtr window,ref Guid iid);
   void ShowShareUIForWindow(IntPtr window);
  }
 }
}
