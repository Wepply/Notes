using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using WeSuite;

namespace Nota {
 public sealed class SuiteBridge : IDisposable {
  readonly Store store;
  public readonly Workspace Workspace;
  readonly string archiveId;
  readonly Dictionary<string,string> stamps=new Dictionary<string,string>();
  readonly Dictionary<string,Record<SharedNote>> notes=new Dictionary<string,Record<SharedNote>>();
  Profile profile;
  string profileHash,profileStamp;
  bool syncing;
  readonly FileSystemWatcher changes;
  int invalidated=1;
  public string ProfileId {get{return profile==null?store.Data.Profile.Id:profile.Id;}}

  static string Hash(object value){return FileArchive.Hash(System.Text.Encoding.UTF8.GetBytes(new JavaScriptSerializer{MaxJsonLength=32000000}.Serialize(value)));}
  static string Stamp(string path){var f=new FileInfo(path);return f.Exists?f.LastWriteTimeUtc.Ticks+":"+f.Length:"missing";}
  string ProfilePath {get{return Path.Combine(Workspace.Root,"profile","identity.wedata");}}
  Dictionary<string,string> NoteStamps(){return Directory.GetFiles(Path.Combine(Workspace.Root,"notes"),"*.wedata").ToDictionary(Path.GetFileNameWithoutExtension,Stamp);}
  public bool HasExternalChanges(){
   if(System.Threading.Interlocked.CompareExchange(ref invalidated,0,0)!=0)return true;
   if(profileStamp!=Stamp(ProfilePath))return true;
   var current=NoteStamps();return current.Count!=stamps.Count||current.Any(p=>!stamps.ContainsKey(p.Key)||stamps[p.Key]!=p.Value);
  }
  public SuiteBridge(Store owner,string root){
   store=owner;Workspace=new Workspace(root);archiveId=owner.Data.Preferences.DeviceId;
   changes=new FileSystemWatcher(Workspace.Root,"*.wedata"){IncludeSubdirectories=true,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size};
   FileSystemEventHandler changed=(sender,e)=>{string parent=Path.GetDirectoryName(e.FullPath);if(parent==Path.Combine(Workspace.Root,"notes")||parent==Path.Combine(Workspace.Root,"profile"))System.Threading.Interlocked.Exchange(ref invalidated,1);};
   changes.Changed+=changed;changes.Created+=changed;changes.Deleted+=changed;changes.Renamed+=(sender,e)=>changed(sender,e);changes.Error+=(sender,e)=>System.Threading.Interlocked.Exchange(ref invalidated,1);changes.EnableRaisingEvents=true;
  }
  public void Dispose(){changes.Dispose();}
  Record<SharedNote> WriteNote(SharedNote note,long revision){
   try{var saved=Workspace.Write("notes",note.Id,note,revision);notes[note.Id]=saved;return saved;}
   finally{stamps.Remove(note.Id);}
  }
  static string LocalHash(Entry note){return Hash(new object[]{note.Text,note.Done,note.CompletedAt,note.Quote,note.Images});}
  static string ContentHash(SharedNote note){return Hash(new object[]{note.Text,note.Done,note.CompletedAt,note.Quote,note.QuoteEntryId,note.QuoteCreated,note.QuoteDone,(note.QuoteImages??new List<Attachment>()).Select(i=>i.Id).ToArray(),note.Images.Select(i=>i.Id).ToArray()});}

