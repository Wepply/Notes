using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Nota {
 public sealed class UpdateJob {
  public string Target,Data,Name,PreviousHash,Mode,SuiteRoot;public int Parent;public long ParentStarted;public bool Background;
  public Dictionary<string,string> Files;
 }
 public sealed class UpdateResult {public string Name,Error;public bool Success;}
 public static class UpdateInstaller {
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
  public static string ResultPath(string target){string key;using(var sha=System.Security.Cryptography.SHA256.Create())key=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(target).ToUpperInvariant()))).Replace("-","");return Path.Combine(UpdateFiles.Root,key+".json");}
  public static UpdateResult LastResult(string target){try{return Json.Deserialize<UpdateResult>(File.ReadAllText(ResultPath(target)));}catch{return null;}}
  public static void Result(string target,UpdateResult value){Directory.CreateDirectory(UpdateFiles.Root);string file=ResultPath(target),temp=file+".tmp";File.WriteAllText(temp,Json.Serialize(value));if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
  public static string Prepare(string stage,string target,string data,string name,string mode,bool background,string suiteRoot=null) {
   UpdateFiles.ValidateStage(stage);UpdateFiles.VerifyVersion(Path.Combine(stage,"payload","Nota.exe"),name);
   UpdateFiles.RejectLinks(target);var parent=Process.GetCurrentProcess();
   var job=new UpdateJob{Target=Path.GetFullPath(target),Data=Path.GetFullPath(data),Name=name,Mode=mode,Background=background,Parent=parent.Id,ParentStarted=parent.StartTime.ToUniversalTime().Ticks,PreviousHash=UpdateFiles.Hash(target),Files=new Dictionary<string,string>()};
   job.SuiteRoot=suiteRoot==null?null:Path.GetFullPath(suiteRoot);
   foreach(string file in Directory.GetFiles(Path.Combine(stage,"payload"))){string leaf=Path.GetFileName(file);if(!UpdateFiles.Names.Contains(leaf))throw new IOException(L.T("Unexpected file in update."));job.Files.Add(leaf,UpdateFiles.Hash(file));}
   foreach(string flag in new[]{"waiting","ready","cancel"}){string file=Path.Combine(stage,flag);if(File.Exists(file))File.Delete(file);}
   string path=Path.Combine(stage,"job.json");File.WriteAllText(path,Json.Serialize(job));ReadJob(path);
   string helper=Path.Combine(stage,"UpdateHost.exe");File.Copy(Assembly.GetExecutingAssembly().Location,helper,true);
   string config=Assembly.GetExecutingAssembly().Location+".config";if(File.Exists(config))File.Copy(config,helper+".config",true);return path;
  }
  static UpdateJob ReadJob(string path) {
   string stage=Path.GetDirectoryName(Path.GetFullPath(path));UpdateFiles.ValidateStage(stage);
   if(Path.GetFileName(path)!="job.json"||new FileInfo(path).Length>32768)throw new IOException(L.T("Invalid update instructions."));
   var job=Json.Deserialize<UpdateJob>(File.ReadAllText(path));
   if(job==null||!Path.IsPathRooted(job.Target)||!Path.IsPathRooted(job.Data)||!Path.GetFileName(job.Target).Equals("Nota.exe",StringComparison.OrdinalIgnoreCase)||job.Files==null||job.Files.Count<2||job.Files.Count>3||!job.Files.ContainsKey("Nota.exe")||!job.Files.ContainsKey("Nota.exe.config")||job.Files.Keys.Any(k=>!UpdateFiles.Names.Contains(k)))throw new IOException(L.T("Invalid update destination."));
   if(job.SuiteRoot!=null){if(!Path.IsPathRooted(job.SuiteRoot))throw new IOException(L.T("Invalid update destination."));UpdateFiles.RejectLinks(job.SuiteRoot);}
   AppVersion.Parse(job.Name);UpdateFiles.RejectLinks(job.Target);UpdateFiles.RejectLinks(Path.Combine(stage,"payload"));return job;
  }
  public static Process Start(string jobPath) {return Process.Start(new ProcessStartInfo(Path.Combine(Path.GetDirectoryName(jobPath),"UpdateHost.exe"),"--apply-update "+UpdateFiles.Quote(jobPath)){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden});}
  public static bool Handle(string[] args) {
   int at=Array.IndexOf(args,"--apply-update");if(at<0)return false;
   try{if(at+1>=args.Length)throw new IOException(L.T("Missing instructions."));Apply(args[at+1]);}catch{Environment.ExitCode=1;}return true;
  }
  static void Apply(string path) {
   var job=ReadJob(path);string stage=Path.GetDirectoryName(Path.GetFullPath(path));
   if(!string.Equals(Path.GetFullPath(Assembly.GetExecutingAssembly().Location),Path.Combine(stage,"UpdateHost.exe"),StringComparison.OrdinalIgnoreCase))throw new IOException(L.T("Start the updater from its own folder."));
   bool exited=false;
   try {
    foreach(var pair in job.Files)UpdateFiles.VerifyHash(Path.Combine(stage,"payload",pair.Key),pair.Value);
    UpdateFiles.VerifyVersion(Path.Combine(stage,"payload","Nota.exe"),job.Name);
    File.WriteAllText(Path.Combine(stage,"waiting"),job.Name);
    try {using(var parent=Process.GetProcessById(job.Parent)){
     if(parent.StartTime.ToUniversalTime().Ticks!=job.ParentStarted)throw new IOException(L.T("The instance to update has changed."));
     int attempts=0;while(!parent.WaitForExit(100)){if(File.Exists(Path.Combine(stage,"cancel")))return;if(++attempts>=300)throw new IOException(L.T("Nota is still open. Save your changes and try again."));}
    }}catch(ArgumentException){}exited=true;
    if(File.Exists(Path.Combine(stage,"cancel")))return;
    // Another launch during replacement must not open the same archive.
    string mutexName=MutexName(job.Data);bool acquired;using(var gate=new Mutex(true,mutexName,out acquired)) {
     if(!acquired)throw new IOException(L.T("Nota was reopened during the update."));
     bool held=true;
     try {
      UpdateFiles.VerifyHash(job.Target,job.PreviousHash);
      foreach(var pair in job.Files)UpdateFiles.VerifyHash(Path.Combine(stage,"payload",pair.Key),pair.Value);
      UpdateFiles.VerifyVersion(Path.Combine(stage,"payload","Nota.exe"),job.Name);
      Result(job.Target,new UpdateResult{Name=job.Name,Error=L.T("Update interrupted. Retry from the sidebar.")});
      Process child=null;
      UpdateTransaction.Apply(Path.Combine(stage,"payload"),Path.GetDirectoryName(job.Target),Path.Combine(stage,"backup"),job.Files.Keys.ToArray(),delegate {
       gate.ReleaseMutex();held=false;
       child=Launch(job,path,true);
       string ready=Path.Combine(stage,"ready");bool healthy=false;
       for(int i=0;i<200;i++){if(File.Exists(ready)&&File.ReadAllText(ready)==job.Name&&!child.HasExited){healthy=true;break;}if(child.HasExited)break;Thread.Sleep(100);}
       if(!healthy){if(!child.HasExited){child.Kill();child.WaitForExit(5000);}child.Dispose();throw new IOException(L.T("The new version did not start. The previous version was restored."));}
       child.Dispose();return true;
      });
      Result(job.Target,new UpdateResult{Name=job.Name,Success=true});
      File.WriteAllText(Path.Combine(stage,"complete"),job.Name);
     }finally{if(held)gate.ReleaseMutex();}
    }
   }catch(Exception e){
    try{Result(job.Target,new UpdateResult{Name=job.Name,Error=e.Message});}catch{}
    // Never start a second copy while the original is still open.
    if(exited)try{Launch(job,path,false);}catch{}
    Environment.ExitCode=1;
   }
  }
  static Process Launch(UpdateJob job,string path,bool updated) {
   string arguments="--data "+UpdateFiles.Quote(job.Data)+" --skip-update-once --resume-mode "+UpdateFiles.Quote(job.Mode??"normal");
   if(job.SuiteRoot!=null)arguments+=" --wesuite "+UpdateFiles.Quote(job.SuiteRoot);
   if(job.Background)arguments+=" --background";if(updated)arguments+=" --after-update "+UpdateFiles.Quote(path);
   return Process.Start(new ProcessStartInfo(job.Target,arguments){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(job.Target),WindowStyle=job.Background?ProcessWindowStyle.Hidden:ProcessWindowStyle.Normal});
  }
  public static void Ready(string[] args) {
   int at=Array.IndexOf(args,"--after-update");if(at<0||at+1>=args.Length)return;
   var job=ReadJob(args[at+1]);if(!string.Equals(Path.GetFullPath(job.Target),Path.GetFullPath(Assembly.GetExecutingAssembly().Location),StringComparison.OrdinalIgnoreCase)||AppVersion.Name!=job.Name)throw new IOException(L.T("The running version does not match the update."));
   Installation.RefreshVersion();
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(args[at+1]),"ready"),job.Name);
  }
  public static string MutexName(string data){string hash;using(var sha=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(LocationTransfer.Full(data).ToUpperInvariant()))).Replace("-","").Substring(0,24);return "Local\\Nota-"+hash;}
 }
 public static class UpdateTransaction {
  // Only release binaries participate in rollback. Settings, data and attachments are never copied here.
  public static void Apply(string payload,string target,string backup,string[] names,Func<bool> health) {
   if(names.Any(n=>!UpdateFiles.Names.Contains(n))||names.Distinct().Count()!=names.Length)throw new IOException(L.T("Update file not allowed."));
   UpdateFiles.RejectLinks(target);UpdateFiles.RejectLinks(backup);Directory.CreateDirectory(backup);var existed=new HashSet<string>();var replaced=new List<string>();
   foreach(string name in names){string file=Path.Combine(target,name);UpdateFiles.RejectLinks(file);if(File.Exists(file)){File.Copy(file,Path.Combine(backup,name),false);existed.Add(name);}}
   try {
    foreach(string name in names){Replace(Path.Combine(payload,name),Path.Combine(target,name));replaced.Add(name);}
    if(!health())throw new IOException(L.T("Startup verification failed."));
   }catch(Exception failure){
    var errors=new List<Exception>();foreach(string name in replaced.AsEnumerable().Reverse())try{if(existed.Contains(name))Replace(Path.Combine(backup,name),Path.Combine(target,name));else File.Delete(Path.Combine(target,name));}catch(Exception e){errors.Add(e);}
    if(errors.Count>0)throw new IOException(L.T("Restore incomplete. The previous copy is in ")+backup,new AggregateException(errors));
    throw new IOException(failure.Message,failure);
   }
  }
  static void Replace(string source,string target){string temp=target+".update-"+Guid.NewGuid().ToString("N");try{File.Copy(source,temp,false);if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);}finally{if(File.Exists(temp))File.Delete(temp);}}
 }
}
