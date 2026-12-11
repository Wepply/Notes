using System;using System.IO;using System.Linq;using System.Reflection;using System.Windows;using System.Windows.Controls;using Nota;using WeSuite;
class WeSuiteUiCheck {
 static void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
 static object Call(object obj,string method,params object[] args){return obj.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,args);}
 [STAThread]static int Main(){string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"WeSuite-ui-"+Guid.NewGuid().ToString("N"));try{
  var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};L.Language="en";
  var store=new Store(Path.Combine(folder,"nota"));var chat=store.Data.Chats[0];var entry=store.AddEntry(chat,"Original",new string[0]);store.EnableSuite(Path.Combine(folder,"suite"));var ws=new Workspace(Path.Combine(folder,"suite"));
  var window=new MainWindow(store);var root=(Grid)window.Content;var composer=(TextBox)root.FindName("Composer");if(composer==null)composer=(TextBox)typeof(MainWindow).GetField("composer",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(window);
  composer.Text="An unsaved draft";composer.CaretIndex=4;
  var note=ws.Read<SharedNote>("notes",entry.Id);note.Value.Text="Updated from map";ws.Write("notes",entry.Id,note.Value,note.Revision);Call(window,"RefreshWeSuite");
  Check(entry.Text=="Updated from map","background refresh applies map edits");Check(composer.Text=="An unsaved draft"&&composer.CaretIndex==4,"background refresh preserves composer text and caret");
  var menu=(ContextMenu)Call(window,"BuildEntryMenu",entry);Check(menu.Items.OfType<MenuItem>().Any(item=>Convert.ToString(item.Header)==L.T("Add to WeMaps")),"personal note menu exposes WeMaps action");
  typeof(MainWindow).GetField("editing",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(window,entry);note=ws.Read<SharedNote>("notes",entry.Id);note.Value.Text="Remote while editing";ws.Write("notes",entry.Id,note.Value,note.Revision);Call(window,"RefreshWeSuite");Check(entry.Text=="Updated from map","active note editor defers external refresh");typeof(MainWindow).GetField("editing",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(window,null);Call(window,"RefreshWeSuite");Check(entry.Text=="Remote while editing","deferred map changes apply when editing finishes");
  Check(!window.IsVisible,"bridge UI checks never open a desktop window");store.ClearCache();Console.WriteLine("ALL BRIDGE UI CHECKS PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}}
}
