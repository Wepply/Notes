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
  public static Task SendAsync(ShareContent content,string target=null){return new AssistantSession("codex",target).SendAsync(content);}
 }
 public sealed class AssistantSession {
  readonly string id,target,title;
  public AssistantSession(string app,string launchTarget){id=app;target=launchTarget;title=IntegrationDiscovery.Name(app);}

  public Task SendAsync(ShareContent content) {
   var result=new TaskCompletionSource<bool>();var thread=new Thread(delegate(){try{Send(content);result.SetResult(true);}catch(Exception e){result.SetException(e);}}){IsBackground=true,Name="Nota share"};thread.SetApartmentState(ApartmentState.STA);thread.Start();return result.Task;
  }
  void Send(ShareContent content) {
   IntPtr window=FindWindow();bool launched=false;
   if(window==IntPtr.Zero){IntegrationDiscovery.Launch(id,target);launched=true;}
   for(int i=0;i<80&&window==IntPtr.Zero;i++){Thread.Sleep(100);window=FindWindow();}
   if(window==IntPtr.Zero)throw new IOException("Non trovo "+title+". Aprilo e riprova.");
   if(IsIconic(window))ShowWindowAsync(window,9);SetForegroundWindow(window);
   var root=AutomationElement.FromHandle(window);AutomationElement composer=WaitComposer(root,80);
   if(composer==null&&!launched) {
    if(Buttons(root).Any(b=>new[]{"Azioni della chat","Chat actions"}.Contains(b.Current.Name)))throw new IOException("Mostra la chat e il campo messaggio in "+title+", poi riprova.");
    if(id=="codex")Process.Start("codex://threads/new");else {var create=Buttons(root).FirstOrDefault(b=>new[]{"New chat","Nuova chat","Start new chat"}.Contains(b.Current.Name));object command;if(create!=null&&create.TryGetCurrentPattern(InvokePattern.Pattern,out command))((InvokePattern)command).Invoke();}composer=WaitComposer(root,80);
   }
   if(composer==null)throw new IOException("Il campo messaggio di "+title+" non è disponibile. Apri una chat e riprova.");
   string previous=Read(composer).Trim();string name=composer.Current.Name;
   if(previous.Length>0&&!IsPlaceholder(previous,name))throw new IOException("C'è già una bozza in "+title+". Inviala o svuotala prima di condividere da Nota.");
   var scope=ComposerScope(composer);
   if(Buttons(scope).Any(b=>b.Current.Name.StartsWith("Rimuovi allegato",StringComparison.OrdinalIgnoreCase)||b.Current.Name.StartsWith("Remove attachment",StringComparison.OrdinalIgnoreCase)))throw new IOException("La bozza di "+title+" contiene allegati. Completa la bozza prima di condividere.");
   object pattern;if(!composer.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))throw new IOException(title+" non permette di inserire il messaggio tramite accessibilità.");
   string text=string.IsNullOrWhiteSpace(content.Text)?"Immagini condivise da Nota.":content.Text;
   ((ValuePattern)pattern).SetValue(text);
   if(content.Files.Count>0)PasteFiles(window,composer,content.Files);
   for(int i=0;i<120;i++) {
    Thread.Sleep(100);
    if(Normalize(Read(composer))!=Normalize(text))throw new IOException("La bozza di "+title+" è cambiata: invio annullato per non inviare altro testo.");
    var buttons=Buttons(scope);
    bool attached=content.Files.All(file=>buttons.Any(b=>b.Current.Name.IndexOf(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase)>=0));
    if(!attached)continue;
    var send=buttons.FirstOrDefault(b=>b.Current.IsEnabled&&new[]{"Invia","Invia messaggio","Invia ora","Invia subito","Send","Send message","Send now","Accoda messaggio","Queue message","Send Message","Invia messaggio a Claude"}.Contains(b.Current.Name));
    if(send==null)continue;
    if(!send.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))continue;
    // Invoke at most once. The editor may be replaced as soon as the send starts.
    ((InvokePattern)pattern).Invoke();
    ShareConfirmation.Observe(delegate {var fresh=WaitComposer(root,1);if(fresh==null)return null;string current=Read(fresh).Trim();return IsPlaceholder(current,fresh.Current.Name)?"":current;},()=>Thread.Sleep(100),40);
    return;
   }
   throw new IOException("Il contenuto è pronto in "+title+", ma l’invio automatico non è disponibile. Controlla la bozza.");
  }
  bool IsPlaceholder(string value,string name){return value==name&&new[]{"Lavora con Codex","Ask Codex","Work with Codex","Chiedi qualsiasi cosa","Ask anything","Scrivi un messaggio","Message Codex","Reply to Claude…","Reply to Claude...","How can I help you today?","Come posso aiutarti oggi?","Rispondi a Claude…","Message Claude"}.Contains(name);}
  string Normalize(string value){return System.Text.RegularExpressions.Regex.Replace(value??"",@"\s+"," ").Trim();}
  string Read(AutomationElement element){object p;if(element.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value??"";if(element.TryGetCurrentPattern(TextPattern.Pattern,out p))return ((TextPattern)p).DocumentRange.GetText(-1);throw new IOException("Non posso verificare la bozza di "+title+" prima dell’invio.");}
  AutomationElement WaitComposer(AutomationElement root,int attempts){for(int i=0;i<attempts;i++){var edits=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)).Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen&&e.Current.IsEnabled).ToList();var named=edits.Where(e=>IsPlaceholder(e.Current.Name,e.Current.Name)).ToList();if(named.Count==1)return named[0];if(edits.Count==1)return edits[0];Thread.Sleep(100);}return null;}
  AutomationElement ComposerScope(AutomationElement composer){var scope=composer;for(int i=0;i<5;i++){var parent=TreeWalker.ControlViewWalker.GetParent(scope);if(parent==null)break;scope=parent;if(Buttons(scope).Any(b=>new[]{"Aggiungi file e altro","Add files and more","Add attachments","Aggiungi allegati","Upload files"}.Contains(b.Current.Name)))return scope;if(id=="claude"&&Buttons(scope).Any(b=>new[]{"Send message","Send Message","Invia","Invia messaggio"}.Contains(b.Current.Name)))return scope;}throw new IOException("Non posso individuare con certezza i comandi della chat "+title+".");}
  List<AutomationElement> Buttons(AutomationElement scope){return scope.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)).Cast<AutomationElement>().Where(b=>!b.Current.IsOffscreen).ToList();}
  void PasteFiles(IntPtr window,AutomationElement composer,List<string> files) {
   var previous=Forms.Clipboard.GetDataObject();var paths=new System.Collections.Specialized.StringCollection();paths.AddRange(files.ToArray());Forms.Clipboard.SetFileDropList(paths);uint sequence=GetClipboardSequenceNumber();
   try{SetForegroundWindow(window);composer.SetFocus();Thread.Sleep(100);if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException("Il focus è cambiato. Torna su "+title+" e riprova.");Forms.SendKeys.SendWait("^v");Thread.Sleep(350);}
   finally{if(GetClipboardSequenceNumber()==sequence&&previous!=null)try{Forms.Clipboard.SetDataObject(previous,true);}catch{}}
  }
  IntPtr FindWindow(){IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr l){if(!IsWindowVisible(h))return true;uint pid;GetWindowThreadProcessId(h,out pid);try{using(var p=Process.GetProcessById((int)pid))if(id=="claude"?p.ProcessName.Equals("Claude",StringComparison.OrdinalIgnoreCase):(p.ProcessName.Equals("Codex",StringComparison.OrdinalIgnoreCase)||(p.ProcessName=="ChatGPT"&&p.MainModule.FileName.IndexOf("Codex",StringComparison.OrdinalIgnoreCase)>=0))){found=h;return false;}}catch{}return true;},IntPtr.Zero);return found;}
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
