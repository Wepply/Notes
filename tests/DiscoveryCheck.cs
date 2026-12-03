using System;using System.Linq;using System.Net;using System.Net.Sockets;using System.Text;using Nota;
class DiscoveryCheck {
 static int Main(){try{
  foreach(string id in new[]{"codex","claude","teams"}){var found=IntegrationDiscovery.Detect(id);Console.WriteLine(id+": "+(found.Found?found.Target:"non installata"));if(found.Found&&!IntegrationDiscovery.ValidTarget(found.Target))throw new Exception("Destinazione non valida");}
  // Loopback only: no LAN discovery packets or external app actions in this check.
  using(var receiver=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))using(var sender=new UdpClient()){receiver.Client.ReceiveTimeout=1000;var packet=NearbyDiscovery.Encode(Guid.NewGuid().ToString("N"),"Nota QA","hello");sender.Send(packet,packet.Length,(IPEndPoint)receiver.Client.LocalEndPoint);var remote=new IPEndPoint(IPAddress.Any,0);var received=NearbyDiscovery.Decode(receiver.Receive(ref remote));if(received==null||received.Name!="Nota QA"||!IPAddress.IsLoopback(remote.Address))throw new Exception("Scoperta locale non valida");Console.WriteLine("PASS protocollo discovery UDP su loopback, nessun pacchetto sulla LAN");}
  return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
