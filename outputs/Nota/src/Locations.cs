using System;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Nota {
 public class AppLocationSettings {
  public string DataDirectory {get;set;}
  public bool WeSuiteInitialized {get;set;}
  public static bool SuiteInitialized(string appFolder){string path=Path.Combine(appFolder,FileName);if(!File.Exists(path))return false;var settings=new JavaScriptSerializer().Deserialize<AppLocationSettings>(File.ReadAllText(path));return settings!=null&&settings.WeSuiteInitialized;}
  public static string FileName="Nota.settings.json";
  public static string DataPath(string appFolder) {
   string path=Path.Combine(appFolder,FileName);
   if(!File.Exists(path))return Path.Combine(appFolder,"Dati");
   var settings=new JavaScriptSerializer().Deserialize<AppLocationSettings>(File.ReadAllText(path));
   if(settings==null || string.IsNullOrWhiteSpace(settings.DataDirectory))throw new IOException(L.T("The data path in Nota.settings.json is invalid."));
   return Path.GetFullPath(Path.IsPathRooted(settings.DataDirectory)?settings.DataDirectory:Path.Combine(appFolder,settings.DataDirectory));
  }
  public static void Save(string appFolder,string dataFolder) {
   string file=Path.Combine(appFolder,FileName),temp=file+".tmp";
   File.WriteAllText(temp,new JavaScriptSerializer().Serialize(new AppLocationSettings {DataDirectory=Path.GetFullPath(dataFolder),WeSuiteInitialized=true}));
   if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
  }
 }
 public static class LocationTransfer {
  public static string Full(string path) {return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;}
  public static bool Same(string a,string b) {return string.Equals(Full(a),Full(b),StringComparison.OrdinalIgnoreCase);}
  static bool Inside(string child,string parent) {return Full(child).StartsWith(Full(parent),StringComparison.OrdinalIgnoreCase);}
  public static void Validate(string currentApp,string currentData,string appFolder,string dataFolder) {
   appFolder=Full(appFolder);dataFolder=Full(dataFolder);
   if(Same(appFolder,dataFolder))throw new IOException(L.T("Choose a separate data folder, such as a Dati subfolder."));
   if(Inside(appFolder,currentData)||Inside(appFolder,dataFolder))throw new IOException(L.T("The app folder cannot be inside the data archive."));
   if(!Same(dataFolder,currentData)) {
    if(Inside(dataFolder,currentData)||Inside(currentData,dataFolder))throw new IOException(L.T("Choose a data destination outside the current archive."));
    if(Directory.Exists(dataFolder)&&Directory.EnumerateFileSystemEntries(dataFolder).Any())throw new IOException(L.T("The new data folder must be empty. Existing archives are never overwritten."));
   }
   if(!Same(appFolder,currentApp)) {
    foreach(string name in new[]{"Nota.exe","Nota.exe.config",AppLocationSettings.FileName})if(File.Exists(Path.Combine(appFolder,name)))throw new IOException(L.T("The destination already contains Nota. Choose another folder."));
   }
   RejectLinks(currentData);RejectLinks(appFolder);RejectLinks(dataFolder);
  }
  static void RejectLinks(string path) {
   for(var d=new DirectoryInfo(Path.GetFullPath(path));d!=null;d=d.Parent)
    if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("Choose a direct folder, without links or junctions."));
  }
  static void CopyTree(string source,string destination) {
   Directory.CreateDirectory(destination);
   foreach(string entry in Directory.EnumerateFileSystemEntries(source)) {
    var attributes=File.GetAttributes(entry);
    if((attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("The archive contains a link: ")+Path.GetFileName(entry));
    string target=Path.Combine(destination,Path.GetFileName(entry));
    if((attributes&FileAttributes.Directory)!=0)CopyTree(entry,target);else CopyChecked(entry,target);
   }
  }
  static void CopyChecked(string source,string target) {
   File.Copy(source,target,false);
   using(var sha=System.Security.Cryptography.SHA256.Create())using(var input=File.OpenRead(source))using(var output=File.OpenRead(target))
    if(!sha.ComputeHash(input).SequenceEqual(sha.ComputeHash(output)))throw new IOException(L.T("Copy verification failed: ")+Path.GetFileName(source));
  }
  public static void CopyArchive(string source,string destination){
   source=Full(source);destination=Full(destination);RejectLinks(source);RejectLinks(destination);
   if(Same(source,destination))return;if(Inside(source,destination)||Inside(destination,source))throw new IOException(L.T("Choose a separate data folder."));
   if(Directory.Exists(destination)&&Directory.EnumerateFileSystemEntries(destination).Any())throw new IOException(L.T("The data folder must be empty."));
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
