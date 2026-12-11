using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace Nota {
 public partial class MainWindow {
  DispatcherTimer suiteTimer;
  string suiteRequestStamp,suiteStatus;
  void InitializeWeSuite(){
   if(store.Suite==null)return;
   try{store.Suite.Workspace.Register("nota",System.Reflection.Assembly.GetExecutingAssembly().Location,store.Root);}catch(Exception e){ShowShareStatus(L.T("WeSuite · ")+e.Message);}
   suiteTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
   suiteTimer.Tick+=delegate{RefreshWeSuite();};suiteTimer.Start();Closed+=delegate{suiteTimer.Stop();store.Suite.Dispose();};
  }
  void RefreshWeSuite(){
   if(store.Suite==null||editing!=null||selecting||sharing||Application.Current!=null&&Application.Current.Windows.Cast<Window>().Any(w=>w!=this&&w.IsVisible))return;
   try{
    if(!string.IsNullOrEmpty(store.SuiteError)||store.Suite.HasExternalChanges()){
     string before=store.Snapshot();store.Save();
     if(store.Snapshot()!=before){foreach(var c in store.Data.Chats)c.RefreshPreview();RefreshChatList();Refresh(false);}
    }
    if(!string.IsNullOrEmpty(store.SuiteError)){
     string message=L.T("Saved in Nota. WeSuite will retry: ")+store.SuiteError;
     if(message!=suiteStatus){suiteStatus=message;ShowShareStatus(message);}return;
    }
    suiteStatus=null;ProcessSuiteRequests();
   }catch(Exception e){if(suiteStatus!=e.Message){suiteStatus=e.Message;ShowShareStatus(L.T("WeSuite · ")+e.Message);}}
  }
  void ProcessSuiteRequests(){
   string directory=Path.Combine(store.Suite.Workspace.Root,"apps","nota");if(!Directory.Exists(directory))return;
   string stamp=string.Join(";",Directory.GetFiles(directory,"*.wedata").OrderBy(p=>p).Select(p=>{var f=new FileInfo(p);return f.Name+":"+f.LastWriteTimeUtc.Ticks+":"+f.Length;}));
   if(stamp==suiteRequestStamp)return;bool pending=false;
   foreach(var request in store.Suite.Workspace.List<WeSuite.AppRequest>("apps/nota").Where(r=>r.Value.Kind=="open-note"&&!r.Value.Handled)){
    var destination=store.Data.Chats.FirstOrDefault(c=>c.Entries.Any(n=>n.Id==request.Value.Target));if(destination==null){pending=true;continue;}
    Switch(destination);ShowWindow();var target=destination.Entries.First(n=>n.Id==request.Value.Target);Dispatcher.BeginInvoke(new Action(()=>entries.ScrollIntoView(target)),DispatcherPriority.Loaded);
    request.Value.Handled=true;store.Suite.Workspace.Write("apps/nota",request.Value.Id,request.Value,request.Revision);
   }
   if(!pending)suiteRequestStamp=stamp;
  }
  void AddToWeMaps(Entry entry){
   if(store.Suite==null||chat.IsNetwork)return;
   try{
    store.Save();if(!string.IsNullOrEmpty(store.SuiteError))throw new IOException(store.SuiteError);
    string app=store.Suite.Workspace.InstalledApp("wemaps");
    if(app==null){Notice("WeMaps",L.T("The note is in WeSuite. Install or open WeMaps with this workspace, then choose Link a Nota note."));return;}
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(app,"--data "+UpdateFiles.Quote(store.Suite.Workspace.Root)+" --note "+entry.Id){UseShellExecute=false});
   }catch(Exception e){Error(e);}
  }
 }
}
