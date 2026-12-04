using System;using System.Collections.Generic;using System.Linq;using System.Threading;using System.Threading.Tasks;using System.Windows.Automation;
namespace Nota {
 public static class ShareAutomation {
  static int running;[ThreadStatic]static CancellationToken token;
  public static void Check(){token.ThrowIfCancellationRequested();}
  public static Task Run(Action action,CancellationToken cancel){
   if(Interlocked.CompareExchange(ref running,1,0)!=0)throw new InvalidOperationException(L.T("The previous share is still stopping. Please try again in a moment."));
   var result=new TaskCompletionSource<bool>();var thread=new Thread(delegate(){token=cancel;try{Check();action();result.TrySetResult(true);}catch(OperationCanceledException){result.TrySetCanceled();}catch(Exception e){result.TrySetException(e);}finally{Interlocked.Exchange(ref running,0);}}){IsBackground=true,Name="Nota sharing"};thread.SetApartmentState(ApartmentState.STA);thread.Start();return result.Task;
  }
  public static bool Matches(string name,string prefix){if(string.IsNullOrEmpty(name)||!name.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return false;return name.Length==prefix.Length||char.IsWhiteSpace(name[prefix.Length])||"([·:.,…".Contains(name[prefix.Length]);}
  public static bool SendName(string name){return new[]{"Send","Send message","Send now","Invia","Invia messaggio","Invia ora","Invia subito","Queue message","Accoda messaggio","Submit prompt"}.Any(p=>{if(!Matches(name,p))return false;string suffix=name.Substring(p.Length).TrimStart();return suffix.Length==0||new[]{"(","[","·","↵","Enter","Invio","Ctrl","⌘"}.Any(mark=>suffix.StartsWith(mark,StringComparison.OrdinalIgnoreCase));});}
  public static int ComposerScore(string name,string id){string text=((name??"")+" "+(id??"")).ToLowerInvariant();if(new[]{"search","cerca","filter","filtra","rename","rinomina"}.Any(text.Contains))return -1;if(new[]{"message-input","prompt-textarea","chat-input","composer","chatinput","chatmessage"}.Any(text.Contains))return 100;if(new[]{"message","messaggio","reply","rispondi","ask codex","work with codex","lavora con codex","ask anything","chiedi qualsiasi","how can i help","come posso aiutarti"}.Any(text.Contains))return 90;return 0;}
  public static AutomationElement Composer(AutomationElement root){
   Check();var condition=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
   var edits=root.FindAll(TreeScope.Descendants,condition).Cast<AutomationElement>().Where(e=>!e.Current.IsOffscreen&&e.Current.IsEnabled&&e.Current.IsKeyboardFocusable).ToList();
   var ranked=edits.Select(e=>new{Element=e,Score=ComposerScore(e.Current.Name,e.Current.AutomationId)}).Where(e=>e.Score>0).OrderByDescending(e=>e.Score).ToList();if(ranked.Count==1||ranked.Count>1&&ranked[0].Score>ranked[1].Score)return ranked[0].Element;
   // A lone edit is a fallback only inside a verified send scope, never a search box.
   if(edits.Count==1&&ComposerScore(edits[0].Current.Name,edits[0].Current.AutomationId)>=0&&FindScope(edits[0])!=null)return edits[0];return null;
  }
  public static List<AutomationElement> Buttons(AutomationElement scope){Check();return scope.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)).Cast<AutomationElement>().Where(b=>!b.Current.IsOffscreen).ToList();}
  public static bool IsSend(AutomationElement button){return SendName(button.Current.Name)||new[]{"send-button","sendButton","send-message-button","composer-submit-button"}.Contains(button.Current.AutomationId);}
  public static AutomationElement FindScope(AutomationElement composer){var current=composer;for(int i=0;i<9;i++){Check();var parent=TreeWalker.ControlViewWalker.GetParent(current);if(parent==null)break;current=parent;var sends=Buttons(current).Where(IsSend).ToList();if(parent.Current.ControlType==ControlType.Window)return sends.Count==1?current:null;if(sends.Count>0)return current;}return null;}
 }
}
