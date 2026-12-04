using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Nota;

// Compare a preserved v2/v3 archive with an updated store. Never print note contents.
class ArchiveMigrationCheck {
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=64000000};
 static void Same(object before,object after,string field){
  var a=before as IDictionary<string,object>;var b=after as IDictionary<string,object>;
  if(a!=null){if(b==null)throw new Exception("Tipo diverso: "+field);foreach(var item in a){object value;if(!b.TryGetValue(item.Key,out value))throw new Exception("Campo mancante: "+field+"/"+item.Key);Same(item.Value,value,field+"/"+item.Key);}return;}
  var aa=before as IList;var bb=after as IList;
  if(aa!=null){if(bb==null||aa.Count!=bb.Count)throw new Exception("Numero elementi diverso: "+field);for(int i=0;i<aa.Count;i++)Same(aa[i],bb[i],field+"/"+i);return;}
  if(before==null&&after==null)return;
  if(!object.Equals(before,after))throw new Exception("Valore diverso: "+field);
 }
 static object Read(string path){if(!File.Exists(path)&&path.EndsWith(".json")&&File.Exists(Path.ChangeExtension(path,".nota")))return Json.DeserializeObject(System.Text.Encoding.UTF8.GetString(ArchiveCodec.Unpack(File.ReadAllBytes(Path.ChangeExtension(path,".nota")))));return Json.DeserializeObject(File.ReadAllText(path));}
 static object Shape(object value){return Json.DeserializeObject(Json.Serialize(value));}
 static int Main(string[] args){try{
  if(args.Length!=2||LocationTransfer.Same(args[0],args[1]))throw new Exception("Indicare backup e destinazione separata");
  var store=new Store(args[1]);store.Save();
  Same(Read(Path.Combine(args[0],"archivio.json")),Read(Path.Combine(args[1],"archivio.json")),"indice");
  Same(Read(Path.Combine(args[0],"impostazioni.json")),Read(Path.Combine(args[1],"impostazioni.json")),"impostazioni");
  int notes=0,images=0;
  foreach(var chat in store.Data.Chats){
   Same(Read(Path.Combine(args[0],"chat",chat.Id+".json")),Shape(new StoredChat{Id=chat.Id,Entries=chat.Entries}),"messaggi");
   Same(Read(Path.Combine(args[0],"bozze",chat.Id+".json")),Shape(new StoredDraft{Text=chat.Draft,Images=chat.DraftImages,Quote=chat.DraftQuote,Reading=chat.Reading}),"bozze");notes+=chat.Entries.Count;
  }
  foreach(string file in Directory.GetFiles(Path.Combine(args[0],"immagini"))){string name=Path.GetFileName(file);bool protectedImage=name.EndsWith(".nimg");if(protectedImage)name=name.Substring(0,name.Length-5);if(!new[]{".png",".jpg",".jpeg",".gif",".bmp",".webp",".tif",".tiff"}.Contains(Path.GetExtension(name).ToLowerInvariant()))continue;if(!(protectedImage?ArchiveCodec.Unpack(File.ReadAllBytes(file)):File.ReadAllBytes(file)).SequenceEqual(File.ReadAllBytes(store.ImagePath(name))))throw new Exception("Immagine differente");if(File.Exists(Path.Combine(args[1],"immagini",name)))throw new Exception("Immagine non cifrata");images++;}
  if(Directory.GetFiles(Path.Combine(args[1],"chat"),"*.json").Length>0||Directory.GetFiles(Path.Combine(args[1],"bozze"),"*.json").Length>0)throw new Exception("Messaggi in chiaro rimasti");
  store.ClearCache();Console.WriteLine("MIGRATION PASSED: "+store.Data.Chats.Count+" chat, "+notes+" messaggi, "+images+" immagini; bozze e configurazione preservate.");return 0;
 }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
}
