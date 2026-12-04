using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;

namespace Nota {
 public class NearbyBeacon {public string Protocol {get;set;}public string Id {get;set;}public string Name {get;set;}public string Kind {get;set;}public string Key{get;set;}public int Port{get;set;}}
 public class NearbyPeer {public string Id,Name,Address,Key;public int Port;public DateTime Seen;}
 public sealed class NearbyDiscovery:IDisposable {
  public const int Port=47832;static readonly IPAddress Group=IPAddress.Parse("239.255.78.79");
  readonly string id,name,key;readonly int servicePort;readonly object gate=new object();readonly Dictionary<string,NearbyPeer> peers=new Dictionary<string,NearbyPeer>();
  UdpClient socket;Timer timer;Thread receiver;volatile bool stopped;DateTime lastReply;
  public string Error {get;private set;}
  public NearbyDiscovery(string deviceId,string deviceName,string fingerprint=null,int port=0){id=deviceId;name=deviceName;key=fingerprint;servicePort=port;}
  public static byte[] Encode(string id,string name,string kind,string key=null,int port=0){return Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new NearbyBeacon{Protocol=key==null?"NOTA/1":"NOTA/2",Id=id,Name=name,Kind=kind,Key=key,Port=port}));}
  public static NearbyBeacon Decode(byte[] packet){if(packet==null||packet.Length>1024)return null;try{var value=new JavaScriptSerializer{MaxJsonLength=1024,RecursionLimit=4}.Deserialize<NearbyBeacon>(Encoding.UTF8.GetString(packet));Guid parsed;if(value==null||(value.Protocol!="NOTA/1"&&value.Protocol!="NOTA/2")||!Guid.TryParseExact(value.Id,"N",out parsed)||string.IsNullOrWhiteSpace(value.Name)||value.Name.Length>64||value.Name.Any(char.IsControl)||(value.Kind!="hello"&&value.Kind!="probe"))return null;if(value.Protocol=="NOTA/2"&&(value.Key==null||!System.Text.RegularExpressions.Regex.IsMatch(value.Key,"^[A-F0-9]{64}$")||value.Port<1||value.Port>65535))return null;return value;}catch{return null;}}
  static IEnumerable<UnicastIPAddressInformation> Addresses(){return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).SelectMany(n=>n.GetIPProperties().UnicastAddresses).Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork&&Private(a.Address));}
  static bool Private(IPAddress ip){var b=ip.GetAddressBytes();return b.Length==4&&(b[0]==10||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168)||(b[0]==169&&b[1]==254));}
  public static bool SameNetwork(IPAddress ip){if(!Private(ip))return false;var remote=ip.GetAddressBytes();return Addresses().Any(a=>{var local=a.Address.GetAddressBytes();var mask=a.IPv4Mask.GetAddressBytes();return Enumerable.Range(0,4).All(i=>(remote[i]&mask[i])==(local[i]&mask[i]));});}
  public bool Healthy{get{return !stopped&&socket!=null&&receiver!=null&&receiver.IsAlive;}}
  public void Start(){if(socket!=null)return;try{socket=new UdpClient(AddressFamily.InterNetwork);socket.ExclusiveAddressUse=false;socket.Client.SetSocketOption(SocketOptionLevel.Socket,SocketOptionName.ReuseAddress,true);socket.Client.Bind(new IPEndPoint(IPAddress.Any,Port));socket.MulticastLoopback=false;socket.Ttl=1;socket.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastTimeToLive,1);foreach(var address in Addresses())try{socket.JoinMulticastGroup(Group,address.Address);}catch(SocketException){}receiver=new Thread(Receive){IsBackground=true,Name="Nota nearby"};receiver.Start();timer=new Timer(o=>Announce("hello"),null,TimeSpan.FromSeconds(60),TimeSpan.FromSeconds(60));Probe();}catch(Exception e){Error=L.T("Discovery unavailable: ")+e.Message;Dispose();}}
  void Receive(){while(!stopped){try{var endpoint=new IPEndPoint(IPAddress.Any,0);var bytes=socket.Receive(ref endpoint);if(!SameNetwork(endpoint.Address))continue;var beacon=Decode(bytes);if(beacon==null||beacon.Id==id)continue;lock(gate){if(peers.Count>=100&&!peers.ContainsKey(beacon.Id))continue;peers[beacon.Id]=new NearbyPeer{Id=beacon.Id,Name=beacon.Name,Address=endpoint.Address.ToString(),Seen=DateTime.UtcNow,Key=beacon.Key,Port=beacon.Port};}if(beacon.Kind=="probe"&&DateTime.UtcNow-lastReply>TimeSpan.FromSeconds(2)){lastReply=DateTime.UtcNow;Announce("hello");}}catch(SocketException){if(!stopped)Thread.Sleep(250);}catch(ObjectDisposedException){return;}catch(Exception e){Error=e.Message;}}}
  void Announce(string kind){if(stopped||socket==null)return;try{var data=Encode(id,name,kind,key,servicePort);lock(socket){foreach(var address in Addresses()){socket.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastInterface,address.Address.GetAddressBytes());socket.Send(data,data.Length,new IPEndPoint(Group,Port));Error=null;}}}catch(Exception e){if(!stopped)Error=L.T("Network unavailable: ")+e.Message;}}
  public void Probe(){Announce("probe");}
  public List<NearbyPeer> Snapshot(){lock(gate){foreach(var key in peers.Where(p=>DateTime.UtcNow-p.Value.Seen>TimeSpan.FromSeconds(150)).Select(p=>p.Key).ToList())peers.Remove(key);return peers.Values.OrderBy(p=>p.Name).ToList();}}
  public void Dispose(){stopped=true;if(timer!=null)timer.Dispose();if(socket!=null)socket.Close();if(receiver!=null&&Thread.CurrentThread!=receiver)receiver.Join(500);}
 }
 public partial class MainWindow {
  NearbyDiscovery nearby;
  void StopNearby(){StopChatNetwork();if(nearby!=null){nearby.Dispose();nearby=null;}}
  void ApplyNearbyPreference(){StopNearby();if(store.Data.Preferences.NearbyEnabled&&handle!=IntPtr.Zero){try{StartChatNetwork();nearby=new NearbyDiscovery(store.Data.Profile.Id,store.Data.Profile.Name,networkIdentity.Fingerprint,chatTransport.Port);nearby.Start();}catch(Exception e){ShowShareStatus(L.T("Local chat unavailable: ")+e.Message);StopChatNetwork();}}}
  void BuildNearbySettings(Panel body){
   var panel=new StackPanel();var heading=SettingsText(L.T("Nearby devices"),14);heading.FontWeight=FontWeights.SemiBold;heading.Margin=new Thickness(0,14,0,10);body.Children.Add(heading);
   panel.Children.Add(SettingsToggle(L.T("Chat with people on the local network"),store.Data.Preferences.NearbyEnabled,v=>store.Data.Preferences.NearbyEnabled=v));var hint=SettingsText(L.T("Enabled after saving. Finds people with Nota open and creates chats. Messages travel encrypted directly between PCs; offline messages remain queued."),11,true);hint.Margin=new Thickness(0,8,0,12);panel.Children.Add(hint);
   panel.Children.Add(SettingsToggle(L.T("Show people only while online"),store.Data.Preferences.OnlyOnlineChats,v=>{store.Data.Preferences.OnlyOnlineChats=v;RefreshChatList();}));
   var devices=new StackPanel{Margin=new Thickness(0,10,0,0)};panel.Children.Add(devices);Action refresh=delegate{devices.Children.Clear();if(nearby==null){devices.Children.Add(SettingsText(L.T("Discovery is off."),11,true));return;}if(nearby.Error!=null)devices.Children.Add(SettingsText(nearby.Error,11,true));var list=nearby.Snapshot();if(list.Count==0)devices.Children.Add(SettingsText(L.T("No devices found. Check your local network and firewall permissions."),11,true));foreach(var peer in list)devices.Children.Add(SettingsText(peer.Name+" · "+peer.Address,12));};
   var scan=new Button{Content=L.T("Discover now"),FontSize=12,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,0),IsEnabled=nearby!=null};scan.Click+=delegate{nearby.Probe();refresh();};panel.Children.Add(scan);refresh();var ticker=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};ticker.Tick+=delegate{refresh();};panel.Loaded+=delegate{ticker.Start();};panel.Unloaded+=delegate{ticker.Stop();};body.Children.Add(SettingsCard(panel));
  }
 }
}
