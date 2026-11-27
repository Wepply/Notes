using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using Forms=System.Windows.Forms;

namespace Nota {
 public static class CodexSharing {
  public static Task SendAsync(ShareContent content) {
   var result=new TaskCompletionSource<bool>();var thread=new Thread(delegate(){try{Send(content);result.SetResult(true);}catch(Exception e){result.SetException(e);}}){IsBackground=true,Name="Nota share"};thread.SetApartmentState(ApartmentState.STA);thread.Start();return result.Task;
  }
  static void Send(ShareContent content) {
   IntPtr window=FindWindow();bool launched=false;
   if(window==IntPtr.Zero){Process.Start("codex://threads/new");launched=true;}
   for(int i=0;i<80&&window==IntPtr.Zero;i++){Thread.Sleep(100);window=FindWindow();}
   if(window==IntPtr.Zero)throw new IOException("Non trovo Codex. Aprilo e riprova.");
   if(IsIconic(window))ShowWindowAsync(window,9);SetForegroundWindow(window);
   var root=AutomationElement.FromHandle(window);AutomationElement composer=WaitComposer(root,80);
   if(composer==null&&!launched) {
    if(Buttons(root).Any(b=>new[]{"Azioni della chat","Chat actions"}.Contains(b.Current.Name)))throw new IOException("Mostra la chat e il campo messaggio in Codex, poi riprova.");
    Process.Start("codex://threads/new");composer=WaitComposer(root,80);
   }
   if(composer==null)throw new IOException("Il campo messaggio di Codex non è disponibile. Apri una chat e riprova.");
   string previous=Read(composer).Trim();string name=composer.Current.Name;
   if(previous.Length>0&&!IsPlaceholder(previous,name))throw new IOException("C'è già una bozza in Codex. Inviala o svuotala prima di condividere da Nota.");
   var scope=ComposerScope(composer);
   if(Buttons(scope).Any(b=>b.Current.Name.StartsWith("Rimuovi allegato",StringComparison.OrdinalIgnoreCase)||b.Current.Name.StartsWith("Remove attachment",StringComparison.OrdinalIgnoreCase)))throw new IOException("La bozza di Codex contiene allegati. Completa la bozza prima di condividere.");
   object pattern;if(!composer.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))throw new IOException("Codex non permette di inserire il messaggio tramite accessibilità.");
   string text=string.IsNullOrWhiteSpace(content.Text)?"Immagini condivise da Nota.":content.Text;
   ((ValuePattern)pattern).SetValue(text);
   if(content.Files.Count>0)PasteFiles(window,composer,content.Files);
   for(int i=0;i<120;i++) {
    Thread.Sleep(100);
    if(Normalize(Read(composer))!=Normalize(text))throw new IOException("La bozza di Codex è cambiata: invio annullato per non inviare altro testo.");
    var buttons=Buttons(scope);
    bool attached=content.Files.All(file=>buttons.Any(b=>b.Current.Name.IndexOf(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase)>=0));
    if(!attached)continue;
    var send=buttons.FirstOrDefault(b=>b.Current.IsEnabled&&new[]{"Invia","Invia messaggio","Invia ora","Invia subito","Send","Send message","Send now","Accoda messaggio","Queue message"}.Contains(b.Current.Name));
    if(send==null)continue;
    if(!send.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))continue;
    ((InvokePattern)pattern).Invoke();
    for(int j=0;j<40;j++){Thread.Sleep(100);string current=Read(composer).Trim();if(current.Length==0||IsPlaceholder(current,name))return;}
    throw new IOException("Ho premuto Invio, ma non riesco a confermare l'esito. Controlla Codex prima di riprovare.");
   }
   throw new IOException("Il contenuto è pronto in Codex, ma l'invio automatico non è disponibile in questo momento. Controlla la bozza in Codex.");
  }
  static bool IsPlaceholder(string value,string name){return value==name&&new[]{"Lavora con Codex","Ask Codex","Work with Codex","Chiedi qualsiasi cosa","Ask anything","Scrivi un messaggio","Message Codex"}.Contains(name);}
  static string Normalize(string value){return System.Text.RegularExpressions.Regex.Replace(value??"",@"\s+"," ").Trim();}
  static string Read(AutomationElement element){object p;if(element.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value??"";if(element.TryGetCurrentPattern(TextPattern.Pattern,out p))return ((TextPattern)p).DocumentRange.GetText(-1);throw new IOException("Non posso verificare la bozza di Codex.");}
  static AutomationElement WaitComposer(AutomationElement root,int attempts){for(int i=0;i<attempts;i++){var edits=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)).Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen&&e.Current.IsEnabled).ToList();var named=edits.Where(e=>IsPlaceholder(e.Current.Name,e.Current.Name)).ToList();if(named.Count==1)return named[0];if(edits.Count==1)return edits[0];Thread.Sleep(100);}return null;}
  static AutomationElement ComposerScope(AutomationElement composer){var scope=composer;for(int i=0;i<3;i++){var parent=TreeWalker.ControlViewWalker.GetParent(scope);if(parent==null)break;scope=parent;if(Buttons(scope).Any(b=>new[]{"Aggiungi file e altro","Add files and more"}.Contains(b.Current.Name)))return scope;}throw new IOException("Non posso individuare con certezza i comandi della chat Codex.");}
  static List<AutomationElement> Buttons(AutomationElement scope){return scope.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)).Cast<AutomationElement>().Where(b=>!b.Current.IsOffscreen).ToList();}
  static void PasteFiles(IntPtr window,AutomationElement composer,List<string> files) {
   var previous=Forms.Clipboard.GetDataObject();var paths=new System.Collections.Specialized.StringCollection();paths.AddRange(files.ToArray());Forms.Clipboard.SetFileDropList(paths);uint sequence=GetClipboardSequenceNumber();
   try{SetForegroundWindow(window);composer.SetFocus();Thread.Sleep(100);if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException("Il focus è cambiato. Torna su Codex e riprova.");Forms.SendKeys.SendWait("^v");Thread.Sleep(350);}
   finally{if(GetClipboardSequenceNumber()==sequence&&previous!=null)try{Forms.Clipboard.SetDataObject(previous,true);}catch{}}
  }
  static IntPtr FindWindow(){IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr l){if(!IsWindowVisible(h))return true;uint pid;GetWindowThreadProcessId(h,out pid);try{using(var p=Process.GetProcessById((int)pid))if(p.ProcessName=="ChatGPT"||p.ProcessName=="Codex"){found=h;return false;}}catch{}return true;},IntPtr.Zero);return found;}
  delegate bool EnumProc(IntPtr h,IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int command);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 }
}
