using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace Nota {
 public class IntegrationOption {public bool Enabled {get;set;}public string LaunchTarget {get;set;}}
 public class AppPreferences {
  public List<string> WeSuiteKnownIds{get;set;}
  public Dictionary<string,long> WeSuiteRemoved{get;set;}
  public string Language {get;set;}
  public Dictionary<string,IntegrationOption> Integrations {get;set;}
  public List<string> HoverActions {get;set;}
  public static readonly string[] AllExtra={"quote","share","codex","claude","edit","toggle","pin","keep","copy","select-start","side","delete"};
  public List<string> ExtraActions {get;set;}
  public int ChatRetentionDays{get;set;}public int NoteRetentionDays{get;set;}public bool NearbyEnabled {get;set;}public bool OnlyOnlineChats {get;set;}public bool OpenAtLatest {get;set;}public List<string> CollapsedSections {get;set;}
  public string DeviceId {get;set;}
  public string DeviceName {get;set;}
  public AppPreferences(){Language=L.Language;ExtraActions=new List<string>(AllExtra);ChatRetentionDays=7;NoteRetentionDays=14;CollapsedSections=new List<string>();Integrations=new Dictionary<string,IntegrationOption>();HoverActions=new List<string>{"quote","share","codex","claude","edit","toggle","more"};DeviceId=Guid.NewGuid().ToString("N");DeviceName=Environment.MachineName;}
  public void Normalize(){Language=Language=="en"?"en":"it";ExtraActions=(ExtraActions??new List<string>()).Where(AllExtra.Contains).Distinct().Concat(AllExtra.Except(ExtraActions??new List<string>())).ToList();if(!Retention.Days.Contains(ChatRetentionDays))ChatRetentionDays=7;if(!Retention.Days.Contains(NoteRetentionDays))NoteRetentionDays=14;CollapsedSections=(CollapsedSections??new List<string>()).Select(L.Key).Distinct().ToList();Integrations=Integrations??new Dictionary<string,IntegrationOption>();foreach(string id in new[]{"codex","claude","teams"})if(!Integrations.ContainsKey(id)||Integrations[id]==null)Integrations[id]=new IntegrationOption();HoverActions=(HoverActions??new List<string>()).Where(a=>new[]{"quote","share","codex","claude","edit","toggle","more"}.Contains(a)).Distinct().ToList();if(!HoverActions.Contains("more"))HoverActions.Add("more");Guid parsed;if(!Guid.TryParseExact(DeviceId,"N",out parsed))DeviceId=Guid.NewGuid().ToString("N");DeviceName=new string((DeviceName??"").Where(c=>!char.IsControl(c)).ToArray());DeviceName=string.IsNullOrWhiteSpace(DeviceName)?Environment.MachineName:DeviceName.Trim().Substring(0,Math.Min(64,DeviceName.Trim().Length));}
  public bool Connected(string id){IntegrationOption option;return id=="teams"||(Integrations!=null&&Integrations.TryGetValue(id,out option)&&option!=null&&option.Enabled);}
 }
 public class StoredSettings {public Appearance Appearance {get;set;}public AppPreferences Preferences {get;set;}public bool SidebarCollapsed {get;set;}public double SidebarWidth {get;set;}}
 public class StoredIndex {public int Version {get;set;}public string Selected {get;set;}public List<ChatIndex> Chats {get;set;}public List<ChatTag> Tags {get;set;}}
 public class ChatIndex {public string Kind{get;set;}public string NetworkName{get;set;}public List<string> Members{get;set;}public string Owner{get;set;}public bool LocalAlias{get;set;}public string Id {get;set;}public string Name {get;set;}public bool Pinned {get;set;}public List<string> TagIds {get;set;}}
 public class StoredChat {public string Id {get;set;}public List<Entry> Entries {get;set;}}
 public class StoredDraft {public SavedReadingPosition Reading{get;set;}public string Text {get;set;}public List<string> Images {get;set;}public Quote Quote {get;set;}}
 public class StorageWrite {public string Path {get;set;}public string Hash {get;set;}}
 public class StorageJournal {public List<StorageWrite> Files {get;set;}}

 // A small write-ahead transaction. Changed files are flushed before the journal
 // becomes visible; recovery rolls that journal forward before reading any data.
 public sealed class FileArchive {
  readonly string root;readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=64000000};
  readonly Dictionary<string,string> hashes=new Dictionary<string,string>();
  string Pending {get{return System.IO.Path.Combine(root,".pending");}}
  public FileArchive(string directory){root=directory;Directory.CreateDirectory(root);Recover();}
  public static string Hash(byte[] bytes){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}
  string Resolve(string relative){if(!System.Text.RegularExpressions.Regex.IsMatch(relative,@"^(impostazioni\.json|archivio\.json|profilo\.json|rete\.json|(chat|bozze)/[a-fA-F0-9]{32}\.(json|nota))$"))throw new IOException(L.T("Invalid archive path."));return System.IO.Path.Combine(root,relative.Replace('/',System.IO.Path.DirectorySeparatorChar));}
  public static void ValidateId(string id){Guid parsed;if(id==null||id.Length!=32||!Guid.TryParseExact(id,"N",out parsed))throw new IOException(L.T("Invalid chat identifier."));}
  public bool Has(string relative){return File.Exists(Resolve(relative))||File.Exists(Resolve(relative)+".bak");}
  public bool Exists {get{return File.Exists(Resolve("archivio.json"))||File.Exists(Resolve("archivio.json")+".bak");}}
  public string Warning {get;private set;}
  public T Read<T>(string relative,Func<T,bool> valid=null){string file=Resolve(relative);try{return Decode<T>(Encoding.UTF8.GetString(ReadBytes(file,relative)),valid);}catch(Exception e){if(!(e is IOException)&&!(e is ArgumentException)&&!(e is InvalidOperationException))throw;if(!File.Exists(file+".bak"))throw new IOException(L.T("Unreadable file: ")+relative,e);T value=Decode<T>(Encoding.UTF8.GetString(ReadBytes(file+".bak",relative)),valid);if(File.Exists(file))File.Copy(file,file+".corrotto-"+DateTime.UtcNow.Ticks+"-"+Guid.NewGuid().ToString("N").Substring(0,8));File.Copy(file+".bak",file,true);Warning=L.T("Recovered the backup of ")+relative+L.T(". The original has been kept.");return value;}}
  static byte[] ReadBytes(string path,string relative){var data=File.ReadAllBytes(path);return relative.EndsWith(".nota")?ArchiveCodec.Unpack(data):data;}
  T Decode<T>(string text,Func<T,bool> valid=null){var value=json.Deserialize<T>(text);if(value==null||(valid!=null&&!valid(value)))throw new IOException(L.T("Empty or invalid file."));return value;}
  public void Save(IDictionary<string,object> objects){
   Recover();var changed=new Dictionary<string,byte[]>();var newHashes=new Dictionary<string,string>();foreach(var pair in objects){string path=Resolve(pair.Key);var bytes=Encoding.UTF8.GetBytes(json.Serialize(pair.Value));string hash=Hash(bytes),old;if(!hashes.TryGetValue(pair.Key,out old)&&File.Exists(path))old=Hash(ReadBytes(path,pair.Key));if(old!=hash){changed.Add(pair.Key,pair.Key.EndsWith(".nota")?ArchiveCodec.Pack(bytes):bytes);newHashes[pair.Key]=hash;}else hashes[pair.Key]=hash;}
   if(changed.Count==0)return;Directory.CreateDirectory(Pending);var journal=new StorageJournal{Files=new List<StorageWrite>()};
   foreach(var pair in changed.OrderBy(x=>x.Key=="archivio.json"?1:0)){string temp=System.IO.Path.Combine(Pending,pair.Key.Replace('/','_'));WriteFlushed(temp,pair.Value);journal.Files.Add(new StorageWrite{Path=pair.Key,Hash=Hash(pair.Value)});}
   string staged=System.IO.Path.Combine(Pending,"journal.tmp"),ready=System.IO.Path.Combine(Pending,"journal.json");WriteFlushed(staged,Encoding.UTF8.GetBytes(json.Serialize(journal)));File.Move(staged,ready);Recover();foreach(var pair in newHashes)hashes[pair.Key]=pair.Value;
  }
  public void Recover(){string ready=System.IO.Path.Combine(Pending,"journal.json");if(!File.Exists(ready))return;var journal=Decode<StorageJournal>(File.ReadAllText(ready));if(journal.Files==null||journal.Files.Count>100000)throw new IOException(L.T("Invalid archive transaction."));
   foreach(var item in journal.Files){string destination=Resolve(item.Path),source=System.IO.Path.Combine(Pending,item.Path.Replace('/','_'));if(!File.Exists(source)||Hash(File.ReadAllBytes(source))!=item.Hash)throw new IOException(L.T("Incomplete transaction: files kept for recovery."));if(File.Exists(destination)&&Hash(File.ReadAllBytes(destination))==item.Hash){File.Copy(destination,destination+".bak",true);continue;}Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination));string copy=destination+".tmp";File.Copy(source,copy,true);if(File.Exists(destination))File.Replace(copy,destination,destination+".bak");else File.Move(copy,destination);File.Copy(destination,destination+".bak",true);}
   File.Delete(ready);foreach(var item in journal.Files)File.Delete(System.IO.Path.Combine(Pending,item.Path.Replace('/','_')));hashes.Clear();
  }
  static void WriteFlushed(string file,byte[] bytes){using(var stream=new FileStream(file,FileMode.Create,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}}
 }
}
