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
  public static Task SendAsync(ShareContent content,string target=null,CancellationToken cancel=default(CancellationToken)){return new AssistantSession("codex",target).SendAsync(content,cancel);}
 }
 public sealed class AssistantSession {
  readonly string id,target,title;
  public AssistantSession(string app,string launchTarget){id=app;target=launchTarget;title=IntegrationDiscovery.Name(app);}

  public Task SendAsync(ShareContent content,CancellationToken cancel=default(CancellationToken)) {return ShareAutomation.Run(()=>Send(content),cancel);}
  void Send(ShareContent content) {
   IntPtr window=FindWindow();bool launched=false;
   if(window==IntPtr.Zero){IntegrationDiscovery.Launch(id,target);launched=true;}
   for(int i=0;i<40&&window==IntPtr.Zero;i++){ShareAutomation.Check();Thread.Sleep(100);window=FindWindow();}
   if(window==IntPtr.Zero)throw new IOException(L.T("Could not find ")+title+L.T(". Open it and try again."));
   if(IsIconic(window))ShowWindowAsync(window,9);
   var root=AutomationElement.FromHandle(window);AutomationElement composer=WaitComposer(root,25);
   if(composer==null&&!launched) {
    if(Buttons(root).Any(b=>new[]{"Azioni della chat","Chat actions"}.Contains(b.Current.Name)))throw new IOException(L.T("Show the chat and message field in ")+title+L.T(", then try again."));
    ShareAutomation.Check();if(id=="codex")Process.Start("codex://threads/new");else {var create=Buttons(root).FirstOrDefault(b=>new[]{"New chat","Nuova chat","Start new chat"}.Contains(b.Current.Name));object command;if(create!=null&&create.TryGetCurrentPattern(InvokePattern.Pattern,out command))((InvokePattern)command).Invoke();}composer=WaitComposer(root,25);
   }
   if(composer==null)throw new IOException(L.T("The message field in ")+title+L.T(" is unavailable. Open a chat and try again."));
   string previous=Read(composer).Trim();string name=composer.Current.Name;
   if(previous.Length>0&&!IsPlaceholder(previous,name))throw new IOException(L.T("There is already a draft in ")+title+L.T(". Send or clear it before sharing from Nota."));
   var scope=ComposerScope(composer);
   if(Buttons(scope).Any(b=>b.Current.Name.StartsWith("Rimuovi allegato",StringComparison.OrdinalIgnoreCase)||b.Current.Name.StartsWith("Remove attachment",StringComparison.OrdinalIgnoreCase)))throw new IOException(L.T("The draft in ")+title+L.T(" contains attachments. Finish that draft before sharing."));
   object pattern;
   string text=string.IsNullOrWhiteSpace(content.Text)?L.T("Images shared from Nota."):content.Text;
   ShareAutomation.Check();if(composer.TryGetCurrentPattern(ValuePattern.Pattern,out pattern)&&!((ValuePattern)pattern).Current.IsReadOnly)((ValuePattern)pattern).SetValue(text);else PasteText(window,composer,text);
   if(content.Files.Count>0)PasteFiles(window,composer,content.Files);
   for(int i=0;i<60;i++) {
    ShareAutomation.Check();Thread.Sleep(100);
    if(Normalize(Read(composer))!=Normalize(text))throw new IOException(L.T("The draft in ")+title+L.T(" changed. Sending was cancelled to preserve it."));
    var buttons=Buttons(scope);
    bool attached=content.Files.All(file=>buttons.Any(b=>b.Current.Name.IndexOf(Path.GetFileName(file),StringComparison.OrdinalIgnoreCase)>=0));
    if(!attached)continue;
    var send=buttons.FirstOrDefault(b=>b.Current.IsEnabled&&ShareAutomation.IsSend(b));
    if(send==null)continue;
    if(!send.TryGetCurrentPattern(InvokePattern.Pattern,out pattern))continue;
    // Invoke at most once. The editor may be replaced as soon as the send starts.
    ShareAutomation.Check();((InvokePattern)pattern).Invoke();
    ShareConfirmation.Observe(delegate {var fresh=WaitComposer(root,1);if(fresh==null)return null;string current=Read(fresh).Trim();return IsPlaceholder(current,fresh.Current.Name)?"":current;},()=>Thread.Sleep(100),40);
    return;
   }
   throw new IOException(L.T("The content is ready in ")+title+L.T(", but automatic sending is unavailable. Check the draft."));
  }
  bool IsPlaceholder(string value,string name){return value==name&&new[]{"Lavora con Codex","Ask Codex","Work with Codex","Chiedi qualsiasi cosa","Ask anything","Scrivi un messaggio","Message Codex","Reply to Claude…","Reply to Claude...","How can I help you today?","Come posso aiutarti oggi?","Rispondi a Claude…","Message Claude"}.Contains(name);}
  string Normalize(string value){return System.Text.RegularExpressions.Regex.Replace(value??"",@"\s+"," ").Trim();}
  string Read(AutomationElement element){object p;if(element.TryGetCurrentPattern(ValuePattern.Pattern,out p))return ((ValuePattern)p).Current.Value??"";if(element.TryGetCurrentPattern(TextPattern.Pattern,out p))return ((TextPattern)p).DocumentRange.GetText(-1);throw new IOException(L.T("Cannot verify the draft in ")+title+L.T(" before sending."));}
  AutomationElement WaitComposer(AutomationElement root,int attempts){for(int i=0;i<attempts;i++){ShareAutomation.Check();var composer=ShareAutomation.Composer(root);if(composer!=null)return composer;Thread.Sleep(100);}return null;}
  AutomationElement ComposerScope(AutomationElement composer){var scope=ShareAutomation.FindScope(composer);if(scope==null)throw new IOException(L.T("I could not identify the send controls. Open the destination chat and try again."));return scope;}
  List<AutomationElement> Buttons(AutomationElement scope){return ShareAutomation.Buttons(scope);}
  void PasteText(IntPtr window,AutomationElement composer,string text){
   ShareAutomation.Check();SetForegroundWindow(window);composer.SetFocus();Thread.Sleep(80);
   string current=Read(composer).Trim();if(current.Length>0&&!IsPlaceholder(current,composer.Current.Name))throw new IOException(L.T("There is already a draft in ")+title+L.T(". Send or clear it before sharing from Nota."));
   if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException(L.T("Focus changed: sharing stopped."));
   var previous=Forms.Clipboard.GetDataObject();var snapshot=new Forms.DataObject();if(previous!=null)foreach(var format in previous.GetFormats(false))try{snapshot.SetData(format,false,previous.GetData(format,false));}catch{}
   ShareAutomation.Check();Forms.Clipboard.SetText(text,Forms.TextDataFormat.UnicodeText);uint sequence=GetClipboardSequenceNumber();
   try{ShareAutomation.Check();Forms.SendKeys.SendWait("^v");Thread.Sleep(200);}
   finally{if(GetClipboardSequenceNumber()==sequence)try{if(previous==null)Forms.Clipboard.Clear();else Forms.Clipboard.SetDataObject(snapshot,true);}catch{}}
  }
  void PasteFiles(IntPtr window,AutomationElement composer,List<string> files) {
   ShareAutomation.Check();var previous=Forms.Clipboard.GetDataObject();var paths=new System.Collections.Specialized.StringCollection();paths.AddRange(files.ToArray());Forms.Clipboard.SetFileDropList(paths);uint sequence=GetClipboardSequenceNumber();
   try{SetForegroundWindow(window);composer.SetFocus();Thread.Sleep(100);if(GetForegroundWindow()!=window||!Automation.Compare(AutomationElement.FocusedElement,composer))throw new IOException(L.T("Focus changed. Return to ")+title+L.T(" and try again."));ShareAutomation.Check();Forms.SendKeys.SendWait("^v");Thread.Sleep(350);}
   finally{if(GetClipboardSequenceNumber()==sequence&&previous!=null)try{Forms.Clipboard.SetDataObject(previous,true);}catch{}}
  }
  IntPtr FindWindow(){IntPtr found=IntPtr.Zero;EnumWindows(delegate(IntPtr h,IntPtr l){if(!IsWindowVisible(h)||(GetWindowLong(h,-20)&0x80)!=0)return true;Rect bounds;if(!IsIconic(h)&&(!GetWindowRect(h,out bounds)||bounds.Right-bounds.Left<320||bounds.Bottom-bounds.Top<200))return true;uint pid;GetWindowThreadProcessId(h,out pid);try{using(var p=Process.GetProcessById((int)pid))if(id=="claude"?p.ProcessName.Equals("Claude",StringComparison.OrdinalIgnoreCase):(p.ProcessName.Equals("Codex",StringComparison.OrdinalIgnoreCase)||(p.ProcessName=="ChatGPT"&&p.MainModule.FileName.IndexOf("Codex",StringComparison.OrdinalIgnoreCase)>=0))){found=h;return false;}}catch{}return true;},IntPtr.Zero);return found;}
  [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
  [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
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
