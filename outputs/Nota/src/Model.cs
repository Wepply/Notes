using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace Nota {
    public class Quote {
        public string EntryId {get;set;}
        public string Text {get;set;}
        public List<string> Images {get;set;}
        public DateTime Created {get;set;}
        public bool Done {get;set;}
        [ScriptIgnore] public string Preview {get{return string.IsNullOrWhiteSpace(Text)?L.T("Image") : Text;}}
        public Quote(){Images=new List<string>();Text="";}
        public static Quote From(Entry entry){return new Quote {EntryId=entry.Id,Text=entry.Text,Images=new List<string>(entry.Images),Created=entry.Created,Done=entry.Done};}
    }
    public partial class Entry : System.ComponentModel.INotifyPropertyChanged {
        public string Id { get; set; }
        string text;bool done,isLeft,pinned,showDay,showTime,startsGroup;Quote quote;List<string> images;
        public string Text { get{return text;} set{if(text==value)return;text=value;Changed("Text");Changed("Preview");} }
        [ScriptIgnore] public bool HasImages{get{return Images!=null&&Images.Count>0;}}
        public long SuiteRevision{get;set;}public string SuiteHash{get;set;}public string SuiteContentHash{get;set;}public bool SuiteProtected{get;set;}
        public DateTime? CompletedAt{get;set;}public bool SavedInChat{get;set;}
        public bool Done { get{return done;} set{if(done==value)return;done=value;if(!value)CompletedAt=null;else if(!CompletedAt.HasValue)CompletedAt=DateTime.UtcNow;Changed("Done");} }
        public bool IsLeft { get{return isLeft;} set{if(isLeft==value)return;isLeft=value;Changed("IsLeft");} }
        public bool Pinned {get{return pinned;}set{if(pinned==value)return;pinned=value;Changed("Pinned");}}
        public Quote Quote {get{return quote;}set{if(quote==value)return;quote=value;Changed("Quote");}}
        bool selected,selecting,actionsOpen;
        [ScriptIgnore] public bool IsSelected {get{return selected;}set{selected=value;Changed("IsSelected");}}
        [ScriptIgnore] public bool IsSelecting {get{return selecting;}set{selecting=value;Changed("IsSelecting");}}
        [ScriptIgnore] public bool ActionsOpen {get{return actionsOpen;}set{actionsOpen=value;Changed("ActionsOpen");}}
        [ScriptIgnore] public string Preview {get{return string.IsNullOrWhiteSpace(Text)?L.T("Image"):Text;}}
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        void Changed(string property){var handler=PropertyChanged;if(handler!=null)handler(this,new System.ComponentModel.PropertyChangedEventArgs(property));}
        public DateTime Created { get; set; }
        public List<string> Images { get{return images;} set{if(images==value)return;images=value;Changed("Images");Changed("HasImages");} }
        [ScriptIgnore] public bool ShowDay { get{return showDay;} set{if(showDay==value)return;showDay=value;Changed("ShowDay");} }
        [ScriptIgnore] public bool ShowTime { get{return showTime;} set{if(showTime==value)return;showTime=value;Changed("ShowTime");} }
        [ScriptIgnore] public bool StartsGroup { get{return startsGroup;} set{if(startsGroup==value)return;startsGroup=value;Changed("StartsGroup");} }
        [ScriptIgnore] public string TimeLabel { get { return Created.ToLocalTime().ToString("HH:mm"); } }
        [ScriptIgnore] public string DayLabel {
            get {
                var day = Created.ToLocalTime().Date;
                if (day == DateTime.Today) return L.T("Today");
                if (day == DateTime.Today.AddDays(-1)) return L.T("Yesterday");
                return day.ToString("d MMMM yyyy", L.Culture);
            }
        }
        public Entry() { Id = Guid.NewGuid().ToString("N"); Text = ""; Images = new List<string>(); Created = DateTime.UtcNow; }
    }
    public partial class Chat : System.ComponentModel.INotifyPropertyChanged {
        string name;
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        void Changed(string property){var handler=PropertyChanged;if(handler!=null)handler(this,new System.ComponentModel.PropertyChangedEventArgs(property));}
        public void RefreshPreview(){Changed("Preview");Changed("ActivityLabel");Changed("CountLabel");}
        public bool Pinned {get;set;}
        public List<string> TagIds {get;set;}
        [ScriptIgnore] public List<ChatTag> Tags {get;set;}
        [ScriptIgnore] public string Section {get{return Pinned?L.T("Pinned"):Kind=="group"?L.T("Groups"):"Chat";}}
        public string Id { get; set; }
        public string Name { get{return name;} set{if(name==value)return;name=value;Changed("Name");Changed("Initial");} }
        public List<Entry> Entries { get; set; }
        public string Draft { get; set; }
        public List<string> DraftImages { get; set; }
        public Quote DraftQuote {get;set;}
        public string CountLabel { get { return Entries.Count(e => !e.Done) + L.T(" to do"); } }
        [ScriptIgnore] public string Initial {get{return string.IsNullOrWhiteSpace(Name)?"N":System.Globalization.StringInfo.GetNextTextElement(Name.Trim()).ToUpperInvariant();}}
        [ScriptIgnore] public string Preview {get{var entry=Entries.LastOrDefault();if(entry==null)return L.T("No notes");return (entry.Done?"✓  ":"")+(string.IsNullOrWhiteSpace(entry.Text)?L.T("Image"):entry.Text.Replace("\r", " ").Replace("\n", " "));}}
        [ScriptIgnore] public string ActivityLabel {get{var last=Entries.LastOrDefault();if(last==null)return "";var time=last.Created.ToLocalTime();return time.Date==DateTime.Today?time.ToString("HH:mm"):time.Date==DateTime.Today.AddDays(-1)?L.T("Yesterday"):time.ToString("dd/MM");}}
        public Chat() { Id = Guid.NewGuid().ToString("N"); Name = L.T("Notes"); Entries = new List<Entry>(); Draft = ""; DraftImages = new List<string>();TagIds=new List<string>();Tags=new List<ChatTag>(); }
    }
    public class ChatTag {public string Id {get;set;}public string Name {get;set;}public string Color {get;set;}public ChatTag(){Id=Guid.NewGuid().ToString("N");}}
    public class Document {
        public Appearance Appearance { get; set; }
        public AppPreferences Preferences {get;set;}
        public UserProfile Profile {get;set;}public NetworkState Network {get;set;}
        public bool SidebarCollapsed { get; set; }
        public double SidebarWidth {get;set;}
        public int Version { get; set; }
        public List<Chat> Chats { get; set; }
        public List<ChatTag> Tags {get;set;}
        public string Selected { get; set; }
        public Document() { Profile=new UserProfile();Network=new NetworkState(); Preferences=new AppPreferences(); Version = 1; Chats = new List<Chat>(); Appearance = new Appearance(); SidebarWidth=224;Tags=new List<ChatTag>(); }
    }
    public class Store {
        public readonly string Root;
        public SuiteBridge Suite {get;private set;}
        public string SuiteError {get;private set;}
        public void EnableSuite(string root){Suite=new SuiteBridge(this,root);Save();}
        public string Warning;
        public Document Data;
        public string FilePath { get { return Path.Combine(Root, "archivio.json"); } }
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 64000000 };
        readonly FileArchive archive;
        public Store(string root) {
            Root=Path.GetFullPath(root);Directory.CreateDirectory(Root);Directory.CreateDirectory(Path.Combine(Root,"immagini"));archive=new FileArchive(Root);
            if(archive.Exists){
                var index=archive.Read<StoredIndex>("archivio.json",i=>i.Version==2&&i.Chats!=null&&i.Chats.Count>0&&i.Chats.All(c=>c!=null&&!string.IsNullOrWhiteSpace(c.Name))&&i.Chats.Select(c=>c.Id).Distinct().Count()==i.Chats.Count);if(index.Version!=2||index.Chats==null||index.Chats.Count==0)throw new IOException(L.T("Invalid archive index."));
                var settings=archive.Read<StoredSettings>("impostazioni.json");Data=new Document{Selected=index.Selected,Tags=index.Tags,Appearance=settings.Appearance,Preferences=settings.Preferences,SidebarWidth=settings.SidebarWidth,SidebarCollapsed=settings.SidebarCollapsed};
                foreach(var item in index.Chats){FileArchive.ValidateId(item.Id);var content=archive.Read<StoredChat>(archive.Has("chat/"+item.Id+".nota")?"chat/"+item.Id+".nota":"chat/"+item.Id+".json",c=>c.Id==item.Id&&c.Entries!=null&&c.Entries.All(e=>e!=null&&e.Images!=null));if(content.Id!=item.Id)throw new IOException(L.T("Invalid content identifier."));var draft=archive.Read<StoredDraft>(archive.Has("bozze/"+item.Id+".nota")?"bozze/"+item.Id+".nota":"bozze/"+item.Id+".json");Data.Chats.Add(new Chat{Id=item.Id,Name=item.Name,Pinned=item.Pinned,TagIds=item.TagIds,Kind=item.Kind,NetworkName=item.NetworkName,Members=item.Members,Owner=item.Owner,LocalAlias=item.LocalAlias,Reading=draft.Reading,Entries=content.Entries,Draft=draft.Text,DraftImages=draft.Images,DraftQuote=draft.Quote});}
                Data.Profile=archive.Has("profilo.json")?archive.Read<UserProfile>("profilo.json"):new UserProfile();Data.Network=archive.Has("rete.json")?archive.Read<NetworkState>("rete.json"):new NetworkState();Data=Validate(Data);Warning=archive.Warning;if(!archive.Has("profilo.json")||!archive.Has("rete.json")||Data.Chats.Any(c=>!archive.Has("chat/"+c.Id+".nota")))Save();
            }else{
                string legacy=Path.Combine(Root,"note.json");
                if(File.Exists(legacy)){try{Data=Read(legacy);}catch{if(!File.Exists(legacy+".bak"))throw;Data=Read(legacy+".bak");Warning=L.T("Recovered the previous archive from its backup.");}File.Copy(legacy,Path.Combine(Root,"note.legacy-"+DateTime.UtcNow.Ticks+".json"));}
                else {Data=new Document();Data.Chats.Add(new Chat());Data.Selected=Data.Chats[0].Id;}
                Save();if(File.Exists(legacy))File.Move(legacy,Path.Combine(Root,"note.migrato-v1.json"));
            }
            SecureLegacy();PruneOldCaches();
        }
        Document Read(string path) {
            return Validate(json.Deserialize<Document>(File.ReadAllText(path)));
        }
        Document Validate(Document d) {
            if (d == null || d.Version != 1 || d.Chats == null || d.Chats.Count == 0) throw new IOException(L.T("Invalid archive format."));
            d.Profile=d.Profile??new UserProfile();d.Network=d.Network??new NetworkState();d.Network.Peers=d.Network.Peers??new List<PeerIdentity>();d.Network.Outbox=d.Network.Outbox??new List<OutgoingEvent>();d.Network.Received=d.Network.Received??new List<string>();d.Network.Groups=d.Network.Groups??new List<ChatIndex>();d.Network.Records=d.Network.Records??new System.Collections.Generic.Dictionary<string,MessageRecord>();
            d.Preferences=d.Preferences??new AppPreferences();d.Preferences.Normalize();
            d.Appearance = d.Appearance ?? new Appearance(); d.Appearance.Normalize();
            d.Tags=d.Tags??new List<ChatTag>();foreach(var tag in d.Tags){if(tag==null||string.IsNullOrWhiteSpace(tag.Id)||string.IsNullOrWhiteSpace(tag.Name)||!Palette.Valid(tag.Color))throw new IOException(L.T("Invalid tag."));}
            if(double.IsNaN(d.SidebarWidth)||double.IsInfinity(d.SidebarWidth)||d.SidebarWidth<172)d.SidebarWidth=172;d.SidebarWidth=Math.Min(320,d.SidebarWidth);
            foreach (var c in d.Chats) {
                if (c == null || c.Entries == null || string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.Name)) throw new IOException(L.T("Invalid chat."));
                FileArchive.ValidateId(c.Id);c.Members=c.Members??new List<string>();
                c.Draft = c.Draft ?? ""; c.DraftImages = c.DraftImages ?? new List<string>();
                c.TagIds=c.TagIds??new List<string>();
                foreach (var n in c.Entries) {
                    if (n == null || n.Images == null) throw new IOException(L.T("Invalid note."));
                    n.Text = n.Text ?? "";if(n.Done&&!n.CompletedAt.HasValue)n.CompletedAt=DateTime.UtcNow;
                    foreach (var image in n.Images) ValidateImageName(image);
                    if(n.Quote!=null){n.Quote.Images=n.Quote.Images??new List<string>();foreach(var image in n.Quote.Images)ValidateImageName(image);}
                }
                foreach (var image in c.DraftImages) ValidateImageName(image);
                if(c.DraftQuote!=null){c.DraftQuote.Images=c.DraftQuote.Images??new List<string>();foreach(var image in c.DraftQuote.Images)ValidateImageName(image);}
            }
            return d;
        }
        public void Save() {
            if(Suite!=null)try{Suite.Sync();SuiteError=null;}catch(Exception e){
                if(!(e is IOException)&&!(e is InvalidOperationException)&&!(e is UnauthorizedAccessException)&&!(e is System.Security.Cryptography.CryptographicException)&&!(e is NotSupportedException))throw;
                SuiteError=e.Message;
            }
            Data=Validate(Data);if(Data.Chats.Select(c=>c.Id).Distinct().Count()!=Data.Chats.Count)throw new IOException(L.T("Duplicate chats in the archive."));
            var files=new Dictionary<string,object>();files["profilo.json"]=Data.Profile;files["rete.json"]=Data.Network;
            files["impostazioni.json"]=new StoredSettings{Appearance=Data.Appearance,Preferences=Data.Preferences,SidebarCollapsed=Data.SidebarCollapsed,SidebarWidth=Data.SidebarWidth};
            files["archivio.json"]=new StoredIndex{Version=2,Selected=Data.Selected,Tags=Data.Tags,Chats=Data.Chats.Select(c=>new ChatIndex{Id=c.Id,Name=c.Name,Pinned=c.Pinned,TagIds=c.TagIds,Kind=c.Kind,NetworkName=c.NetworkName,Members=c.Members,Owner=c.Owner,LocalAlias=c.LocalAlias}).ToList()};
            foreach(var c in Data.Chats){files["chat/"+c.Id+".nota"]=new StoredChat{Id=c.Id,Entries=c.Entries};files["bozze/"+c.Id+".nota"]=new StoredDraft{Text=c.Draft,Images=c.DraftImages,Quote=c.DraftQuote,Reading=c.Reading};}
            archive.Save(files);ProtectImages();foreach(var c in Data.Chats)foreach(string folder in new[]{"chat","bozze"})foreach(string suffix in new[]{".json",".json.bak"}){string old=Path.Combine(Root,folder,c.Id+suffix);if(File.Exists(old))File.Delete(old);}
        }
        static void ValidateImageName(string name){if(string.IsNullOrWhiteSpace(name)||name!=Path.GetFileName(name)||name.Contains(":")||name.Contains(".."))throw new IOException(L.T("Invalid image filename."));}
        public string CacheFolder{get{return Path.Combine(Path.GetTempPath(),"Nota-Cache",FileArchive.Hash(System.Text.Encoding.UTF8.GetBytes(Root.TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant())).Substring(0,16)+"-"+System.Diagnostics.Process.GetCurrentProcess().Id);}}
        public string ImagePath(string name){ValidateImageName(name);string raw=Path.Combine(Root,"immagini",name),protectedFile=raw+".nimg";if(!File.Exists(protectedFile))return raw;string cached=Path.Combine(CacheFolder,name);if(!File.Exists(cached)){Directory.CreateDirectory(CacheFolder);File.WriteAllBytes(cached,ArchiveCodec.Unpack(File.ReadAllBytes(protectedFile)));}return cached;}
        public void ProtectImages(){foreach(string file in Directory.GetFiles(Path.Combine(Root,"immagini"))){if(!new[]{".png",".jpg",".jpeg",".gif",".bmp",".webp",".tif",".tiff"}.Contains(Path.GetExtension(file).ToLowerInvariant()))continue;string target=file+".nimg";byte[] bytes=File.ReadAllBytes(file);if(!File.Exists(target)||!ArchiveCodec.Unpack(File.ReadAllBytes(target)).SequenceEqual(bytes)){string temp=target+".tmp";ArchiveCodec.Write(temp,ArchiveCodec.Pack(bytes,false));if(!ArchiveCodec.Unpack(File.ReadAllBytes(temp)).SequenceEqual(bytes))throw new IOException(L.T("Encrypted image verification failed"));if(File.Exists(target))File.Replace(temp,target,null);else File.Move(temp,target);string cached=Path.Combine(CacheFolder,Path.GetFileName(file));if(File.Exists(cached))File.Delete(cached);}File.Delete(file);}}
        void SecureLegacy(){foreach(string pattern in new[]{"note*.json*"})foreach(string file in Directory.GetFiles(Root,pattern).Where(f=>System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f),@"^note\.json(\.bak|\.corrotto-[0-9a-f-]+)?$|^note\.(legacy-[0-9]+|migrato-v1)\.json$"))){string target=file+".nota-backup";if(!File.Exists(target))ArchiveCodec.Write(target,ArchiveCodec.Pack(File.ReadAllBytes(file)));if(ArchiveCodec.Unpack(File.ReadAllBytes(target)).SequenceEqual(File.ReadAllBytes(file)))File.Delete(file);}foreach(string folder in new[]{"chat","bozze"})if(Directory.Exists(Path.Combine(Root,folder)))foreach(string file in Directory.GetFiles(Path.Combine(Root,folder),"*.json*").Where(f=>!f.EndsWith(".nota-backup"))){string target=file+".nota-backup";if(!File.Exists(target))ArchiveCodec.Write(target,ArchiveCodec.Pack(File.ReadAllBytes(file)));if(ArchiveCodec.Unpack(File.ReadAllBytes(target)).SequenceEqual(File.ReadAllBytes(file)))File.Delete(file);}}
        void PruneOldCaches(){string parent=Path.GetDirectoryName(CacheFolder);if(!Directory.Exists(parent)||(File.GetAttributes(parent)&FileAttributes.ReparsePoint)!=0)return;string prefix=Path.GetFileName(CacheFolder).Split('-')[0]+"-";foreach(string folder in Directory.GetDirectories(parent,prefix+"*")){if(folder==CacheFolder||(File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)continue;int pid;if(!int.TryParse(Path.GetFileName(folder).Substring(prefix.Length),out pid))continue;bool alive=true;try{using(var process=System.Diagnostics.Process.GetProcessById(pid))alive=!process.HasExited;}catch(ArgumentException){alive=false;}if(alive)continue;foreach(string file in Directory.GetFiles(folder))File.Delete(file);if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder,false);}}
        public void ClearCache(){if(Directory.Exists(CacheFolder)){foreach(string file in Directory.GetFiles(CacheFolder))File.Delete(file);if(!Directory.EnumerateFileSystemEntries(CacheFolder).Any())Directory.Delete(CacheFolder,false);}}
        public void PruneUnusedFiles(){var used=new HashSet<string>();foreach(var c in Data.Chats){foreach(string image in c.DraftImages)used.Add(image);if(c.DraftQuote!=null)foreach(string image in c.DraftQuote.Images)used.Add(image);foreach(var n in c.Entries){foreach(string image in n.Images)used.Add(image);if(n.Quote!=null)foreach(string image in n.Quote.Images)used.Add(image);}}
         foreach(string file in Directory.GetFiles(Path.Combine(Root,"immagini"))){string name=Path.GetFileName(file);if(name.EndsWith(".nimg"))name=name.Substring(0,name.Length-5);if(!used.Contains(name)&&file.EndsWith(".nimg"))File.Delete(file);}ClearCache();
         foreach(string folder in new[]{"chat","bozze"})if(Directory.Exists(Path.Combine(Root,folder)))foreach(string file in Directory.GetFiles(Path.Combine(Root,folder))){string name=Path.GetFileName(file);if(!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[a-fA-F0-9]{32}\.(json|nota)(\.bak|\.corrotto-[0-9a-f-]+)?(\.nota-backup)?$"))continue;if(name.EndsWith(".nota-backup")||name.Contains(".corrotto-")||!Data.Chats.Any(c=>name.StartsWith(c.Id,StringComparison.OrdinalIgnoreCase)))File.Delete(file);}
         foreach(string file in Directory.GetFiles(Root)){string name=Path.GetFileName(file);if(System.Text.RegularExpressions.Regex.IsMatch(name,@"^note\.(legacy-[0-9]+|migrato-v1)\.json(\.nota-backup)?$|^note\.json(\.bak|\.corrotto-[0-9a-f-]+)?\.nota-backup$|^note\.json\.bak$"))File.Delete(file);}
        }
        public string Snapshot() { return json.Serialize(Data); }
        public void Restore(string snapshot) { Data = json.Deserialize<Document>(snapshot); Save(); }
        public Chat AddChat(string name) {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException(L.T("Enter a name."));
            var c = new Chat { Name = name.Trim() }; Data.Chats.Add(c); Data.Selected = c.Id; Save(); return c;
        }
        public Entry AddEntry(Chat c, string text, IEnumerable<string> images) {
            var attachments = images.ToList();
            if (string.IsNullOrWhiteSpace(text) && attachments.Count == 0) throw new ArgumentException(L.T("Write a note or add an image."));
            var n = new Entry { Text = (text ?? "").Trim(), Images = attachments,Quote=c.DraftQuote }; if(c.IsNetwork){n.SenderId=Data.Profile.Id;n.SenderName=Data.Profile.Name;n.Recipients=c.Members.Where(id=>id!=Data.Profile.Id).ToList();n.DeliveredTo=new List<string>();n.SeenBy=new List<string>();foreach(string recipient in n.Recipients)Data.Network.Outbox.Add(new OutgoingEvent{Kind="message",ChatId=c.Id,EntryId=n.Id,PeerId=recipient});}c.Entries.Add(n); c.Draft = ""; c.DraftImages.Clear();c.DraftQuote=null; Save(); return n;
        }
    }
    public class Palette {
        public string Background { get; set; }
        public string Foreground { get; set; }
        public string Accent { get; set; }
        public string Right { get; set; }
        public string Left { get; set; }
        public string Sidebar {get;set;}
        public string Surface {get;set;}
        public string Muted {get;set;}public string Border {get;set;}public string Header {get;set;}public string HeaderText {get;set;}
        public string Hover {get;set;}public string Selection {get;set;}public string SidebarText {get;set;}public string SidebarPreview {get;set;}
        public string RightText {get;set;}public string LeftText {get;set;}
        public string Composer {get;set;}public string ComposerBorder {get;set;}public string ComposerText {get;set;}public string Placeholder {get;set;}
        public string Send {get;set;}public string SendText {get;set;}public string Avatar {get;set;}public string AvatarText {get;set;}
        public string Quote {get;set;}public string ScrollThumb {get;set;}
        public string SidebarSelection {get;set;}public string SidebarHover {get;set;}public string ComposerFocus {get;set;}
        public static Palette Dark() { return new Palette { Background="#1C1C1E", Foreground="#F2F2F7", Accent="#0A84FF", Right="#0A84FF", Left="#333336" }; }
        public static Palette Light() { return new Palette { Background="#F7F7F8", Foreground="#242429", Accent="#007AFF", Right="#007AFF", Left="#E6E6EB" }; }
        public static Palette Graphite() { return new Palette { Background="#181818", Foreground="#E4E4E4", Accent="#A8BBA4", Right="#292B2E", Left="#263C42" }; }
        public static Palette Midnight() { return new Palette { Background="#171A24", Foreground="#E8EAF5", Accent="#8F9AFF", Right="#303654", Left="#23424B" }; }
        public static bool Valid(string value) { return value != null && System.Text.RegularExpressions.Regex.IsMatch(value,"^#[0-9A-Fa-f]{6}$"); }
        public void Normalize(Palette fallback) {
            if (!Valid(Background)) Background=fallback.Background;
            if (!Valid(Foreground)) Foreground=fallback.Foreground;
            if (!Valid(Accent)) Accent=fallback.Accent;
            if (!Valid(Right)) Right=fallback.Right;
            if (!Valid(Left)) Left=fallback.Left;
            if(Sidebar!=null&&!Valid(Sidebar))Sidebar=null;
            if(Surface!=null&&!Valid(Surface))Surface=null;
            foreach(string name in new[]{"Muted","Border","Header","HeaderText","Hover","Selection","SidebarText","SidebarPreview","RightText","LeftText","Composer","ComposerBorder","ComposerText","Placeholder","Send","SendText","Avatar","AvatarText","Quote","ScrollThumb","SidebarSelection","SidebarHover","ComposerFocus"}){var property=typeof(Palette).GetProperty(name);string value=(string)property.GetValue(this,null);if(value!=null&&!Valid(value))property.SetValue(this,null,null);}
        }
    }
    public class Appearance {
        public bool ReduceMotion {get;set;}
        public string ThemeId {get;set;}
        public string Mode { get; set; }
        public string Font { get; set; }
        public Palette Dark { get; set; }
        public Palette Light { get; set; }
        public string LogoMode { get; set; }
        public string LogoColor { get; set; }
        public string LogoSecondaryColor { get; set; }
        public bool LogoBackground { get; set; }
        public double DesktopHeight {get;set;}
        public bool DesktopPreview {get;set;}
        public bool DesktopCollapsedPreview {get;set;}
        public string DesktopLogoMode {get;set;}
        public string DesktopLogoColor {get;set;}
        public string DesktopLogoSecondaryColor {get;set;}
        public double DesktopWidth {get;set;}
        public double DesktopPosition {get;set;}
        public Appearance() { Mode="Dark"; Font="Segoe UI"; Dark=Palette.Dark(); Light=Palette.Light(); LogoMode="Original";LogoColor="#A8BBA4";DesktopWidth=400;DesktopPosition=1;DesktopHeight=360;DesktopPreview=true; }
        public void Normalize() {
            if(!new[]{"Auto","White","Black","Custom"}.Contains(DesktopLogoMode))DesktopLogoMode="Auto";
            if(!Palette.Valid(DesktopLogoColor))DesktopLogoColor=Palette.Valid(LogoColor)?LogoColor:"#A8BBA4";
            if(!Palette.Valid(DesktopLogoSecondaryColor))DesktopLogoSecondaryColor=Palette.Valid(LogoSecondaryColor)?LogoSecondaryColor:"#B3B3B3";
            if(double.IsNaN(DesktopHeight)||double.IsInfinity(DesktopHeight))DesktopHeight=360;DesktopHeight=Math.Max(360,Math.Min(4320,DesktopHeight));
            if(double.IsNaN(DesktopWidth)||double.IsInfinity(DesktopWidth))DesktopWidth=400;
            if(double.IsNaN(DesktopPosition)||double.IsInfinity(DesktopPosition))DesktopPosition=1;
            DesktopWidth=Math.Max(320,Math.Min(720,DesktopWidth));DesktopPosition=Math.Max(0,Math.Min(1,DesktopPosition));
            if (Mode!="Dark" && Mode!="Light" && Mode!="System") Mode="Dark";
            if (string.IsNullOrWhiteSpace(Font)) Font="Segoe UI";
            if(LogoMode!="Original" && LogoMode!="Accent" && LogoMode!="Custom")LogoMode="Original";
            if(!Palette.Valid(LogoColor))LogoColor="#A8BBA4";
            if(!Palette.Valid(LogoSecondaryColor))LogoSecondaryColor="#B3B3B3";
            Dark=Dark??Palette.Dark(); Light=Light??Palette.Light(); Dark.Normalize(Palette.Dark()); Light.Normalize(Palette.Light());
            if(!ThemePreset.All().Any(t=>t.Id==ThemeId))ThemeId="custom";
        }
    }
    public class ThemePreset {
        public string Id,Name;public Palette Dark,Light;
        public ThemePreset(string id,string name,Palette dark,Palette light){Id=id;Name=name;Dark=dark;Light=light;}
        static Palette P(string bg,string fg,string accent,string right,string left,string sidebar,string surface){return new Palette{Background=bg,Foreground=fg,Accent=accent,Right=right,Left=left,Sidebar=sidebar,Surface=surface};}
        public static ThemePreset[] All(){return new[]{
            new ThemePreset("blue",L.T("Message Blue"),P("#1C1C1E","#F2F2F7","#006DDB","#006DDB","#303034","#242426","#29292D"),P("#FFFFFF","#1D1D1F","#0069D9","#0069D9","#E8E8ED","#F3F3F6","#F8F8FA")),
            new ThemePreset("green",L.T("Green"),P("#1B1E1C","#F1F6F2","#197D42","#197D42","#303632","#242925","#2A302B"),P("#FEFFFE","#1D2520","#16753B","#16753B","#E8EEE9","#F2F6F2","#F7FAF7")),
            new ThemePreset("graphite",L.T("Graphite"),P("#1B1B1E","#F0F0F4","#68686F","#45454D","#2E2E34","#232327","#29292E"),P("#FBFBFD","#232329","#60616A","#DADAE2","#EDEDF2","#F0F0F5","#F5F5F9")),
            new ThemePreset("amber",L.T("Amber"),P("#23211B","#F6F2E6","#E7B83D","#D9A92F","#39362C","#2B2921","#302E26"),P("#FFFCF3","#302B1B","#AA7800","#F3CC60","#EDE7D5","#F7F1DE","#FBF6E8")),
            new ThemePreset("navy",L.T("Deep Blue"),P("#101B2A","#ECF2F9","#75A7E5","#254C79","#223347","#142235","#1B2C40"),P("#F4F7FC","#182A40","#204E83","#204E83","#E1E9F3","#EAF0F8","#EFF4FA")),
            new ThemePreset("clay",L.T("Clay"),P("#242320","#F2EDE4","#D49A7E","#735044","#34332F","#2C2B27","#36342F"),P("#FAF8F1","#3B3630","#A65F42","#EEDDD1","#EFEBE2","#F1EDE4","#F6F2EA")),
            new ThemePreset("chalk",L.T("Chalk"),P("#1D1F21","#F0F1F1","#C6D0CC","#3C4542","#2C2F31","#242628","#2E3133"),P("#FAFBFA","#252A28","#4B6358","#DFE8E2","#ECEFED","#F0F3F1","#F5F7F5")),
            new ThemePreset("sky",L.T("Prism"),P("#1B2030","#EDF1FC","#A5B5F8","#3E4F87","#2E354A","#22293B","#2B3246"),P("#F7F9FF","#24334D","#5466BA","#DAE3FC","#ECE9FA","#EEF2FC","#F3F5FD")),
            new ThemePreset("rose",L.T("Rose"),P("#211B20","#F8EFF4","#A23A6B","#A23A6B","#3A3037","#2B2329","#332A31"),P("#FFFBFD","#30232B","#A93668","#A93668","#F0E5EC","#F7EFF4","#FBF5F8"))};}
    }
    public class QuickSend {
        string chatId, entryId;
        long sent;
        public void Arm(string chat, string entry, long now) { chatId=chat; entryId=entry; sent=now; }
        public void Clear() { entryId=null; chatId=null; }
        public string Take(string chat, long now) { var id=chat==chatId && now>=sent && now-sent<=550 ? entryId : null; Clear(); return id; }
    }
    public static class MessageLayout {
        public static void Prepare(IList<Entry> entries) {
            for (int i=0;i<entries.Count;i++) {
                var n=entries[i]; var day=n.Created.ToLocalTime().Date;
                n.ShowDay=i==0 || day!=entries[i-1].Created.ToLocalTime().Date;
                n.StartsGroup=i==0 || n.ShowDay || entries[i-1].ShowTime;
                n.ShowTime=i==entries.Count-1 || n.SenderId!=entries[i+1].SenderId || n.IsLeft!=entries[i+1].IsLeft || day!=entries[i+1].Created.ToLocalTime().Date || entries[i+1].Created-n.Created>TimeSpan.FromMinutes(5) || entries[i+1].Created<n.Created;
            }
        }
    }
    // Only a clean pair of right-control taps counts; ordinary Ctrl shortcuts pass through.
    public class TapDetector {
        bool down, chord;
        long pressed, last = -10000;
        public bool Key(int vk, bool isDown, long now, bool modifierHeld) {
            if (vk != 0xA3) { if (isDown) { chord = true; last = -10000; } return false; }
            if (isDown) { if (!down) { down = true; chord = modifierHeld; pressed = now; } return false; }
            if (!down) return false;
            down = false;
            if (chord || now - pressed > 400) { last = -10000; return false; }
            if (now - last <= 550) { last = -10000; return true; }
            last = now; return false;
        }
    }
}
