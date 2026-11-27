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
 public static class TeamsSharing {
  public static Task PrepareAsync(ShareContent content) {
   var result=new TaskCompletionSource<bool>();var worker=new Thread(delegate(){try{Prepare(content);result.SetResult(true);}catch(Exception e){result.SetException(e);}}){IsBackground=true,Name="Nota Teams"};worker.SetApartmentState(ApartmentState.STA);worker.Start();return result.Task;
  }
  static void Prepare(ShareContent content) {
   IntPtr window=FindWindow();if(window==IntPtr.Zero){Process.Start("msteams:");for(int i=0;i<80&&window==IntPtr.Zero;i++){Thread.Sleep(100);window=FindWindow();}}
   if(window==IntPtr.Zero)throw new IOException("Apri Teams sulla chat in cui vuoi condividere e riprova.");
   if(IsIconic(window))ShowWindowAsync(window,9);SetForegroundWindow(window);
   var root=AutomationElement.FromHandle(window);AutomationElement composer=null;
   for(int i=0;i<60&&composer==null;i++){composer=FindComposer(root);if(composer==null)Thread.Sleep(100);}
   if(composer==null)throw new IOException("Apri una chat in Teams e lascia visibile il campo messaggio, poi riprova.");
   if(!Empty(Read(composer),composer.Current.Name))throw new IOException("C'è già una bozza in Teams. Inviala o svuotala prima di condividere: non l'ho modificata.");
   var scope=ComposerScope(composer,root);
   var initial=Elements(scope);
   if(initial.Any(e=>Removal(e.Current.Name)))throw new IOException("La bozza di Teams contiene già allegati. Completa la bozza prima di condividere.");
   string text=content.Text??"";
   if(!string.IsNullOrWhiteSpace(text)) {
    Paste(window,composer,"",delegate{var data=new Forms.DataObject();data.SetText(text,Forms.TextDataFormat.UnicodeText);return data;});
    WaitText(composer,text);
   }
   if(content.Files.Count>0) {
    int beforeImages=initial.Count(e=>e.Current.ControlType==ControlType.Image);
    Paste(window,composer,text,delegate{var data=new Forms.DataObject();var files=new System.Collections.Specialized.StringCollection();files.AddRange(content.Files.ToArray());data.SetFileDropList(files);return data;});
    bool textRestored=false,attachments=false;
    for(int i=0;i<100;i++) {
     Thread.Sleep(100);string actual=Read(composer);
     if(!string.IsNullOrWhiteSpace(text)&&Normalize(actual)!=Normalize(text)) {
      if(Empty(actual,composer.Current.Name)&&!textRestored){Paste(window,composer,"",delegate{var data=new Forms.DataObject();data.SetText(text,Forms.TextDataFormat.UnicodeText);return data;});textRestored=true;}
      else throw new IOException("La bozza in Teams è cambiata. Ho fermato la preparazione: controllala prima di inviare.");
     }
     var visible=Elements(scope);
     attachments=content.Files.All(file=>visible.Count(e=>NamesFile(e,file))>initial.Count(e=>NamesFile(e,file)))||visible.Count(e=>e.Current.ControlType==ControlType.Image)>=beforeImages+content.Files.Count||visible.Count(e=>Removal(e.Current.Name))>=content.Files.Count;
     if(attachments&&i>=5)break;
    }
    if(!string.IsNullOrWhiteSpace(text))WaitText(composer,text);
    if(!attachments)throw new IOException("Il testo è pronto nella chat Teams aperta, ma non posso confermare gli allegati. Controlla la bozza prima di inviarla.");
   }
   // Teams remains a draft: the user checks the recipient and presses Send.
  }
  static bool IsSend(string name){return new[]{"Invia","Send","Invia messaggio","Send message"}.Any(prefix=>NameMatches(name,prefix));}
  static bool NamesFile(AutomationElement element,string file){return element.Current.Name.IndexOf(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase)>=0;}
  static bool Removal(string name){return new[]{"Remove attachment","Remove image","Remove file","Rimuovi allegato","Rimuovi immagine","Rimuovi file"}.Any(prefix=>name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase));}
  static bool Empty(string text,string name){return Normalize(text).Length==0||text.Trim()==name;}
  static string Normalize(string text){return System.Text.RegularExpressions.Regex.Replace((text??"").Replace("\uFFFC","").Replace("\u200B",""),@"\s+"," ").Trim();}
  static List<AutomationElement> Elements(AutomationElement root){return root.FindAll(TreeScope.Descendants,Condition.TrueCondition).Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen).ToList();}
  static bool NameMatches(string value,string prefix){if(value==null||!value.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return false;return value.Length==prefix.Length||char.IsWhiteSpace(value[prefix.Length])||".,(:".IndexOf(value[prefix.Length])>=0;}
  static AutomationElement FindComposer(AutomationElement root) {
   var names=new[]{"Type a message","Type a new message","Digita un messaggio","Digita un nuovo messaggio","Scrivi un messaggio","Scrivi un nuovo messaggio"};
   var type=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
   var edits=root.FindAll(TreeScope.Descendants,type).Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen&&e.Current.IsEnabled&&e.Current.IsKeyboardFocusable&&names.Any(name=>NameMatches(e.Current.Name,name))).ToList();return edits.Count==1?edits[0]:null;
  }
  static AutomationElement ComposerScope(AutomationElement composer,AutomationElement root){var scope=composer;for(int i=0;i<8;i++){var parent=TreeWalker.ControlViewWalker.GetParent(scope);if(parent==null||Automation.Compare(parent,root))break;scope=parent;if(Elements(scope).Any(e=>e.Current.ControlType==ControlType.Button&&IsSend(e.Current.Name)))return scope;}throw new IOException("Non riesco a individuare i comandi della bozza Teams. Apri la chat con il campo messaggio visibile e riprova.");}
  static string Read(AutomationElement composer){object p;if(composer.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value??"";if(composer.TryGetCurrentPattern(TextPattern.Pattern,out p))return ((TextPattern)p).DocumentRange.GetText(-1);throw new IOException("Teams non espone il testo della bozza: non posso completarla in modo affidabile.");}
  static void WaitText(AutomationElement composer,string text){for(int i=0;i<30;i++){if(Normalize(Read(composer))==Normalize(text))return;Thread.Sleep(100);}throw new IOException("Non riesco a confermare il testo nella bozza Teams. Controllala prima di inviare.");}
  static void Paste(IntPtr window,AutomationElement composer,string expected,Func<Forms.DataObject> create) {
   var previous=Forms.Clipboard.GetDataObject();var snapshot=new Forms.DataObject();
   if(previous!=null)foreach(var format in previous.GetFormats(false))try{snapshot.SetData(format,false,previous.GetData(format,false));}catch{}
   SetForegroundWindow(window);composer.SetFocus();Thread.Sleep(100);
   if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException("Il focus è cambiato: torna su Teams e riprova.");
   string actual=Read(composer);if(expected.Length==0?!Empty(actual,composer.Current.Name):Normalize(actual)!=Normalize(expected))throw new IOException("La bozza Teams è cambiata: ho fermato la condivisione per conservarla.");
   Forms.Clipboard.SetDataObject(create(),true);uint sequence=GetClipboardSequenceNumber();
   try {Forms.SendKeys.SendWait("^{END}");if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException("Il focus è cambiato: condivisione interrotta.");Forms.SendKeys.SendWait("^v");Thread.Sleep(500);}
   finally {if(GetClipboardSequenceNumber()==sequence)try{if(previous!=null)Forms.Clipboard.SetDataObject(snapshot,true);else Forms.Clipboard.Clear();}catch{}}
  }
  static IntPtr FindWindow(){IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr l){if(!IsWindowVisible(h)||(GetWindowLong(h,-20)&0x80)!=0)return true;Rect bounds;if(!IsIconic(h)&&(!GetWindowRect(h,out bounds)||bounds.Right-bounds.Left<320||bounds.Bottom-bounds.Top<200))return true;uint pid;GetWindowThreadProcessId(h,out pid);try{using(var p=Process.GetProcessById((int)pid))if(p.ProcessName.Equals("ms-teams",StringComparison.OrdinalIgnoreCase)||p.ProcessName.Equals("Teams",StringComparison.OrdinalIgnoreCase)){found=h;return false;}}catch{}return true;},IntPtr.Zero);return found;}
  [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
  delegate bool EnumProc(IntPtr h,IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int command);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
 }
}
