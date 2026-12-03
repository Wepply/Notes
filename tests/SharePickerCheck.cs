using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Nota;
class SharePickerCheck {
 static IEnumerable<DependencyObject> Children(DependencyObject p){for(int i=0;i<VisualTreeHelper.GetChildrenCount(p);i++){var c=VisualTreeHelper.GetChild(p,i);yield return c;foreach(var d in Children(c))yield return d;}}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 static Grid Render(NotaDialog dialog,string name){var root=(Grid)dialog.Content;root.Measure(new Size(dialog.Width,dialog.Height));root.Arrange(new Rect(0,0,dialog.Width,dialog.Height));root.UpdateLayout();var image=new RenderTargetBitmap((int)dialog.Width,(int)dialog.Height,96,96,PixelFormats.Pbgra32);image.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var file=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa-share-"+name+".png")))encoder.Save(file);return root;}
 [STAThread] static int Main(){try{
  var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
  var store=new Store(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"share-picker-qa-"+Guid.NewGuid().ToString("N")));store.Data.Preferences.Integrations["codex"].Enabled=true;store.Data.Preferences.Integrations["teams"].Enabled=true;var window=new MainWindow(store);
  var picker=window.BuildSharePicker(1);var root=Render(picker,"dark");
  var codex=Children(root).OfType<Button>().Single(b=>Convert.ToString(b.Tag)=="codex");
  var icon=Children(codex).OfType<Image>().Single();
  Check(icon.Source is DrawingImage&&icon.Width==32&&icon.ActualWidth>30,"Codex ha un blossom vettoriale incorporato e renderizzato");
  var darkDrawing=(GeometryDrawing)((DrawingGroup)((DrawingImage)icon.Source).Drawing).Children.Single();
  var svg=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","outputs","Nota","Assets","OAI_OpenAI-Blossom_Black.svg"));
  var path=System.Text.RegularExpressions.Regex.Match(svg,"<path d=\"([^\"]+)\"").Groups[1].Value;
  Check(darkDrawing.Geometry.ToString()==Geometry.Parse("F1 "+path).ToString(),"Geometria identica al blossom ufficiale fornito nello ZIP");
  Check(((SolidColorBrush)darkDrawing.Brush).Color==Colors.White,"Blossom bianco sul tema scuro");
  Check(Children(root).OfType<TextBlock>().Any(t=>t.Text=="Codex")&&Children(root).OfType<TextBlock>().Any(t=>t.Text=="Outlook e altre"),"Le destinazioni sono visibili nel selettore di Nota");
  Check(!picker.IsVisible&&!window.IsVisible,"Verifica fuori schermo senza aprire app o finestre");
  codex.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(picker.Accepted&&(string)picker.Result=="codex","Il pulsante Codex sceglie l'invio diretto, senza pannello Windows");
  store.Data.Appearance.Mode="Light";typeof(MainWindow).GetMethod("ApplyAppearance",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(window,null);
  var other=window.BuildSharePicker(3);var light=Render(other,"light");
  var lightIcon=Children(Children(light).OfType<Button>().Single(b=>Convert.ToString(b.Tag)=="codex")).OfType<Image>().Single();
  var lightDrawing=(GeometryDrawing)((DrawingGroup)((DrawingImage)lightIcon.Source).Drawing).Children.Single();Check(((SolidColorBrush)lightDrawing.Brush).Color==Colors.Black,"Blossom nero sul tema chiaro");
  Check(Children(light).OfType<TextBlock>().Any(t=>t.Text=="3 messaggi"),"Il selettore mantiene il numero dei messaggi scelti");
  Children(light).OfType<Button>().Single(b=>Convert.ToString(b.Tag)=="windows").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(other.Accepted&&(string)other.Result=="windows","Altre app mantiene il pannello Windows per Outlook e altre destinazioni");
  var teams=window.BuildSharePicker(1);var teamsRoot=Render(teams,"teams");Children(teamsRoot).OfType<Button>().Single(b=>Convert.ToString(b.Tag)=="teams").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Check(teams.Accepted&&(string)teams.Result=="teams","Teams sceglie la preparazione diretta della bozza");
  var cancel=window.BuildSharePicker(2);cancel.Close();Check(!cancel.Accepted&&cancel.Result==null,"Chiudere il selettore annulla la condivisione");
  Console.WriteLine("SHARE PICKER CHECK PASSED");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
