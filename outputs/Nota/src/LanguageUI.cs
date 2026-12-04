using System;using System.Diagnostics;using System.IO;using System.Reflection;using System.Windows;using System.Windows.Controls;
namespace Nota {
 public partial class MainWindow {
  void BuildLanguageSetting(Panel body){
   body.Children.Add(SettingsText(L.T("Language"),12));
   body.Children.Add(SettingsSegments(new[]{"Italiano","English"},new[]{"it","en"},store.Data.Preferences.Language,"language:",value=>store.Data.Preferences.Language=value));
   var hint=SettingsText(L.T("Saving a language change restarts Nota and keeps your drafts."),11,true);hint.Margin=new Thickness(0,0,0,16);body.Children.Add(hint);
  }
  void RestartForLanguage(){
   try{draftTimer.Stop();if(editing!=null&&!CommitEdit())return;if(!SafeSaveDraft())return;RememberConversation();if(!Save())return;
    string exe=Assembly.GetExecutingAssembly().Location;string mode=desktopMode?(desktopCollapsed?"orb":"bar"):(chatLocked?"locked":"normal");
    Process.Start(new ProcessStartInfo(exe,"--data \""+store.Root+"\" --wait-for "+Process.GetCurrentProcess().Id+" --skip-update-once --resume-mode "+mode){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(exe)});FinishQuit();
   }catch(Exception e){ShowShareStatus(L.T("Could not restart. Your language choice will apply next time you open Nota.")+" "+e.Message);}
  }
 }
}
