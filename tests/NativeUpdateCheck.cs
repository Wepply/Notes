using System;using System.Diagnostics;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Text;using System.Threading;using System.Web.Script.Serialization;using Nota;
class NativeUpdateCheck {
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();[DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformation(IntPtr handle,int index,StringBuilder buffer,int length,out int needed);
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer();static string log;
 static void Check(bool value,string label){if(!value)throw new Exception(label);File.AppendAllText(log,"PASS "+label+Environment.NewLine);}
 static void Run(bool fail,string mode) {
  string source=typeof(Store).Assembly.Location,root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-update-"+Guid.NewGuid().ToString("N")),target=Path.Combine(root,"app","Nota.exe"),data=Path.Combine(root,"data with spaces & notes");Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(source,target);File.WriteAllText(target+".config","<?xml version=\"1.0\"?><configuration><startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\"/></startup></configuration>");AppLocationSettings.Save(Path.GetDirectoryName(target),data);
  var store=new Store(data);store.Data.Chats[0].Draft="Bozza da conservare";store.Data.Appearance.DesktopLogoMode="Black";store.Save();string settings=File.ReadAllText(Path.Combine(Path.GetDirectoryName(target),AppLocationSettings.FileName));
  string stage=UpdateFiles.NewStage(),payload=Path.Combine(stage,"payload");Directory.CreateDirectory(payload);File.Copy(fail?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FailedUpdate.exe"):source,Path.Combine(payload,"Nota.exe"));File.Copy(target+".config",Path.Combine(payload,"Nota.exe.config"));
  string suite=Path.Combine(root,"synthetic suite");string jobPath=UpdateInstaller.Prepare(stage,target,data,AppVersion.Name,mode,true,suite);
  using(var parent=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--parent"){UseShellExecute=false,CreateNoWindow=true})){
   var job=Json.Deserialize<UpdateJob>(File.ReadAllText(jobPath));job.Parent=parent.Id;job.ParentStarted=parent.StartTime.ToUniversalTime().Ticks;File.WriteAllText(jobPath,Json.Serialize(job));
   using(var helper=UpdateInstaller.Start(jobPath)){Check(helper.WaitForExit(12000),"Il processo di aggiornamento termina nel tempo previsto");Check(helper.ExitCode==(fail?1:0),fail?"Il candidato che non parte viene riconosciuto":"Il candidato avviato conferma la propria salute");}
  }
  Thread.Sleep(500);var running=Process.GetProcessesByName("Nota").Where(p=>{try{return p.MainModule.FileName==target;}catch{return false;}}).ToArray();
  try{
   Check(running.Length==1,"Una sola istanza riaperta sul percorso corretto");var result=UpdateInstaller.LastResult(target);Check(result!=null&&result.Success==!fail,"Esito persistente per il pulsante di recupero");
   Check(UpdateFiles.Hash(target)==UpdateFiles.Hash(source),fail?"Rollback reale ripristina il binario precedente":"Sostituzione reale conserva il binario atteso");
   Check(new Store(data).Data.Chats[0].Draft=="Bozza da conservare"&&File.ReadAllText(Path.Combine(Path.GetDirectoryName(target),AppLocationSettings.FileName))==settings,"Bozza e percorso dati preservati dopo il riavvio");
   Check(File.Exists(Path.Combine(stage,"ready"))==!fail,"Conferma di avvio solo dalla nuova app corretta · "+mode);
   Check(File.Exists(Path.Combine(suite,"profile","identity.wedata")),"Shared workspace path survives update and rollback");
  }finally{foreach(var p in running){if(!p.HasExited){p.Kill();p.WaitForExit(3000);}p.Dispose();}UpdateFiles.DeleteStage(stage);File.Delete(UpdateInstaller.ResultPath(target));}
 }
 [STAThread]static int Main(string[] args){if(args.Contains("--parent")){Thread.Sleep(800);return 0;}log=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-update.log");try{
  var desktop=new StringBuilder(256);int needed;GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()),2,desktop,512,out needed);if(!desktop.ToString().StartsWith("Nota-QA-"))throw new Exception("Test consentito solo nel desktop di prova isolato");
  File.WriteAllText(log,"Aggiornamento e rollback su desktop isolato, nessun accesso all'archivio utente."+Environment.NewLine);Run(false,"normal");Run(false,"bar");Run(false,"orb");Run(true,"normal");File.AppendAllText(log,"NATIVE UPDATE CHECK PASSED"+Environment.NewLine);return 0;
 }catch(Exception e){File.AppendAllText(log,e+Environment.NewLine);return 1;}}
}
