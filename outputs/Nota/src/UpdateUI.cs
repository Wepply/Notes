using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Nota {
 public partial class MainWindow {
  CancellationTokenSource updateCancellation=new CancellationTokenSource();
  bool updateBusy,updateStarted,updateRestarting;string updateStage,updateJobPath;AppRelease pendingRelease;DispatcherTimer updateRestartTimer;
  void InitializeUpdates() {
   var version=Find<TextBlock>("AppVersionLabel");version.Text=AppVersion.Name;version.ToolTip=L.T("Installed version · updates come from GitHub releases");
   Find<Button>("UpdateAction").Click+=delegate{if(updateStage!=null)TryRestartForUpdate();else StartUpdateCheck(true);};
   Find<Button>("ReleaseInfo").Click+=delegate{ShowReleaseNotes();};
   var menu=CreateMenu();var retry=new MenuItem{Header=L.T("Check for updates")};retry.Click+=delegate{StartUpdateCheck(true);};menu.Items.Add(retry);
   var download=new MenuItem{Header=L.T("Open releases on GitHub")};download.Click+=delegate{OpenReleasePage();};menu.Items.Add(download);
   Find<Button>("UpdateAction").ContextMenu=menu;
   version.MouseLeftButtonUp+=delegate{StartUpdateCheck(true);};
  }
  void OpenReleasePage(){try{Process.Start(new ProcessStartInfo(ReleasePolicy.ReleasesUrl){UseShellExecute=true});}catch(Exception e){ShowShareStatus(e.Message);}}
  void ShowReleaseNotes(){var dialog=CreateDialog(L.T("Release notes · ")+AppVersion.Name,560,470,true);var body=new Grid{Margin=new Thickness(22)};body.RowDefinitions.Add(new RowDefinition());body.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});var notes=new TextBox{Text=L.T("Loading release notes…"),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,BorderThickness=new Thickness(0),Background=System.Windows.Media.Brushes.Transparent,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};body.Children.Add(notes);var open=DialogButton(L.T("Open on GitHub"));open.HorizontalAlignment=HorizontalAlignment.Right;open.Margin=new Thickness(0,16,0,0);open.Click+=delegate{OpenReleasePage();};Grid.SetRow(open,1);body.Children.Add(open);dialog.Body=body;LoadReleaseNotes(dialog,notes);OpenDialog(dialog);}
  async void LoadReleaseNotes(NotaDialog dialog,TextBox body){try{string notes=await Task.Run(()=>new UpdateClient(updateCancellation.Token).Notes(AppVersion.Name));body.Text=string.IsNullOrWhiteSpace(notes)?L.T("Release notes will be available when this version is published."):notes;}catch{body.Text=L.T("Release notes are not available offline. You can open them on GitHub when the connection is restored.");}}
  void UpdateStatus(string message,string action,int progress) {
   Find<StackPanel>("UpdatePanel").Visibility=string.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;
   var label=Find<TextBlock>("UpdateLabel");label.Text=message;label.ToolTip=message;
   var button=Find<Button>("UpdateAction");button.Content=action;button.Visibility=string.IsNullOrEmpty(action)?Visibility.Collapsed:Visibility.Visible;
   var bar=Find<ProgressBar>("UpdateProgress");bar.Visibility=progress<0?Visibility.Collapsed:Visibility.Visible;bar.IsIndeterminate=progress==0;bar.Value=progress;
  }
  public async void StartUpdateCheck(bool manual) {
   if(updateBusy||quitting)return;
   if(updateStage!=null){if(manual)TryRestartForUpdate();return;}
   updateBusy=true;
   try {
    if(manual)UpdateStatus(L.T("Checking for updates…"),null,0);
    var client=new UpdateClient(updateCancellation.Token);
    pendingRelease=await Task.Run(()=>{UpdateFiles.Prune();return client.Check();});
    if(quitting)return;
    if(pendingRelease==null){UpdateStatus(manual?L.T("Nota is up to date"):null,null,-1);return;}
    var previous=UpdateInstaller.LastResult(Assembly.GetExecutingAssembly().Location);
    if(!manual&&previous!=null&&!previous.Success&&previous.Name==pendingRelease.name){UpdateStatus(L.T("Update available · ")+pendingRelease.name,L.T("Update Nota"),-1);Find<Button>("UpdateAction").ToolTip=previous.Error+L.T("\nRight-click to download manually.");return;}
    UpdateStatus(L.T("Downloading ")+pendingRelease.name+"…",null,0);
    int last=-1;var progress=new Progress<int>(value=>{if(!quitting&&value!=last){last=value;UpdateStatus(L.T("Update · ")+value+"%",null,Math.Max(1,value));}});
    updateStage=await Task.Run(()=>client.Download(pendingRelease,value=>((IProgress<int>)progress).Report(value)));
    if(quitting)return;
    UpdateStatus(L.T("Ready · ")+pendingRelease.name,L.T("Restart and update"),-1);
    TryRestartForUpdate();
   }catch(OperationCanceledException){}catch(Exception e){
    if(!quitting){UpdateStatus(pendingRelease==null?L.T("Update check unavailable"):L.T("Update failed"),L.T("Update Nota"),-1);Find<Button>("UpdateAction").ToolTip=e.Message+L.T("\nRight-click to open the manual download on GitHub.");}
   }finally{updateBusy=false;}
  }
  async void TryRestartForUpdate() {
   if(updateStage==null||pendingRelease==null||quitting||updateRestarting)return;
   if(sharing||Application.Current.Windows.Cast<Window>().Any(w=>w!=this&&w!=desktopWindow&&w.IsVisible)) {
    UpdateStatus(L.T("Ready · finish sharing or close settings to update"),L.T("Restart and update"),-1);
    if(updateRestartTimer==null){updateRestartTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};updateRestartTimer.Tick+=delegate{TryRestartForUpdate();};}updateRestartTimer.Start();return;
   }
   if(updateRestartTimer!=null)updateRestartTimer.Stop();
   updateRestarting=true;bool committed=false;
   try {
    draftTimer.Stop();if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;RememberConversation();if(!Save())return;
    string mode=desktopMode?(desktopCollapsed?"orb":"bar"):(chatLocked?"locked":"normal");
    updateJobPath=UpdateInstaller.Prepare(updateStage,Assembly.GetExecutingAssembly().Location,store.Root,pendingRelease.name,mode,!PresentationWindow.IsVisible||WindowState==WindowState.Minimized,store.Suite==null?null:store.Suite.Workspace.Root);
    using(var helper=UpdateInstaller.Start(updateJobPath)){
     if(helper==null)throw new IOException(L.T("Could not start the update."));
     bool ready=await Task.Run(()=>{for(int i=0;i<100;i++){if(helper.HasExited)return false;string flag=Path.Combine(updateStage,"waiting");if(File.Exists(flag)&&File.ReadAllText(flag)==pendingRelease.name)return true;Thread.Sleep(50);}return false;});
     if(quitting)return;if(!ready)throw new IOException(L.T("The updater is not ready. Nota will stay open."));
     if(sharing||Application.Current.Windows.Cast<Window>().Any(w=>w!=this&&w!=desktopWindow&&w.IsVisible))throw new IOException(L.T("Close settings and click Restart and update."));
     // Keep anything typed while the helper was starting, too.
     if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;RememberConversation();if(!Save())return;
     committed=true;FinishQuit(true);
    }
   }catch(Exception e){if(!quitting){UpdateStatus(L.T("Restart failed"),L.T("Restart and update"),-1);Find<Button>("UpdateAction").ToolTip=e.Message+L.T("\nRight-click to download manually.");}}
   finally{if(!committed)CancelUpdateRestart();updateRestarting=false;}
  }
  void CancelUpdateRestart(){if(updateJobPath==null)return;try{File.WriteAllText(Path.Combine(Path.GetDirectoryName(updateJobPath),"cancel"),"cancel");}catch{}}
  public void StartUpdates(string[] args) {
   if(updateStarted)return;updateStarted=true;
   try{UpdateInstaller.Ready(args);}catch{Application.Current.Shutdown(1);return;}
   if(args.Contains("--skip-update-once")) {
    var result=UpdateInstaller.LastResult(Assembly.GetExecutingAssembly().Location);
    if(result!=null&&!result.Success&&!args.Contains("--after-update")){UpdateStatus(L.T("Update failed"),L.T("Update Nota"),-1);Find<Button>("UpdateAction").ToolTip=result.Error+L.T("\nRight-click to download manually.");}
    return;
   }
   StartUpdateCheck(false);
  }
  public void RestoreUpdateMode(string[] args) {
   int at=Array.IndexOf(args,"--resume-mode");if(at<0||at+1>=args.Length)return;string mode=args[at+1];
   if(mode=="bar"||mode=="orb"){EnterDesktopMode(true);if(mode=="orb")CollapseDesktopOrb();else RestDesktop();}
   else if(mode=="locked")ToggleChatLock();
  }
 }
}
