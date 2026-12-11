// WeSuite storage protocol 1. Shared verbatim with the Nota bridge.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace WeSuite {
 public sealed class Record<T> { public long RevisionNumber; public long Revision { get{return RevisionNumber;} set{RevisionNumber=value;} } public T Value; }
 public sealed class Envelope { public int Schema; public long Revision; public string Body; }
 public sealed class Profile {
  public string Id{get;set;} public string Name{get;set;} public string Avatar{get;set;} public long Revision{get;set;}
  public Profile(){Id=Guid.NewGuid().ToString("N");Name=Environment.UserName;Avatar="";}
 }
 public sealed class Attachment { public string Id{get;set;} public string Name{get;set;} }
 public sealed class SharedNote {
  public string Id{get;set;} public string Text{get;set;} public bool Done{get;set;}
  public string Quote{get;set;} public List<Attachment> Images{get;set;}
  public List<Attachment> QuoteImages{get;set;}public string QuoteEntryId{get;set;}public DateTime QuoteCreated{get;set;}public bool QuoteDone{get;set;}public DateTime? CompletedAt{get;set;}
  public string SourceChatId{get;set;} public string SourceChatName{get;set;} public string SourceArchive{get;set;}
  public bool InNota{get;set;} public bool Deleted{get;set;} public DateTime Created{get;set;}
  public List<string> KeepReferences{get;set;}
  [ScriptIgnore]public bool IsProtected{get{return KeepReferences!=null&&KeepReferences.Count>0;}}
  public SharedNote(){Id=Guid.NewGuid().ToString("N");Text="";Images=new List<Attachment>();QuoteImages=new List<Attachment>();KeepReferences=new List<string>();Created=DateTime.UtcNow;}
 }
 public sealed class AppRegistration {public string Name{get;set;}public string Executable{get;set;}public string DataPath{get;set;}public int Protocol{get;set;}}
 public sealed class AppRequest {public string Id{get;set;}public string Kind{get;set;}public string Target{get;set;}public bool Handled{get;set;}public DateTime Created{get;set;}public AppRequest(){Id=Guid.NewGuid().ToString("N");Created=DateTime.UtcNow;}}
 public sealed class ConflictException:InvalidOperationException {public ConflictException():base("This item changed in another app. Your edit has been kept; reload or save it as a copy."){} }
 public sealed class Workspace {
  public const int Protocol=1;
  const int Limit=32*1024*1024;
  public string Root{get;private set;}
  public static string DefaultRoot{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WeSuite");}}
  static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=Limit,RecursionLimit=100};}
  public static T Clone<T>(T obj){return Json().Deserialize<T>(Json().Serialize(obj));}
  public Workspace(string root){Root=Path.GetFullPath(root);RejectLinks(Root);Directory.CreateDirectory(Root);foreach(string dir in new[]{"profile","notes","maps","shared","apps"})Directory.CreateDirectory(Path.Combine(Root,dir));}
  static void RejectLinks(string path){for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked workspace folders are not supported.");}
  static void Id(string id){Guid parsed;if(id!="identity"&&id!="preferences"&&id!="registration"&&!Guid.TryParseExact(id,"N",out parsed))throw new InvalidOperationException("Invalid record identifier.");}
  string FileFor(string section,string id){if(!new[]{"profile","notes","maps","apps/wemaps","apps/nota"}.Contains(section))throw new InvalidOperationException("Invalid workspace section.");Id(id);string dir=Path.Combine(Root,section.Replace('/',Path.DirectorySeparatorChar));RejectLinks(dir);Directory.CreateDirectory(dir);return Path.Combine(dir,id+".wedata");}
  FileStream Lock(){string file=Path.Combine(Root,".write-lock");var end=DateTime.UtcNow.AddSeconds(3);while(true){try{return new FileStream(file,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException){if(DateTime.UtcNow>end)throw new IOException("The workspace is busy. Retry shortly.");Thread.Sleep(15);}}}
  public Record<T> Read<T>(string section,string id){using(Lock())return ReadFile<T>(FileFor(section,id));}
  Record<T> ReadFile<T>(string path){if(!File.Exists(path)&&!File.Exists(path+".bak"))return null;
   try{return Decode<T>(File.ReadAllBytes(path));}catch(NotSupportedException){throw;}catch(Exception e){if(!(e is IOException)&&!(e is ArgumentException)&&!(e is CryptographicException)&&!(e is InvalidOperationException))throw;if(!File.Exists(path+".bak"))throw new IOException("Cannot read workspace record: "+Path.GetFileName(path),e);var recovered=Decode<T>(File.ReadAllBytes(path+".bak"));if(File.Exists(path))File.Copy(path,path+".damaged-"+DateTime.UtcNow.Ticks);File.Copy(path+".bak",path,true);return recovered;}}
  static Record<T> Decode<T>(byte[] bytes){var env=Json().Deserialize<Envelope>(Encoding.UTF8.GetString(Unpack(bytes)));if(env==null||env.Schema!=Protocol)throw new NotSupportedException("This workspace needs a newer app version.");if(env.Revision<1||env.Body==null)throw new IOException("Invalid workspace record.");return new Record<T>{Revision=env.Revision,Value=Json().Deserialize<T>(env.Body)};}
  public Record<T> Write<T>(string section,string id,T value,long expected){using(Lock())return WriteFile(FileFor(section,id),value,expected);}
  Record<T> WriteFile<T>(string path,T value,long expected){var current=ReadFile<T>(path);if((current==null?0:current.Revision)!=expected)throw new ConflictException();var envelope=new Envelope{Schema=Protocol,Revision=expected+1,Body=Json().Serialize(value)};Atomic(path,Pack(Encoding.UTF8.GetBytes(Json().Serialize(envelope))));var deleted=value as SharedNote;if(deleted!=null&&deleted.Deleted)File.Copy(path,path+".bak",true);return new Record<T>{Revision=expected+1,Value=Clone(value)};}
  public List<Record<T>> List<T>(string section){using(Lock()){var dir=Path.GetDirectoryName(FileFor(section,Guid.Empty.ToString("N")));return Directory.GetFiles(dir,"*.wedata").OrderBy(p=>p).Select(p=>ReadFile<T>(p)).Where(v=>v!=null).ToList();}}
  public Profile GetProfile(Profile seed=null){using(Lock()){var path=FileFor("profile","identity");var v=ReadFile<Profile>(path)??WriteFile(path,seed??new Profile(),0);v.Value.Revision=v.Revision;return v.Value;}}
  public void SaveProfile(Profile profile){if(string.IsNullOrWhiteSpace(profile.Name)||profile.Name.Trim().Length>64)throw new InvalidOperationException("Enter a name of 1–64 characters.");profile.Name=profile.Name.Trim();if((profile.Avatar??"").Length>1024*1024)throw new InvalidOperationException("Profile image too large.");var v=Write("profile","identity",profile,profile.Revision);profile.Revision=v.Revision;}
  public void SetReference(string noteId,string mapId,bool add){Id(mapId);using(Lock()){string file=FileFor("notes",noteId);var note=ReadFile<SharedNote>(file);if(note==null)throw new IOException("Linked note is missing.");var refs=note.Value.KeepReferences??new List<string>();bool changed=add?!refs.Contains(mapId):refs.Contains(mapId);if(!changed)return;if(add)refs.Add(mapId);else refs.Remove(mapId);note.Value.KeepReferences=refs;WriteFile(file,note.Value,note.Revision);}}
  public void Register(string app,string executable,string data){using(Lock()){string path=FileFor("apps/"+app,"registration");var old=ReadFile<AppRegistration>(path);WriteFile(path,new AppRegistration{Name=app,Executable=Path.GetFullPath(executable),DataPath=Path.GetFullPath(data),Protocol=Protocol},old==null?0:old.Revision);}}
  public string InstalledApp(string app){var r=Read<AppRegistration>("apps/"+app,"registration");if(r==null||r.Value.Protocol!=Protocol||!File.Exists(r.Value.Executable))return null;var info=System.Diagnostics.FileVersionInfo.GetVersionInfo(r.Value.Executable);return string.Equals(info.ProductName,app=="nota"?"Nota":"WeMaps",StringComparison.OrdinalIgnoreCase)?r.Value.Executable:null;}
  public Attachment AddImage(byte[] bytes,string name){if(bytes.Length>Limit)throw new IOException("Image exceeds 32 MB.");string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();string path=Path.Combine(Root,"shared",hash+".webin");using(Lock())if(!File.Exists(path))Atomic(path,Pack(bytes));return new Attachment{Id=hash,Name=Path.GetFileName(name)};}
  public byte[] ReadImage(Attachment image){if(image==null||!System.Text.RegularExpressions.Regex.IsMatch(image.Id??"","^[a-f0-9]{64}$"))throw new IOException("Invalid image reference.");return Unpack(File.ReadAllBytes(Path.Combine(Root,"shared",image.Id+".webin")));}
  static void Atomic(string path,byte[] bytes){string temp=path+".tmp-"+Guid.NewGuid().ToString("N");try{using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes,0,bytes.Length);f.Flush(true);}if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);}finally{if(File.Exists(temp))File.Delete(temp);}}
  static byte[] Pack(byte[] bytes){if(bytes.Length>Limit)throw new IOException("Record too large.");using(var output=new MemoryStream()){using(var zip=new GZipStream(output,CompressionMode.Compress,true))zip.Write(bytes,0,bytes.Length);var encrypted=ProtectedData.Protect(output.ToArray(),null,DataProtectionScope.CurrentUser);return new byte[]{87,69,83,85,1}.Concat(encrypted).ToArray();}}
  static byte[] Unpack(byte[] bytes){if(bytes.Length<6||!bytes.Take(4).SequenceEqual(new byte[]{87,69,83,85}))throw new IOException("Invalid WeSuite record.");if(bytes[4]!=1)throw new NotSupportedException("This workspace needs a newer app version.");if(bytes.Length>Limit+1024*1024)throw new IOException("Record too large.");using(var input=new MemoryStream(ProtectedData.Unprotect(bytes.Skip(5).ToArray(),null,DataProtectionScope.CurrentUser)))using(var zip=new GZipStream(input,CompressionMode.Decompress))using(var output=new MemoryStream()){byte[] buffer=new byte[16384];int n;while((n=zip.Read(buffer,0,buffer.Length))>0){if(output.Length+n>Limit)throw new IOException("Expanded record too large.");output.Write(buffer,0,n);}return output.ToArray();}}
 }
}
