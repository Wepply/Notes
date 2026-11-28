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
        [ScriptIgnore] public string Preview {get{return string.IsNullOrWhiteSpace(Text)?"Immagine" : Text;}}
        public Quote(){Images=new List<string>();Text="";}
        public static Quote From(Entry entry){return new Quote {EntryId=entry.Id,Text=entry.Text,Images=new List<string>(entry.Images),Created=entry.Created,Done=entry.Done};}
    }
    public class Entry : System.ComponentModel.INotifyPropertyChanged {
        public string Id { get; set; }
        public string Text { get; set; }
        public bool Done { get; set; }
        public bool IsLeft { get; set; }
        public bool Pinned {get;set;}
        public Quote Quote {get;set;}
        bool selected,selecting,actionsOpen;
        [ScriptIgnore] public bool IsSelected {get{return selected;}set{selected=value;Changed("IsSelected");}}
        [ScriptIgnore] public bool IsSelecting {get{return selecting;}set{selecting=value;Changed("IsSelecting");}}
        [ScriptIgnore] public bool ActionsOpen {get{return actionsOpen;}set{actionsOpen=value;Changed("ActionsOpen");}}
        [ScriptIgnore] public string Preview {get{return string.IsNullOrWhiteSpace(Text)?"Immagine":Text;}}
        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        void Changed(string property){var handler=PropertyChanged;if(handler!=null)handler(this,new System.ComponentModel.PropertyChangedEventArgs(property));}
        public DateTime Created { get; set; }
        public List<string> Images { get; set; }
        [ScriptIgnore] public bool ShowDay { get; set; }
        [ScriptIgnore] public bool ShowTime { get; set; }
        [ScriptIgnore] public bool StartsGroup { get; set; }
        [ScriptIgnore] public string TimeLabel { get { return Created.ToLocalTime().ToString("HH:mm"); } }
        [ScriptIgnore] public string DayLabel {
            get {
                var day = Created.ToLocalTime().Date;
                if (day == DateTime.Today) return "Oggi";
                if (day == DateTime.Today.AddDays(-1)) return "Ieri";
                return day.ToString("d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("it-IT"));
            }
        }
        public Entry() { Id = Guid.NewGuid().ToString("N"); Text = ""; Images = new List<string>(); Created = DateTime.UtcNow; }
    }
    public class Chat {
        public string Id { get; set; }
        public string Name { get; set; }
        public List<Entry> Entries { get; set; }
        public string Draft { get; set; }
        public List<string> DraftImages { get; set; }
        public Quote DraftQuote {get;set;}
        public string CountLabel { get { return Entries.Count(e => !e.Done) + " da fare"; } }
        [ScriptIgnore] public string Initial {get{return string.IsNullOrWhiteSpace(Name)?"N":System.Globalization.StringInfo.GetNextTextElement(Name.Trim()).ToUpperInvariant();}}
        [ScriptIgnore] public string Preview {get{var entry=Entries.LastOrDefault();if(entry==null)return "Nessuna nota";return (entry.Done?"✓  ":"")+(string.IsNullOrWhiteSpace(entry.Text)?"Immagine":entry.Text.Replace("\r", " ").Replace("\n", " "));}}
        public Chat() { Id = Guid.NewGuid().ToString("N"); Name = "Appunti"; Entries = new List<Entry>(); Draft = ""; DraftImages = new List<string>(); }
    }
    public class Document {
        public Appearance Appearance { get; set; }
        public bool SidebarCollapsed { get; set; }
        public double SidebarWidth {get;set;}
        public int Version { get; set; }
        public List<Chat> Chats { get; set; }
        public string Selected { get; set; }
        public Document() { Version = 1; Chats = new List<Chat>(); Appearance = new Appearance(); SidebarWidth=224; }
    }
    public class Store {
        public readonly string Root;
        public string Warning;
        public Document Data;
        public string FilePath { get { return Path.Combine(Root, "note.json"); } }
        readonly JavaScriptSerializer json = new JavaScriptSerializer { MaxJsonLength = 64000000 };
        public Store(string root) {
            Root = Path.GetFullPath(root);
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Path.Combine(Root, "immagini"));
            if (File.Exists(FilePath)) {
                try { Data = Read(FilePath); }
                catch (Exception) {
                    if (!File.Exists(FilePath + ".bak")) throw new IOException("Archivio non leggibile. I file sono stati conservati in " + Root);
                    Data = Read(FilePath + ".bak");
                    File.Copy(FilePath, FilePath + ".corrotto-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                    Warning = "Recuperata la copia di sicurezza. Il file originale è stato conservato.";
                }
            } else { Data = new Document(); Data.Chats.Add(new Chat()); Data.Selected = Data.Chats[0].Id; Save(); }
        }
        Document Read(string path) {
            var d = json.Deserialize<Document>(File.ReadAllText(path));
            if (d == null || d.Version != 1 || d.Chats == null || d.Chats.Count == 0) throw new IOException("Formato archivio non valido.");
            d.Appearance = d.Appearance ?? new Appearance(); d.Appearance.Normalize();
            if(double.IsNaN(d.SidebarWidth)||double.IsInfinity(d.SidebarWidth)||d.SidebarWidth<172)d.SidebarWidth=172;d.SidebarWidth=Math.Min(320,d.SidebarWidth);
            foreach (var c in d.Chats) {
                if (c == null || c.Entries == null || string.IsNullOrWhiteSpace(c.Id) || string.IsNullOrWhiteSpace(c.Name)) throw new IOException("Chat non valida.");
                c.Draft = c.Draft ?? ""; c.DraftImages = c.DraftImages ?? new List<string>();
                foreach (var n in c.Entries) {
                    if (n == null || n.Images == null) throw new IOException("Nota non valida.");
                    n.Text = n.Text ?? "";
                    foreach (var image in n.Images) ImagePath(image);
                    if(n.Quote!=null){n.Quote.Images=n.Quote.Images??new List<string>();foreach(var image in n.Quote.Images)ImagePath(image);}
                }
                foreach (var image in c.DraftImages) ImagePath(image);
                if(c.DraftQuote!=null){c.DraftQuote.Images=c.DraftQuote.Images??new List<string>();foreach(var image in c.DraftQuote.Images)ImagePath(image);}
            }
            return d;
        }
        public void Save() {
            string tmp = FilePath + ".tmp";
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                var bytes = System.Text.Encoding.UTF8.GetBytes(json.Serialize(Data));
                f.Write(bytes, 0, bytes.Length); f.Flush(true);
            }
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak");
            else File.Move(tmp, FilePath);
        }
        public string ImagePath(string name) {
            if (string.IsNullOrWhiteSpace(name) || name != Path.GetFileName(name) || name.Contains(":") || name.Contains("..")) throw new IOException("Nome immagine non valido.");
            return Path.Combine(Root, "immagini", name);
        }
        public string Snapshot() { return json.Serialize(Data); }
        public void Restore(string snapshot) { Data = json.Deserialize<Document>(snapshot); Save(); }
        public Chat AddChat(string name) {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Inserisci un nome.");
            var c = new Chat { Name = name.Trim() }; Data.Chats.Add(c); Data.Selected = c.Id; Save(); return c;
        }
        public Entry AddEntry(Chat c, string text, IEnumerable<string> images) {
            var attachments = images.ToList();
            if (string.IsNullOrWhiteSpace(text) && attachments.Count == 0) throw new ArgumentException("Scrivi una nota o aggiungi un'immagine.");
            var n = new Entry { Text = (text ?? "").Trim(), Images = attachments,Quote=c.DraftQuote }; c.Entries.Add(n); c.Draft = ""; c.DraftImages.Clear();c.DraftQuote=null; Save(); return n;
        }
    }
    public class Palette {
        public string Background { get; set; }
        public string Foreground { get; set; }
        public string Accent { get; set; }
        public string Right { get; set; }
        public string Left { get; set; }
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
        }
    }
    public class Appearance {
        public string Mode { get; set; }
        public string Font { get; set; }
        public Palette Dark { get; set; }
        public Palette Light { get; set; }
        public string LogoMode { get; set; }
        public string LogoColor { get; set; }
        public string LogoSecondaryColor { get; set; }
        public bool LogoBackground { get; set; }
        public Appearance() { Mode="Dark"; Font="Segoe UI"; Dark=Palette.Dark(); Light=Palette.Light(); LogoMode="Original";LogoColor="#A8BBA4"; }
        public void Normalize() {
            if (Mode!="Dark" && Mode!="Light" && Mode!="System") Mode="Dark";
            if (string.IsNullOrWhiteSpace(Font)) Font="Segoe UI";
            if(LogoMode!="Original" && LogoMode!="Accent" && LogoMode!="Custom")LogoMode="Original";
            if(!Palette.Valid(LogoColor))LogoColor="#A8BBA4";
            if(!Palette.Valid(LogoSecondaryColor))LogoSecondaryColor="#B3B3B3";
            Dark=Dark??Palette.Dark(); Light=Light??Palette.Light(); Dark.Normalize(Palette.Dark()); Light.Normalize(Palette.Light());
        }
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
                n.ShowTime=i==entries.Count-1 || n.IsLeft!=entries[i+1].IsLeft || day!=entries[i+1].Created.ToLocalTime().Date || entries[i+1].Created-n.Created>TimeSpan.FromMinutes(5) || entries[i+1].Created<n.Created;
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
