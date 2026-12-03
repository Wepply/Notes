using System;
using System.IO;
using System.Linq;
namespace Nota {
 class Tests {
  static void Check(bool x, string name) { if (!x) throw new Exception(name); Console.WriteLine("PASS " + name); }
  static int Main() {
   string root = Path.Combine(Path.GetTempPath(), "Nota-test-" + Guid.NewGuid().ToString("N"));
   try {
    var send = new QuickSend(); var first = new Entry { Text = "Nota doppio invio" };
    send.Arm("chat-a",first.Id,100);
    Check(send.Take("chat-a",400) == first.Id && send.Take("chat-a",410) == null, "Doppio Invio seleziona una sola volta il messaggio appena inviato");
    send.Arm("chat-a",first.Id,100); Check(send.Take("chat-b",200) == null, "Doppio Invio non sposta messaggi in altre chat");
    send.Arm("chat-a",first.Id,100); Check(send.Take("chat-a",701) == null, "Un Invio tardivo non sposta il messaggio");
    send.Arm("chat-a",first.Id,100); send.Clear(); Check(send.Take("chat-a",200) == null, "Scrittura o cambio focus annullano il doppio Invio");
    var instant = DateTime.Today.AddHours(12).ToUniversalTime();
    var sequence = new[] { new Entry {Created=instant}, new Entry {Created=instant.AddMinutes(1)}, new Entry {Created=instant.AddMinutes(2),IsLeft=true}, new Entry {Created=instant.AddMinutes(3),IsLeft=true} };
    MessageLayout.Prepare(sequence);
    Check(!sequence[0].ShowTime && sequence[1].ShowTime && !sequence[2].ShowTime && sequence[3].ShowTime, "Orario esterno separato quando cambia il lato");
    Check(sequence[0].ShowDay && !sequence[1].ShowDay, "Data unica per il giorno");
    Check(sequence[0].StartsGroup && !sequence[1].StartsGroup && sequence[2].StartsGroup && !sequence[3].StartsGroup, "Spaziatura compatta solo per messaggi consecutivi dello stesso gruppo");
    var s = new Store(root); var c = s.AddChat("Lavoro");
    var quoted=new Entry {Text="Messaggio originale",Images=new System.Collections.Generic.List<string>{"quoted.png"}};c.DraftQuote=Quote.From(quoted);s.Save();
    Check(new Store(root).Data.Chats.Last().DraftQuote.Text=="Messaggio originale","Citazione nella bozza persiste");
    var n = s.AddEntry(c, "Prima nota àè \nseconda riga", new string[] { "example.png" });
    n.Done = true; n.Text = "Modificata ✓"; n.IsLeft = true; c.Name = "Progetti";
    n.Pinned=true;n.IsSelected=true;n.IsSelecting=true;
    s.Data.Appearance.Dark.Accent = "#5482FF"; s.Data.Appearance.Light.Background = "#F0F0F0"; s.Data.Appearance.Mode = "System";s.Data.Appearance.LogoMode="Custom";s.Data.Appearance.LogoColor="#CC8844";s.Data.Appearance.LogoSecondaryColor="#5482FF";s.Data.Appearance.LogoBackground=true; s.Save();
    s = new Store(root); c = s.Data.Chats.Last();
    Check(c.Entries[0].Quote.Text=="Messaggio originale"&&c.Entries[0].Quote.Images.Single()=="quoted.png"&&c.Entries[0].Pinned&&c.DraftQuote==null&&!c.Entries[0].IsSelected&&!c.Entries[0].IsSelecting,"Citazioni e fissati persistono, selezione temporanea esclusa dall'archivio");
    Check(c.Entries[0].IsLeft && s.Data.Appearance.Dark.Accent == "#5482FF" && s.Data.Appearance.Light.Background == "#F0F0F0" && s.Data.Appearance.Mode == "System", "Lato messaggio e colori personalizzati persistono al riavvio");
    Check(s.Data.Appearance.LogoMode=="Custom"&&s.Data.Appearance.LogoColor=="#CC8844"&&s.Data.Appearance.LogoSecondaryColor=="#5482FF"&&s.Data.Appearance.LogoBackground,"Entrambi i colori del logo e lo sfondo persistono");
    Check(c.Name == "Progetti" && c.Entries.Single().Text == "Modificata ✓" && c.Entries[0].Done && c.Entries[0].Images[0] == "example.png", "Creazione, rinomina, modifica, completamento e immagini persistono al riavvio");
    c.Draft = "Bozza"; c.DraftImages.Add("draft.png"); s.Save();
    s = new Store(root); Check(s.Data.Chats.Last().Draft == "Bozza" && s.Data.Chats.Last().DraftImages.Count == 1, "Bozze per chat persistenti");
    string snap = s.Snapshot(); s.Data.Chats.RemoveAt(1); s.Save(); s.Restore(snap);
    Check(new Store(root).Data.Chats.Last().Entries.Count == 1, "Eliminazione chat annullabile con tutte le note");
    c = s.Data.Chats.Last(); snap = s.Snapshot(); c.Entries.Clear(); s.Save();
    Check(new Store(root).Data.Chats.Last().Entries.Count == 0, "Eliminazione nota persistente");
    s.Restore(snap); Check(s.Data.Chats.Last().Entries.Count == 1, "Annulla eliminazione nota");
    bool rejected = false; try { s.ImagePath("../outside.png"); } catch(IOException) { rejected = true; }
    Check(rejected, "Percorsi immagini confinati alla cartella dati");
    rejected = false; try { s.AddEntry(s.Data.Chats[0], "  ", new string[0]); } catch(ArgumentException) { rejected = true; }
    Check(rejected, "Note vuote rifiutate");
    s.Save(); File.WriteAllText(s.FilePath, "broken"); s = new Store(root);
    Check(s.Warning != null && s.Data.Chats.Count == 2 && Directory.GetFiles(root, "*.corrotto-*").Length == 1, "Recupero backup senza distruggere il file corrotto");
    var t = new TapDetector(); t.Key(0xA3,true,100,false); Check(!t.Key(0xA3,false,150,false),"Un solo Ctrl destro non apre");
    t.Key(0xA3,true,220,false); Check(t.Key(0xA3,false,260,false),"Doppio Ctrl destro apre");
    t.Key(0xA3,true,500,false); t.Key(0x43,true,550,false); t.Key(0xA3,false,570,false); t.Key(0xA3,true,650,false);
    Check(!t.Key(0xA3,false,670,false),"Ctrl+C non conta come tocco");
    t = new TapDetector(); t.Key(0xA3,true,0,false); t.Key(0xA3,false,500,false); t.Key(0xA3,true,550,false); Check(!t.Key(0xA3,false,570,false),"Pressione lunga ignorata");
    t = new TapDetector(); t.Key(0xA3,true,0,true); t.Key(0xA3,false,40,false); t.Key(0xA3,true,80,false); Check(!t.Key(0xA3,false,100,false),"Combinazioni con altri modificatori ignorate");
    t=new TapDetector();t.Key(0xA3,true,0,false);t.Key(0xA3,false,50,false);t.Key(0xA3,true,500,false);Check(t.Key(0xA3,false,550,false),"Doppio Ctrl accetta anche tocchi distanziati di mezzo secondo");
    t=new TapDetector();t.Key(0xA3,true,0,false);t.Key(0xA3,false,50,false);t.Key(0xA3,true,650,false);Check(!t.Key(0xA3,false,700,false),"Due tocchi separati non aprono l'app");
    string app=Path.Combine(root,"app"),data=Path.Combine(root,"archive"),targetApp=Path.Combine(root,"new-app"),targetData=Path.Combine(root,"new-data");
    Directory.CreateDirectory(app);File.WriteAllText(Path.Combine(app,"Nota.exe"),"fixture executable");File.WriteAllText(Path.Combine(app,"Nota.exe.config"),"fixture config");
    var archive=new Store(data);archive.AddEntry(archive.Data.Chats[0],"Da conservare",new[]{"image.png"});File.WriteAllBytes(archive.ImagePath("image.png"),new byte[]{1,2,3,4});
    Check(AppLocationSettings.DataPath(app)==Path.Combine(app,"Dati"),"Avvio senza configurazione mantiene Dati accanto all'app");
    string moved=LocationTransfer.Prepare(Path.Combine(app,"Nota.exe"),data,targetApp,targetData);
    Check(File.Exists(moved)&&File.Exists(Path.Combine(targetApp,"Nota.exe.config"))&&LocationTransfer.Same(AppLocationSettings.DataPath(targetApp),targetData),"Posizioni app e dati separate configurate");
    Check(File.ReadAllText(archive.FilePath)==File.ReadAllText(Path.Combine(targetData,"archivio.json"))&&File.ReadAllBytes(Path.Combine(targetData,"immagini","image.png")).SequenceEqual(new byte[]{1,2,3,4})&&File.Exists(archive.ImagePath("image.png")),"Migrazione copia note e immagini e conserva gli originali");
    rejected=false;try{LocationTransfer.Prepare(Path.Combine(app,"Nota.exe"),data,app,targetData);}catch(IOException){rejected=true;}Check(rejected,"Migrazione non sovrascrive una cartella dati occupata");
    rejected=false;try{LocationTransfer.Validate(app,data,app,Path.Combine(data,"nested"));}catch(IOException){rejected=true;}Check(rejected,"Migrazione impedisce copie ricorsive dentro il vecchio archivio");
    string another=Path.Combine(root,"other");rejected=false;try{LocationTransfer.Validate(app,data,targetApp,another);}catch(IOException){rejected=true;}Check(rejected,"Migrazione non sovrascrive un'altra copia dell'app");
    LocationTransfer.Prepare(Path.Combine(app,"Nota.exe"),data,app,data);Check(LocationTransfer.Same(AppLocationSettings.DataPath(app),data),"Percorso dati persistente anche mantenendo la posizione app");
    Console.WriteLine("ALL TESTS PASSED"); return 0;
   } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
   finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
  }
 }
}
