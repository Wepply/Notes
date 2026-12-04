using System;using System.Linq;using System.Net.NetworkInformation;using System.Windows.Threading;using Microsoft.Win32;
namespace Nota {
 public partial class MainWindow {
  DispatcherTimer networkHealthTimer;bool networkRestartRequested;
  void InitializeNetworkRecovery(){
   NetworkChange.NetworkAddressChanged+=NetworkAddressChanged;SystemEvents.PowerModeChanged+=NetworkPowerChanged;
   networkHealthTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(10)};networkHealthTimer.Tick+=delegate{RecoverNetwork();};networkHealthTimer.Start();
  }
  void NetworkAddressChanged(object sender,EventArgs e){if(!Dispatcher.HasShutdownStarted)Dispatcher.BeginInvoke(new Action(()=>networkRestartRequested=true));}
  void NetworkPowerChanged(object sender,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Resume)NetworkAddressChanged(sender,EventArgs.Empty);}
  void RecoverNetwork(){if(quitting||!store.Data.Preferences.NearbyEnabled)return;if(networkRestartRequested||nearby==null||!nearby.Healthy||chatTransport==null||!chatTransport.Healthy){networkRestartRequested=false;ApplyNearbyPreference();foreach(var pending in store.Data.Network.Outbox)pending.RetryAfter=DateTime.MinValue;}else if(nearby!=null)nearby.Probe();}
  void StopNetworkRecovery(){if(networkHealthTimer!=null)networkHealthTimer.Stop();NetworkChange.NetworkAddressChanged-=NetworkAddressChanged;SystemEvents.PowerModeChanged-=NetworkPowerChanged;}
 }
}
