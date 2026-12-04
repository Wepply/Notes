using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Security.Cryptography;using System.Security.Cryptography.X509Certificates;using System.Web.Script.Serialization;
namespace Nota {
 public sealed class SavedReadingPosition {public string Anchor{get;set;}public double Offset{get;set;}public double AnchorY{get;set;}public bool Bottom{get;set;}}
 public partial class Chat {
  public string Kind{get;set;}public string NetworkName{get;set;}public List<string> Members{get;set;}public string Owner{get;set;}public bool LocalAlias{get;set;}public SavedReadingPosition Reading{get;set;}
  [ScriptIgnore]public bool IsNetwork{get{return Kind=="direct"||Kind=="group";}}
  [ScriptIgnore]public string ParticipantIcon{get{return IsGroup?"M9,2 A4,4 0 1 1 9,10 A4,4 0 1 1 9,2 M1,21 V18 A8,7 0 0 1 17,18 V21 Z M17,3 A4,4 0 0 1 17,10 L17,12 A7,7 0 0 1 23,18 V21 H20 V18 Q20,13 17,12":"M12,2 A4,4 0 1 1 12,10 A4,4 0 1 1 12,2 M4,21 V18 A8,7 0 0 1 20,18 V21 Z";}}
  [ScriptIgnore]public bool IsPerson{get{return Kind=="direct";}}
  [ScriptIgnore]public bool IsGroup{get{return Kind=="group";}}
  [ScriptIgnore]public bool Online{get;set;}
  string avatar;[ScriptIgnore]public string Avatar{get{return avatar;}set{if(avatar==value)return;avatar=value;Changed("Avatar");}}
  int unread;[ScriptIgnore]public int UnreadCount{get{return unread;}set{if(unread==value)return;unread=value;Changed("UnreadCount");Changed("HasUnread");Changed("UnreadLabel");}}
  [ScriptIgnore]public bool HasUnread{get{return UnreadCount>0;}}[ScriptIgnore]public string UnreadLabel{get{return UnreadCount>99?"99+":UnreadCount.ToString();}}
 }
 public partial class Entry {
  bool unreadStart;string senderAvatar;[ScriptIgnore]public bool UnreadStart{get{return unreadStart;}set{unreadStart=value;Changed("UnreadStart");}}
  [ScriptIgnore]public bool CanEdit{get{return string.IsNullOrEmpty(SenderId)||!IsLeft;}}
  [ScriptIgnore]public string SenderAvatar{get{return senderAvatar;}set{if(senderAvatar==value)return;senderAvatar=value;Changed("SenderAvatar");}}
  public void RefreshAuthor(){Changed("SenderName");Changed("HasSender");Changed("CanEdit");}
  public long PinVersion{get;set;}public string PinActor{get;set;}public string SenderId{get;set;}public string SenderName{get;set;}public List<string> Recipients{get;set;}public List<string> DeliveredTo{get;set;}public List<string> SeenBy{get;set;}public bool SeenLocally{get;set;}
  [ScriptIgnore]public bool HasSender{get{return !string.IsNullOrEmpty(SenderName);}}
  [ScriptIgnore]public bool HasReceipt{get{return !string.IsNullOrEmpty(SenderId)&&Recipients!=null&&Recipients.Count>0;}}
  [ScriptIgnore]public string Delivery{get{return !HasReceipt?"":Recipients.All(p=>SeenBy!=null&&SeenBy.Contains(p))?"seen":Recipients.All(p=>DeliveredTo!=null&&DeliveredTo.Contains(p))?"sent":"pending";}}
  [ScriptIgnore]public string DeliveryHint{get{return HasSendError?L.T("Delivery pending · ")+SendError:Delivery=="seen"?L.T("Seen by everyone"):Delivery=="sent"?L.T("Sent · awaiting read receipt"):L.T("Waiting to send");}}
  string sendError;[ScriptIgnore]public string SendError{get{return sendError;}set{sendError=value;Changed("SendError");Changed("HasSendError");Changed("DeliveryHint");}}[ScriptIgnore]public bool HasSendError{get{return !string.IsNullOrEmpty(SendError);}}
  public void RefreshDelivery(){Changed("Delivery");Changed("DeliveryHint");Changed("HasReceipt");}
 }
 public sealed class UserProfile {public string Id{get;set;}public string Name{get;set;}public string Avatar{get;set;}public UserProfile(){Id=Guid.NewGuid().ToString("N");Name=Environment.UserName;Avatar="";}}
 public sealed class PeerIdentity {public string Id{get;set;}public string Name{get;set;}public string Avatar{get;set;}public string Key{get;set;}public bool Hidden{get;set;}[ScriptIgnore]public bool Online{get;set;}[ScriptIgnore]public string Address{get;set;}[ScriptIgnore]public int Port{get;set;}}
 public sealed class OutgoingEvent {public string Id{get;set;}public string PeerId{get;set;}public string ChatId{get;set;}public string EntryId{get;set;}public string Kind{get;set;}public bool Flag{get;set;}public long Version{get;set;}public List<string> Seen{get;set;}[ScriptIgnore]public DateTime RetryAfter;[ScriptIgnore]public string Error;public OutgoingEvent(){Id=Guid.NewGuid().ToString("N");}}
 public sealed class MessageRecord {public string Author{get;set;}public string Hash{get;set;}public List<string> Delivered{get;set;}public List<string> Seen{get;set;}}
 public sealed class NetworkState {public List<PeerIdentity> Peers{get;set;}public List<OutgoingEvent> Outbox{get;set;}public List<string> Received{get;set;}public List<ChatIndex> Groups{get;set;}public Dictionary<string,MessageRecord> Records{get;set;}public NetworkState(){Peers=new List<PeerIdentity>();Outbox=new List<OutgoingEvent>();Received=new List<string>();Groups=new List<ChatIndex>();Records=new Dictionary<string,MessageRecord>();}}
 public sealed class WireFile {public string Name{get;set;}[ScriptIgnore]public byte[] Bytes{get;set;}public string Content{get{return Bytes==null?null:Convert.ToBase64String(Bytes);}set{Bytes=value==null?null:Convert.FromBase64String(value);}}}
 public sealed class WireEvent {public int Protocol{get;set;}public string Id{get;set;}public string Kind{get;set;}public PeerIdentity Sender{get;set;}public string ChatId{get;set;}public string GroupName{get;set;}public string Owner{get;set;}public List<PeerIdentity> Members{get;set;}public Entry Message{get;set;}public List<WireFile> Files{get;set;}public bool Flag{get;set;}public long Version{get;set;}public List<string> Seen{get;set;}}
 public sealed class WireReply {public int Protocol{get;set;}public string EventId{get;set;}public string ChatId{get;set;}public string EntryId{get;set;}public bool Ok{get;set;}public string Error{get;set;}public PeerIdentity Profile{get;set;}}
 public sealed class LocalIdentity:IDisposable {
  public X509Certificate2 Certificate{get;private set;}public string Fingerprint{get{return FingerprintOf(Certificate);}}
  public static string FingerprintOf(X509Certificate certificate){return certificate==null?null:FileArchive.Hash(certificate.GetRawCertData());}
  public LocalIdentity(string root){string path=Path.Combine(root,"identita.bin");if(File.Exists(path)){byte[] pfx=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);Certificate=new X509Certificate2(pfx,"",X509KeyStorageFlags.Exportable);Array.Clear(pfx,0,pfx.Length);}else {using(var rsa=RSA.Create()){rsa.KeySize=2048;var request=new CertificateRequest("CN=Nota local",rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));using(var created=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddYears(10))){byte[] pfx=created.Export(X509ContentType.Pfx,"");File.WriteAllBytes(path,ProtectedData.Protect(pfx,null,DataProtectionScope.CurrentUser));Certificate=new X509Certificate2(pfx,"",X509KeyStorageFlags.Exportable);Array.Clear(pfx,0,pfx.Length);}}}}
  public void Dispose(){if(Certificate!=null)Certificate.Dispose();}
 }
}
