using System;using System.IO;using System.Linq;using System.Threading;using Microsoft.Win32;
namespace Nota {
 public static class SuiteLocation {
  public static string Root {get{try{using(var key=Registry.CurrentUser.OpenSubKey(@"Software\WeSuite")){var root=key==null?null:key.GetValue("Workspace") as string;return string.IsNullOrWhiteSpace(root)?WeSuite.Workspace.DefaultRoot:Path.GetFullPath(root);}}catch(System.Security.SecurityException){return WeSuite.Workspace.DefaultRoot;}catch(UnauthorizedAccessException){return WeSuite.Workspace.DefaultRoot;}}}
  // Called before opening a Store. Copy verified data, retain the old archive.
  public static string Prepare(string source,string suiteRoot,string appFolder){string target=Path.Combine(suiteRoot,"notes","conversations");if(LocationTransfer.Same(source,target))return target;
   if(AppLocationSettings.SuiteInitialized(appFolder))return source;
   if(LocationTransfer.Same(source,Path.Combine(appFolder,"Dati"))){AppLocationSettings.Save(appFolder,source);return source;}
   string hash;using(var sha=System.Security.Cryptography.SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(LocationTransfer.Full(source).ToUpperInvariant()))).Replace("-","").Substring(0,24);
   using(var gate=new Mutex(false,"Local\\Nota-"+hash)){bool held;try{held=gate.WaitOne(0);}catch(AbandonedMutexException){held=true;}if(!held)return source;try{
    bool existing=File.Exists(Path.Combine(source,"archivio.json"))||File.Exists(Path.Combine(source,"note.json"));
    if(existing){if(Directory.Exists(target)&&Directory.EnumerateFileSystemEntries(target).Any())return source;Directory.CreateDirectory(Path.GetDirectoryName(target));LocationTransfer.CopyArchive(source,target);}
    else Directory.CreateDirectory(target);
    AppLocationSettings.Save(appFolder,target);return target;
   }finally{gate.ReleaseMutex();}}
  }
 }
}
