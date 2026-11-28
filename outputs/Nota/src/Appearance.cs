using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace Nota {
 public partial class MainWindow {
  static System.Drawing.Icon LoadBrandIcon(string resource) {
   using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
   using(var original=new System.Drawing.Icon(stream,Forms.SystemInformation.SmallIconSize))return (System.Drawing.Icon)original.Clone();
  }
  static bool IsShellLight() {
   try {return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","SystemUsesLightTheme",0)!=0;}catch{return false;}
  }
  bool IsLightMode() {
   if (store.Data.Appearance.Mode=="Light") return true;
   if (store.Data.Appearance.Mode!="System") return false;
   try { return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)!=0; } catch { return false; }
  }
  Palette ActivePalette() { return IsLightMode() ? store.Data.Appearance.Light : store.Data.Appearance.Dark; }
  static Color ParseColor(string value) { return (Color)ColorConverter.ConvertFromString(value); }
  static Color Blend(Color a, Color b, double ratio) { return Color.FromRgb((byte)(a.R+(b.R-a.R)*ratio),(byte)(a.G+(b.G-a.G)*ratio),(byte)(a.B+(b.B-a.B)*ratio)); }
  static Color Readable(Color c) { return c.R*0.299+c.G*0.587+c.B*0.114>155 ? Color.FromRgb(25,25,28) : Color.FromRgb(245,245,247); }
  void PutBrush(string key,Color c) { var b=new SolidColorBrush(c); b.Freeze(); root.Resources[key]=b; }
  void ApplyAppearance() {
   store.Data.Appearance=store.Data.Appearance??new Appearance(); store.Data.Appearance.Normalize();
   var p=ActivePalette(); var bg=ParseColor(p.Background); var fg=ParseColor(p.Foreground); var accent=ParseColor(p.Accent);
   PutBrush("AppBg",bg); PutBrush("Text",fg); PutBrush("Muted",Blend(bg,fg,0.62)); PutBrush("Line",Blend(bg,fg,0.16));
   PutBrush("SidebarBg",Blend(bg,IsLightMode()?Colors.Black:fg,IsLightMode()?0.025:0.035)); PutBrush("Surface",Blend(bg,fg,0.065));
   PutBrush("ChromeBg",Blend(bg,fg,0.02));PutBrush("AvatarBg",Blend(bg,accent,0.22));PutBrush("AvatarText",Readable(Blend(bg,accent,0.22)));
   var surface=Blend(bg,fg,0.065);
   root.Resources["OpenAIBlossom"]=root.Resources[surface.R*0.299+surface.G*0.587+surface.B*0.114>155?"OpenAIBlossomBlack":"OpenAIBlossomWhite"];
   PutBrush("Hover",Blend(bg,fg,0.15)); PutBrush("Selection",Blend(bg,accent,0.2));
   PutBrush("Accent",accent); PutBrush("AccentText",Readable(accent));
   PutBrush("RightBubble",ParseColor(p.Right)); PutBrush("LeftBubble",ParseColor(p.Left));
   PutBrush("RightText",Readable(ParseColor(p.Right))); PutBrush("LeftText",Readable(ParseColor(p.Left)));
   Background=(Brush)root.Resources["AppBg"]; Foreground=(Brush)root.Resources["Text"]; FontFamily=new FontFamily(store.Data.Appearance.Font);
   ApplyLogo(bg,accent);
   if (handle!=IntPtr.Zero) { int dark=IsLightMode()?0:1; try { DwmSetWindowAttribute(handle,20,ref dark,4); } catch { } }
  }
  System.Drawing.Icon customLogoIcon;
  string logoCache;
  void ApplyLogo(Color bg,Color accent) {
   var a=store.Data.Appearance;bool light=bg.R*0.299+bg.G*0.587+bg.B*0.114>155;
   string cache=a.LogoMode+a.LogoColor+a.LogoSecondaryColor+a.LogoBackground+light+accent.ToString()+IsShellLight();
   if(logoCache==cache)return;logoCache=cache;
   var logo=((DrawingImage)root.Resources[a.LogoBackground?(light?"BrandBgLight":"BrandBgDark"):(light?"BrandOnLight":"BrandOnDark")]).Clone();
   if(a.LogoMode!="Original") {
    Color color=a.LogoMode=="Accent"?accent:ParseColor(a.LogoColor);
    var group=(DrawingGroup)logo.Drawing;int start=a.LogoBackground?1:0;
    Color backdrop=light?Colors.White:Color.FromRgb(24,24,24);
    Color secondary=a.LogoMode=="Accent"?Blend(color,backdrop,0.28):ParseColor(a.LogoSecondaryColor);
    // Preserve the original layered mark; the first background path stays untouched.
    for(int i=start;i<group.Children.Count;i++)((GeometryDrawing)group.Children[i]).Brush=new SolidColorBrush((i-start==0||i-start==2)?secondary:color);
   }
   logo.Freeze();root.Resources["BrandLogo"]=logo;
   var shellLogo=a.LogoMode=="Original"&&!a.LogoBackground?(DrawingImage)root.Resources[IsShellLight()?"BrandOnLight":"BrandOnDark"]:logo;Icon=shellLogo;
   var v=new DrawingVisual();using(var dc=v.RenderOpen())dc.DrawImage(shellLogo,new Rect(1,1,30,30));
   var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(32,32,96,96,PixelFormats.Pbgra32);bitmap.Render(v);
   var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
   System.Drawing.Icon next;
   using(var stream=new System.IO.MemoryStream()) {
    encoder.Save(stream);stream.Position=0;
    using(var b=new System.Drawing.Bitmap(stream)) {var h=b.GetHicon();try{using(var borrowed=System.Drawing.Icon.FromHandle(h))next=(System.Drawing.Icon)borrowed.Clone();}finally{DestroyIcon(h);}}
   }
   var old=customLogoIcon;customLogoIcon=next;if(tray!=null)tray.Icon=next;if(old!=null)old.Dispose();
  }
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
  void SystemThemeChanged(object sender,UserPreferenceChangedEventArgs e) {
   if (!quitting) Dispatcher.BeginInvoke(new Action(ApplyAppearance));
  }
  void ShowAppearance() {
   var button=Find<Button>("AppearanceButton");var dialog=BuildAppearanceWindow();
   dialog.IsVisibleChanged+=delegate {SetButtonActive(button,dialog.IsVisible);};
   try {OpenDialog(dialog);}finally {SetButtonActive(button,false);}
  }
  NotaDialog BuildAppearanceWindow() {
   quickSend.Clear();
   var json=new System.Web.Script.Serialization.JavaScriptSerializer();
   var original=json.Serialize(store.Data.Appearance);
   bool saved=false;
   var w=CreateDialog("Aspetto",480,640,true);w.MinHeight=540;w.MinWidth=440;
   var frame=new Grid { Margin=new Thickness(24,10,24,24) };
   frame.SetResourceReference(Grid.BackgroundProperty,"AppBg");
   frame.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
   frame.RowDefinitions.Add(new RowDefinition {Height=new GridLength(1,GridUnitType.Star)});
   frame.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto}); w.Body=frame;
   var scroll=new ScrollViewer {VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}; Grid.SetRow(scroll,1); frame.Children.Add(scroll);
   var body=new StackPanel(); scroll.Content=body;
   var footer=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)}; Grid.SetRow(footer,2); frame.Children.Add(footer);
   var cancel=new Button {Content="Annulla",Padding=new Thickness(14,8,14,8),Margin=new Thickness(0,0,10,0),IsCancel=true}; footer.Children.Add(cancel);
   var save=new Button {Content="Salva",Padding=new Thickness(20,8,20,8)}; save.SetResourceReference(Button.BackgroundProperty,"Accent"); save.SetResourceReference(Button.ForegroundProperty,"AccentText"); footer.Children.Add(save);
   var validation=new TextBlock {FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0)}; validation.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
   Action rebuild=null;
   rebuild=delegate {
    body.Children.Clear(); validation.Text=""; validation.Tag=new System.Collections.Generic.HashSet<TextBox>(); w.FontFamily=FontFamily;
    var mode=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,18)};
    foreach(var choice in new[] {new[]{"Sistema","System"},new[]{"Chiaro","Light"},new[]{"Scuro","Dark"}}) {
     var value=choice[1]; var b=new Button {Content=choice[0],Padding=new Thickness(17,8,17,8),Margin=new Thickness(0,0,8,0),BorderThickness=new Thickness(store.Data.Appearance.Mode==value?1:0)};
     b.SetResourceReference(Button.BorderBrushProperty,"Accent"); b.Click+=delegate {store.Data.Appearance.Mode=value; ApplyAppearance(); rebuild();}; mode.Children.Add(b);
    }
    body.Children.Add(mode);
    var presets=new Button {Content="Scegli preset  ⌄",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,14),Padding=new Thickness(0,7,12,7)};
    presets.Click+=delegate {
     var menu=CreateMenu();
     foreach(string label in new[]{"Messaggi","Grafite","Blu notte","Carta"}) {
      string name=label; var item=new MenuItem {Header=name};
      item.Click+=delegate {if(name=="Messaggi"){store.Data.Appearance.Dark=Palette.Dark();store.Data.Appearance.Light=Palette.Light();}else if(name=="Carta") {store.Data.Appearance.Mode="Light";store.Data.Appearance.Light=Palette.Light();} else {store.Data.Appearance.Mode="Dark";store.Data.Appearance.Dark=name=="Grafite"?Palette.Graphite():Palette.Midnight();} ApplyAppearance();rebuild();}; menu.Items.Add(item);
     }
     menu.PlacementTarget=presets;menu.IsOpen=true;
    }; body.Children.Add(presets);
    var p=ActivePalette();
    AddColorRow(body,w,"Colore principale",p.Accent,v=>p.Accent=v,validation);
    AddColorRow(body,w,"Sfondo",p.Background,v=>p.Background=v,validation);
    AddColorRow(body,w,"Testo",p.Foreground,v=>p.Foreground=v,validation);
    AddColorRow(body,w,"Messaggi a destra",p.Right,v=>p.Right=v,validation);
    AddColorRow(body,w,"Messaggi a sinistra",p.Left,v=>p.Left=v,validation);
    var logoRow=new StackPanel {Margin=new Thickness(0,17,0,0)};body.Children.Add(logoRow);
    logoRow.Children.Add(new TextBlock {Text="Logo",FontSize=13,Margin=new Thickness(0,0,0,7)});
    var logoChoices=new StackPanel {Orientation=Orientation.Horizontal};logoRow.Children.Add(logoChoices);
    foreach(var option in new[]{new[]{"Originale","Original"},new[]{"Accento","Accent"},new[]{"Personalizzato","Custom"}}) {
     string value=option[1];var button=new Button {Content=option[0],Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,0,6,0),BorderThickness=new Thickness(store.Data.Appearance.LogoMode==value?1:0)};
     button.SetResourceReference(Button.BorderBrushProperty,"Accent");button.Click+=delegate{store.Data.Appearance.LogoMode=value;ApplyAppearance();rebuild();};logoChoices.Children.Add(button);
    }
    if(store.Data.Appearance.LogoMode=="Custom") {
     AddColorRow(body,w,"Colore 1",store.Data.Appearance.LogoColor,v=>store.Data.Appearance.LogoColor=v,validation);
     AddColorRow(body,w,"Colore 2",store.Data.Appearance.LogoSecondaryColor,v=>store.Data.Appearance.LogoSecondaryColor=v,validation);
    }
    var logoBackground=new Button {Content=store.Data.Appearance.LogoBackground?"Con sfondo  ⌄":"Trasparente  ⌄",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,8,10,8),Margin=new Thickness(0,5,0,0)};logoRow.Children.Add(logoBackground);
    logoBackground.Click+=delegate {var menu=CreateMenu();foreach(bool withBg in new[]{false,true}) {bool value=withBg;var item=new MenuItem {Header=value?"Con sfondo":"Trasparente"};item.Click+=delegate{store.Data.Appearance.LogoBackground=value;ApplyAppearance();rebuild();};menu.Items.Add(item);}menu.PlacementTarget=logoBackground;menu.IsOpen=true;};
    var fontRow=new Grid {Margin=new Thickness(0,12,0,0)}; fontRow.ColumnDefinitions.Add(new ColumnDefinition());fontRow.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});
    fontRow.Children.Add(new TextBlock {Text="Carattere",VerticalAlignment=VerticalAlignment.Center,FontSize=13});
    var fontButton=new Button {Content=store.Data.Appearance.Font+"  ⌄",Padding=new Thickness(8,7,0,7)};Grid.SetColumn(fontButton,1);fontRow.Children.Add(fontButton);body.Children.Add(fontRow);
    fontButton.Click+=delegate {
     var menu=CreateMenu();
     var installed=Fonts.SystemFontFamilies.Select(f=>f.Source).ToList();
     foreach(var name in new[]{"Segoe UI","Segoe UI Variable","Aptos","Inter","Calibri","Verdana","Consolas"}.Where(installed.Contains)) {
      string font=name;var mi=new MenuItem {Header=font};mi.Click+=delegate{store.Data.Appearance.Font=font;ApplyAppearance();rebuild();};menu.Items.Add(mi);
     }
     menu.PlacementTarget=fontButton;menu.IsOpen=true;
    };
    var folders=new Button {Content="Cartelle e dati  →",HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,10,10,7),Margin=new Thickness(0,12,0,0)};
    folders.Click+=delegate{w.Close();ShowLocations();};body.Children.Add(folders);
    body.Children.Add(validation);
   };
   save.Click+=delegate { if(validation.Text.Length>0) return; if(Save()){saved=true;w.Close();} };
   cancel.Click+=delegate {w.Close();};
   w.Closed+=delegate {if(!saved){store.Data.Appearance=json.Deserialize<Appearance>(original);ApplyAppearance();}};
   rebuild();return w;
  }
  void AddColorRow(StackPanel body,Window owner,string label,string initial,Action<string> set,TextBlock validation) {
   var border=new Border {BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(0,10,0,10)}; border.SetResourceReference(Border.BorderBrushProperty,"Line");body.Children.Add(border);
   var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(92)});border.Child=row;
   row.Children.Add(new TextBlock {Text=label,FontSize=13,VerticalAlignment=VerticalAlignment.Center});
   var swatch=new Border {Width=16,Height=16,CornerRadius=new CornerRadius(8),Background=new SolidColorBrush(ParseColor(initial))};
   var picker=new Button {Content=swatch,Padding=new Thickness(9,5,9,5),ToolTip="Scegli colore"};Grid.SetColumn(picker,1);row.Children.Add(picker);
   var hex=new TextBox {Text=initial,MaxLength=7,FontSize=12,Padding=new Thickness(6),VerticalContentAlignment=VerticalAlignment.Center};Grid.SetColumn(hex,2);row.Children.Add(hex);
   Action commit=delegate {
    var value=hex.Text.Trim().ToUpperInvariant(); var invalid=(System.Collections.Generic.HashSet<TextBox>)validation.Tag;
    if(!Palette.Valid(value)) invalid.Add(hex);
    else {invalid.Remove(hex);set(value);swatch.Background=new SolidColorBrush(ParseColor(value));ApplyAppearance();}
    validation.Text=invalid.Count>0?"Usa un colore esadecimale, per esempio #5482FF.":"";
   };
   hex.LostKeyboardFocus+=delegate {commit();};
   picker.Click+=delegate {
    var dialog=BuildColorPicker(Palette.Valid(hex.Text)?hex.Text:initial);
    if(OpenDialog(dialog,owner)){hex.Text=(string)dialog.Result;commit();}
   };
  }
 }
}