  void SyncProfile(){
   string local=Hash(new[]{store.Data.Profile.Name,store.Data.Profile.Avatar}),stamp=Stamp(ProfilePath);
   if(profile==null||stamp!=profileStamp){profile=Workspace.GetProfile(new Profile{Id=store.Data.Profile.Id,Name=store.Data.Profile.Name,Avatar=store.Data.Profile.Avatar});profileStamp=stamp;}
   if(profileHash!=null&&local!=profileHash){profile.Name=store.Data.Profile.Name;profile.Avatar=store.Data.Profile.Avatar;Workspace.SaveProfile(profile);}
   else {
    bool changed=store.Data.Profile.Name!=profile.Name||store.Data.Profile.Avatar!=profile.Avatar;
    store.Data.Profile.Name=profile.Name;store.Data.Profile.Avatar=profile.Avatar;
    if(changed)foreach(var peer in store.Data.Network.Peers)if(!store.Data.Network.Outbox.Any(q=>q.Kind=="profile"&&q.PeerId==peer.Id))store.Data.Network.Outbox.Add(new OutgoingEvent{PeerId=peer.Id,ChatId=DirectId(store.Data.Profile.Id,peer.Id),Kind="profile"});
   }
   profileHash=Hash(new[]{profile.Name,profile.Avatar});
  }
  // Same deterministic conversation ID used by the network engine; no transport dependency.
  static string DirectId(string a,string b){return FileArchive.Hash(System.Text.Encoding.UTF8.GetBytes(string.Join(":",new[]{a,b}.OrderBy(s=>s,StringComparer.Ordinal)))).Substring(0,32).ToLowerInvariant();}
  void ReadChanges(){
   var current=NoteStamps();
   foreach(string id in notes.Keys.Except(current.Keys).ToList()){notes.Remove(id);stamps.Remove(id);}
   foreach(var file in current){if(stamps.ContainsKey(file.Key)&&stamps[file.Key]==file.Value)continue;var note=Workspace.Read<SharedNote>("notes",file.Key);if(note!=null){notes[file.Key]=note;stamps[file.Key]=file.Value;}}
  }
  SharedNote Export(Chat chat,Entry entry,SharedNote prior){
   var note=prior??new SharedNote{Id=entry.Id,Created=entry.Created};note.Text=entry.Text;note.Done=entry.Done;note.CompletedAt=entry.CompletedAt;
   note.Quote=entry.Quote==null?null:entry.Quote.Text;
   note.QuoteImages=entry.Quote==null?new List<Attachment>():entry.Quote.Images.Select(file=>Workspace.AddImage(File.ReadAllBytes(store.ImagePath(file)),file)).ToList();
   note.QuoteEntryId=entry.Quote==null?null:entry.Quote.EntryId;note.QuoteCreated=entry.Quote==null?default(DateTime):entry.Quote.Created;note.QuoteDone=entry.Quote!=null&&entry.Quote.Done;
   note.Images=entry.Images.Select(file=>Workspace.AddImage(File.ReadAllBytes(store.ImagePath(file)),file)).ToList();
   note.InNota=true;note.Deleted=false;note.SourceChatId=chat.Id;note.SourceChatName=chat.Name;note.SourceArchive=archiveId;return note;
  }
  string ImportImage(Attachment image){
   string ext=Path.GetExtension(image.Name??".png");if(!new[]{".png",".jpg",".jpeg",".bmp",".gif",".tif",".webp"}.Contains(ext.ToLowerInvariant()))ext=".png";
   if(!System.Text.RegularExpressions.Regex.IsMatch(image.Id??"","^[a-f0-9]{64}$"))throw new IOException("Invalid image reference.");
   string name=image.Id.Substring(0,32)+ext,path=Path.Combine(store.Root,"immagini",name);
   if(!File.Exists(path)&&!File.Exists(path+".nimg"))File.WriteAllBytes(path,Workspace.ReadImage(image));return name;
  }
  void Apply(Entry target,SharedNote note,long revision){
   target.Text=note.Text;target.Done=note.Done;target.CompletedAt=note.Done?(note.CompletedAt??target.CompletedAt):null;target.Images=note.Images.Select(ImportImage).ToList();
   if(note.Quote!=null||(note.QuoteImages!=null&&note.QuoteImages.Count>0))target.Quote=new Quote{Text=note.Quote??"",EntryId=note.QuoteEntryId,Created=note.QuoteCreated,Done=note.QuoteDone,Images=(note.QuoteImages??new List<Attachment>()).Select(ImportImage).ToList()};else target.Quote=null;
   target.SuiteRevision=revision;target.SuiteHash=LocalHash(target);target.SuiteContentHash=ContentHash(note);target.SuiteProtected=note.IsProtected;
  }
  static void Erase(SharedNote note){note.Deleted=true;note.Text="";note.Quote=null;note.QuoteImages.Clear();note.QuoteEntryId=null;note.Images.Clear();}
  public void Sync(){if(syncing)return;syncing=true;try{
   if(System.Threading.Interlocked.Exchange(ref invalidated,0)!=0){stamps.Clear();profileStamp=null;}
   SyncProfile();ReadChanges();
   var known=new HashSet<string>(store.Data.Preferences.WeSuiteKnownIds??new List<string>());
   var removed=store.Data.Preferences.WeSuiteRemoved??(store.Data.Preferences.WeSuiteRemoved=new Dictionary<string,long>());
   var present=new HashSet<string>();
   foreach(var chat in store.Data.Chats.Where(c=>!c.IsNetwork).ToList())foreach(var entry in chat.Entries.ToList()){
    present.Add(entry.Id);Record<SharedNote> current;notes.TryGetValue(entry.Id,out current);bool dirty=entry.SuiteHash!=LocalHash(entry);
    if(current==null||current.Value.Deleted||!current.Value.InNota){
     var value=Export(chat,entry,current==null?null:WeSuite.Workspace.Clone(current.Value));current=WriteNote(value,current==null?0:current.Revision);Apply(entry,value,current.Revision);
    }else if(dirty){
     var exported=Export(chat,entry,WeSuite.Workspace.Clone(current.Value));bool conflict=entry.SuiteRevision!=current.Revision&&ContentHash(current.Value)!=entry.SuiteContentHash&&ContentHash(current.Value)!=ContentHash(exported);
     if(conflict){
      var copy=new Entry{Text=entry.Text,Done=entry.Done,CompletedAt=entry.CompletedAt,Images=new List<string>(entry.Images),Quote=entry.Quote,Created=DateTime.UtcNow,SavedInChat=true};chat.Entries.Add(copy);
      var value=Export(chat,copy,null);var saved=WriteNote(value,0);Apply(copy,value,saved.Revision);present.Add(copy.Id);store.Warning=L.T("A note changed in both apps. Both versions have been kept.");Apply(entry,current.Value,current.Revision);
     }else{current=WriteNote(exported,current.Revision);Apply(entry,exported,current.Revision);}
    }else if(entry.SuiteRevision!=current.Revision)Apply(entry,current.Value,current.Revision);
    if(current.Value.SourceChatId!=chat.Id||current.Value.SourceChatName!=chat.Name){var value=WeSuite.Workspace.Clone(current.Value);value.SourceChatId=chat.Id;value.SourceChatName=chat.Name;current=WriteNote(value,current.Revision);entry.SuiteRevision=current.Revision;}
    removed.Remove(entry.Id);
   }
   foreach(var row in notes.Values.Where(r=>!r.Value.Deleted&&!present.Contains(r.Value.Id)).ToList()){
    var note=WeSuite.Workspace.Clone(row.Value);if(!string.IsNullOrEmpty(note.SourceArchive)&&note.SourceArchive!=archiveId)continue;
    long removedAt;bool wasRemoved=removed.TryGetValue(note.Id,out removedAt);
    if(!note.InNota){if(wasRemoved&&!note.IsProtected){Erase(note);WriteNote(note,row.Revision);}continue;}
    if(known.Contains(note.Id)&&(!wasRemoved||row.Revision<=removedAt)){
     note.InNota=false;if(!note.IsProtected)Erase(note);var saved=WriteNote(note,row.Revision);removed[note.Id]=saved.Revision;continue;
    }
    var target=store.Data.Chats.FirstOrDefault(c=>!c.IsNetwork&&c.Id==note.SourceChatId)??store.Data.Chats.FirstOrDefault(c=>!c.IsNetwork&&c.Name=="WeMaps");
    if(target==null){target=new Chat{Name="WeMaps"};store.Data.Chats.Add(target);}
    var entry=new Entry{Id=note.Id,Created=note.Created};Apply(entry,note,row.Revision);target.Entries.Add(entry);present.Add(entry.Id);removed.Remove(entry.Id);
    note.SourceArchive=archiveId;note.SourceChatId=target.Id;note.SourceChatName=target.Name;var imported=WriteNote(note,row.Revision);entry.SuiteRevision=imported.Revision;
   }
   store.Data.Preferences.WeSuiteKnownIds=known.Concat(present).Distinct().ToList();
  }catch{stamps.Clear();profileStamp=null;throw;}finally{syncing=false;}}
 }
}
