using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Nota {
 public static class AppVersion {
  public static string Name { get { var a=(AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(AppVersion).Assembly,typeof(AssemblyInformationalVersionAttribute));return a==null?"4.0.2":a.InformationalVersion; } }
  public static Version Number {get {return Parse(Name);}}
  public static Version Parse(string name) {
   var m=Regex.Match(name??"",@"^(?:Nota\s+)?v?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?(?:\.(\d{1,5}))?$",RegexOptions.IgnoreCase);
   if(!m.Success)throw new FormatException("Usa un nome release come 4.1.0, v4.1.0 o Nota 4.1.0.");
   var n=Enumerable.Range(1,4).Select(i=>m.Groups[i].Success?int.Parse(m.Groups[i].Value):0).ToArray();
   if(n.Any(i=>i>65534))throw new FormatException("Numero di versione fuori intervallo.");
   return new Version(n[0],n[1],n[2],n[3]);
  }
 }
 public sealed class ReleaseAsset { public string name, browser_download_url, digest;public long size; }
 public sealed class AppRelease {
  public string name,tag_name,html_url;public bool draft,prerelease;public ReleaseAsset[] assets;
  public ReleaseAsset Package {get{return assets==null?null:assets.SingleOrDefault(a=>a.name=="Nota-update.zip");}}
 }
 public static class ReleasePolicy {
  public const string Repository="sean-pegoraro-sorgetech/Notes";
  public const string ReleasesUrl="https://github.com/"+Repository+"/releases";
  public const long MaxPackage=32*1024*1024;
  public static AppRelease Parse(string json,Version current) {
   var release=new JavaScriptSerializer().Deserialize<AppRelease>(json);
   if(release==null||release.draft||release.prerelease)return null;
   if(AppVersion.Parse(release.name)<=current)return null;
   if(string.IsNullOrWhiteSpace(release.tag_name)||release.tag_name.Length>200)throw new IOException("Tag della release non valido.");
   return release;
  }
  public static void ValidateAsset(AppRelease release) {
   var a=release.Package;
   if(a==null)throw new IOException("La release è pubblicata, ma il pacchetto è ancora in preparazione. Riprova tra poco.");
   if(a.size<=0||a.size>MaxPackage||!Regex.IsMatch(a.digest??"",@"^sha256:[a-fA-F0-9]{64}$"))throw new IOException("Il pacchetto non ha una verifica SHA-256 valida.");
   Uri url;if(!Uri.TryCreate(a.browser_download_url,UriKind.Absolute,out url)||!AllowedDownload(url)||url.Host!="github.com"||!url.AbsolutePath.StartsWith("/"+Repository+"/releases/download/",StringComparison.OrdinalIgnoreCase))throw new IOException("Indirizzo del pacchetto non valido.");
  }
  public static bool AllowedDownload(Uri u) {return u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo.Length==0&&(u.Host=="github.com"||u.Host=="api.github.com"||u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com");}
  public static void ValidateMain(string json) {
   var value=new JavaScriptSerializer().Deserialize<Comparison>(json);
   if(value==null||(value.status!="ahead"&&value.status!="identical")||value.base_commit==null||value.merge_base_commit==null||string.IsNullOrEmpty(value.base_commit.sha)||value.base_commit.sha!=value.merge_base_commit.sha)throw new IOException("La release non appartiene alla cronologia di main.");
  }
  public sealed class Commit {public string sha;}
  public sealed class Comparison {public string status;public Commit base_commit,merge_base_commit;}
 }
 public sealed class UpdateClient {
  readonly CancellationToken cancellation;
  public UpdateClient(CancellationToken token){cancellation=token;}
  HttpWebResponse Open(Uri url) {
   for(int redirects=0;redirects<6;redirects++) {
    cancellation.ThrowIfCancellationRequested();if(!ReleasePolicy.AllowedDownload(url))throw new IOException("Reindirizzamento non attendibile.");
    var request=(HttpWebRequest)WebRequest.Create(url);request.AllowAutoRedirect=false;request.Timeout=15000;request.ReadWriteTimeout=15000;request.UserAgent="Nota/"+AppVersion.Number;request.Accept=url.Host=="api.github.com"?"application/vnd.github+json":"application/octet-stream";
    if(url.Host=="api.github.com")request.Headers["X-GitHub-Api-Version"]="2022-11-28";
    request.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
    HttpWebResponse response;using(cancellation.Register(request.Abort))response=(HttpWebResponse)request.GetResponse();
    int status=(int)response.StatusCode;if(status>=300&&status<400){string next=response.Headers["Location"];response.Dispose();url=new Uri(url,next);continue;}
    return response;
   }
   throw new IOException("Troppi reindirizzamenti durante il download.");
  }
  string Json(string path) {
   using(var response=Open(new Uri("https://api.github.com/repos/"+ReleasePolicy.Repository+path)))using(var stream=response.GetResponseStream())using(var memory=new MemoryStream()) {
    Copy(stream,memory,2*1024*1024,null);return Encoding.UTF8.GetString(memory.ToArray());
   }
  }
  void Copy(Stream input,Stream output,long maximum,Action<long> progress) {
   var buffer=new byte[32768];long total=0;int count;
   while((count=input.Read(buffer,0,buffer.Length))>0){cancellation.ThrowIfCancellationRequested();total+=count;if(total>maximum)throw new IOException("Download più grande del previsto.");output.Write(buffer,0,count);if(progress!=null)progress(total);}
  }
  public AppRelease Check() {
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   string json;try {json=Json("/releases/latest");}catch(WebException e){var response=e.Response as HttpWebResponse;if(response!=null&&response.StatusCode==HttpStatusCode.NotFound){response.Dispose();return null;}throw;}
   var release=ReleasePolicy.Parse(json,AppVersion.Number);if(release==null)return null;
   ReleasePolicy.ValidateMain(Json("/compare/"+Uri.EscapeDataString(release.tag_name)+"...main"));return release;
  }
  public string Download(AppRelease release,Action<int> progress) {
   ReleasePolicy.ValidateAsset(release);string stage=UpdateFiles.NewStage(),file=Path.Combine(stage,"package.zip");
   try {
    using(var response=Open(new Uri(release.Package.browser_download_url)))using(var source=response.GetResponseStream())using(var output=File.Create(file))Copy(source,output,release.Package.size,n=>{if(progress!=null)progress((int)(n*100/release.Package.size));});
    if(new FileInfo(file).Length!=release.Package.size)throw new IOException("Download incompleto.");
    UpdateFiles.VerifyHash(file,release.Package.digest.Substring(7));
    UpdateFiles.Extract(file,Path.Combine(stage,"payload"));UpdateFiles.VerifyVersion(Path.Combine(stage,"payload","Nota.exe"),release.name);
    File.Delete(file);return stage;
   }catch{UpdateFiles.DeleteStage(stage);throw;}
  }
 }
 public static class UpdateFiles {
  public static readonly string[] Names={"Nota.exe","Nota.exe.config","LEGGIMI.txt"};
  public static string Root {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nota","Updates");}}
  public static string Hash(string file){using(var sha=SHA256.Create())using(var input=File.OpenRead(file))return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();}
  public static void VerifyHash(string file,string expected){if(!string.Equals(Hash(file),expected,StringComparison.OrdinalIgnoreCase))throw new IOException("Il download non corrisponde al pacchetto pubblicato. Riprova.");}
  public static void RejectLinks(string path) {if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Il file di aggiornamento è un collegamento non supportato.");for(var p=new DirectoryInfo(Path.GetFullPath(path));p!=null;p=p.Parent)if(p.Exists&&(p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Il percorso di aggiornamento contiene un collegamento non supportato.");}
  public static void ValidateStage(string stage) {
   string full=Path.GetFullPath(stage);Guid id;
   if(!string.Equals(Path.GetDirectoryName(full),Path.GetFullPath(Root),StringComparison.OrdinalIgnoreCase)||!Guid.TryParseExact(Path.GetFileName(full),"N",out id))throw new IOException("Cartella di aggiornamento non valida.");
   RejectLinks(full);
  }
  public static string NewStage(){RejectLinks(Root);Directory.CreateDirectory(Root);string path=Path.Combine(Root,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(path);return path;}
  public static void Prune(){try{if(!Directory.Exists(Root))return;foreach(string stage in Directory.GetDirectories(Root)){if(Directory.GetLastWriteTimeUtc(stage)<DateTime.UtcNow.AddDays(-30)&&File.Exists(Path.Combine(stage,"complete")))DeleteStage(stage);}}catch(IOException){}catch(UnauthorizedAccessException){}}
  public static void DeleteStage(string stage){try{ValidateStage(stage);if(Directory.Exists(stage)){foreach(string p in Directory.EnumerateDirectories(stage,"*",SearchOption.AllDirectories))RejectLinks(p);Directory.Delete(stage,true);}}catch(IOException){}catch(UnauthorizedAccessException){}}
  public static void Extract(string package,string destination) {
   RejectLinks(destination);Directory.CreateDirectory(destination);
   using(var zip=ZipFile.OpenRead(package)) {
    if(zip.Entries.Count<2||zip.Entries.Count>Names.Length||zip.Entries.Select(e=>e.FullName).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=zip.Entries.Count||zip.Entries.Any(e=>!Names.Contains(e.FullName)||e.Length<=0||e.Length>ReleasePolicy.MaxPackage)||!zip.Entries.Any(e=>e.FullName=="Nota.exe")||!zip.Entries.Any(e=>e.FullName=="Nota.exe.config")||zip.Entries.Sum(e=>e.Length)>ReleasePolicy.MaxPackage)throw new IOException("Contenuto del pacchetto non valido.");
    foreach(var entry in zip.Entries)using(var source=entry.Open())using(var target=new FileStream(Path.Combine(destination,entry.FullName),FileMode.CreateNew)){
     var buffer=new byte[32768];int n;long size=0;while((n=source.Read(buffer,0,buffer.Length))>0){size+=n;if(size>entry.Length)throw new IOException("Dimensione del file non valida.");target.Write(buffer,0,n);}if(size!=entry.Length)throw new IOException("File incompleto.");
    }
   }
  }
  public static void VerifyVersion(string exe,string release) {var info=FileVersionInfo.GetVersionInfo(exe);if(info.ProductName!="Nota"||info.ProductVersion!=release||AppVersion.Parse(info.ProductVersion)!=AppVersion.Parse(release))throw new IOException("L'eseguibile non corrisponde al nome della release.");}
  public static string Quote(string arg){var result=new StringBuilder("\"");int slashes=0;foreach(char c in arg){if(c=='\\'){slashes++;continue;}result.Append('\\',c=='"'?slashes*2+1:slashes);result.Append(c);slashes=0;}result.Append('\\',slashes*2);return result.Append('"').ToString();}
 }
}
