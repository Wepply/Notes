using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Nota {
 public class AppLocationSettings {
  public string DataDirectory {get;set;}
  public static string FileName="Nota.settings.json";
  public static string DataPath(string appFolder) {
   string path=Path.Combine(appFolder,FileName);
   if(!File.Exists(path))return Path.Combine(appFolder,"Dati");
   var settings=new JavaScriptSerializer().Deserialize<AppLocationSettings>(File.ReadAllText(path));
   if(settings==null || string.IsNullOrWhiteSpace(settings.DataDirectory))throw new IOException("Il percorso dati in Nota.settings.json non è valido.");
   return Path.GetFullPath(Path.IsPathRooted(settings.DataDirectory)?settings.DataDirectory:Path.Combine(appFolder,settings.DataDirectory));
  }
  public static void Save(string appFolder,string dataFolder) {
   string file=Path.Combine(appFolder,FileName),temp=file+".tmp";
   File.WriteAllText(temp,new JavaScriptSerializer().Serialize(new AppLocationSettings {DataDirectory=Path.GetFullPath(dataFolder)}));
   if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
  }
 }
 public static class LocationTransfer {
  public static string Full(string path) {return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;}
  public static bool Same(string a,string b) {return string.Equals(Full(a),Full(b),StringComparison.OrdinalIgnoreCase);}
  static bool Inside(string child,string parent) {return Full(child).StartsWith(Full(parent),StringComparison.OrdinalIgnoreCase);}
  public static void Validate(string currentApp,string currentData,string appFolder,string dataFolder) {
   appFolder=Full(appFolder);dataFolder=Full(dataFolder);
   if(Same(appFolder,dataFolder))throw new IOException("Scegli una cartella separata per i dati, per esempio una sottocartella Dati.");
   if(Inside(appFolder,currentData)||Inside(appFolder,dataFolder))throw new IOException("La cartella dell'app non può stare dentro l'archivio dati.");
   if(!Same(dataFolder,currentData)) {
    if(Inside(dataFolder,currentData)||Inside(currentData,dataFolder))throw new IOException("Scegli una destinazione dati separata dall'archivio attuale.");
    if(Directory.Exists(dataFolder)&&Directory.EnumerateFileSystemEntries(dataFolder).Any())throw new IOException("La nuova cartella dati deve essere vuota. L'archivio esistente non viene sovrascritto.");
   }
   if(!Same(appFolder,currentApp)) {
    foreach(string name in new[]{"Nota.exe","Nota.exe.config",AppLocationSettings.FileName})if(File.Exists(Path.Combine(appFolder,name)))throw new IOException("La destinazione contiene già Nota. Scegli una cartella diversa.");
   }
   RejectLinks(currentData);RejectLinks(appFolder);RejectLinks(dataFolder);
  }
  static void RejectLinks(string path) {
   for(var d=new DirectoryInfo(Path.GetFullPath(path));d!=null;d=d.Parent)
    if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Scegli una cartella diretta, senza collegamenti o junction.");
  }
  static void CopyTree(string source,string destination) {
   Directory.CreateDirectory(destination);
   foreach(string entry in Directory.EnumerateFileSystemEntries(source)) {
    var attributes=File.GetAttributes(entry);
    if((attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("L'archivio contiene un collegamento: "+Path.GetFileName(entry));
    string target=Path.Combine(destination,Path.GetFileName(entry));
    if((attributes&FileAttributes.Directory)!=0)CopyTree(entry,target);else CopyChecked(entry,target);
   }
  }
  static void CopyChecked(string source,string target) {
   File.Copy(source,target,false);
   using(var sha=System.Security.Cryptography.SHA256.Create())using(var input=File.OpenRead(source))using(var output=File.OpenRead(target))
    if(!sha.ComputeHash(input).SequenceEqual(sha.ComputeHash(output)))throw new IOException("Verifica della copia non riuscita: "+Path.GetFileName(source));
  }
  public static void CopyArchive(string source,string destination){
   source=Full(source);destination=Full(destination);RejectLinks(source);RejectLinks(destination);
   if(Same(source,destination))return;if(Inside(source,destination)||Inside(destination,source))throw new IOException("Scegli una cartella dati separata.");
   if(Directory.Exists(destination)&&Directory.EnumerateFileSystemEntries(destination).Any())throw new IOException("La cartella dati deve essere vuota.");
   string staging=Path.Combine(Path.GetDirectoryName(destination.TrimEnd(Path.DirectorySeparatorChar)),".nota-"+Guid.NewGuid().ToString("N").Substring(0,16));CopyTree(source,staging);
   if(Directory.Exists(destination))Directory.Delete(destination,false);Directory.Move(staging,destination.TrimEnd(Path.DirectorySeparatorChar));
  }
  public static string Prepare(string currentExe,string currentData,string appFolder,string dataFolder) {
   string currentApp=Path.GetDirectoryName(currentExe);appFolder=Full(appFolder);dataFolder=Full(dataFolder);
   Validate(currentApp,currentData,appFolder,dataFolder);
   // Originals are retained. Only publish the new archive after all files pass verification.
   if(!Same(dataFolder,currentData))CopyArchive(currentData,dataFolder);
   Directory.CreateDirectory(appFolder);
   if(!Same(appFolder,currentApp)) {
    CopyChecked(currentExe,Path.Combine(appFolder,"Nota.exe"));
    string config=currentExe+".config";if(File.Exists(config))CopyChecked(config,Path.Combine(appFolder,"Nota.exe.config"));
   }
   AppLocationSettings.Save(appFolder,dataFolder);
   return Path.Combine(appFolder,Same(appFolder,currentApp)?Path.GetFileName(currentExe):"Nota.exe");
  }
 }
}
