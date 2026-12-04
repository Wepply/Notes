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
  static double Luminance(Color c){Func<byte,double> linear=v=>{double x=v/255.0;return x<=0.04045?x/12.92:Math.Pow((x+0.055)/1.055,2.4);};return 0.2126*linear(c.R)+0.7152*linear(c.G)+0.0722*linear(c.B);}
  static Color Readable(Color c) {var light=Color.FromRgb(250,250,252);var dark=Color.FromRgb(25,25,28);double l=Luminance(c);return (Luminance(light)+0.05)/(l+0.05)>=(l+0.05)/(Luminance(dark)+0.05)?light:dark;}
  void PutBrush(string key,Color c) { var b=new SolidColorBrush(c); b.Freeze(); root.Resources[key]=b; }
  void PaletteBrush(string key,string color,Color fallback){PutBrush(key,Palette.Valid(color)?ParseColor(color):fallback);}
  void ApplyAppearance() {
   root.Resources["ReduceMotion"]=store.Data.Appearance!=null&&store.Data.Appearance.ReduceMotion;
   store.Data.Appearance=store.Data.Appearance??new Appearance(); store.Data.Appearance.Normalize();
   var p=ActivePalette(); var bg=ParseColor(p.Background); var fg=ParseColor(p.Foreground); var accent=ParseColor(p.Accent);
   PutBrush("AppBg",bg); PutBrush("Text",fg); PaletteBrush("Muted",p.Muted,Blend(bg,fg,0.62)); PaletteBrush("Line",p.Border,Blend(bg,fg,0.16));
   var sidebar=Palette.Valid(p.Sidebar)?ParseColor(p.Sidebar):Blend(bg,IsLightMode()?Colors.Black:fg,IsLightMode()?0.025:0.035);
   PutBrush("SidebarBg",sidebar); PutBrush("Surface",Palette.Valid(p.Surface)?ParseColor(p.Surface):Blend(bg,fg,0.065));
   PaletteBrush("ChromeBg",p.Header,Blend(bg,fg,0.02));PaletteBrush("HeaderText",p.HeaderText,fg);PaletteBrush("AvatarBg",p.Avatar,Blend(bg,accent,0.22));PaletteBrush("AvatarText",p.AvatarText,Readable(((SolidColorBrush)root.Resources["AvatarBg"]).Color));
   PaletteBrush("SidebarText",p.SidebarText,fg);PaletteBrush("SidebarPreview",p.SidebarPreview,Blend(sidebar,fg,0.62));
   var surface=((SolidColorBrush)root.Resources["Surface"]).Color;
   PaletteBrush("ComposerLine",p.ComposerBorder,Blend(bg,fg,0.25));PaletteBrush("ComposerFocus",p.ComposerFocus,Blend(bg,accent,0.65));PaletteBrush("QuoteTint",p.Quote,Color.FromArgb(IsLightMode()?(byte)18:(byte)28,0,0,0));
   PaletteBrush("ComposerBg",p.Composer,bg);PaletteBrush("ComposerText",p.ComposerText,fg);PaletteBrush("Placeholder",p.Placeholder,((SolidColorBrush)root.Resources["Muted"]).Color);
   PaletteBrush("SendBg",p.Send,accent);PaletteBrush("SendText",p.SendText,Readable(((SolidColorBrush)root.Resources["SendBg"]).Color));PaletteBrush("ScrollGrip",p.ScrollThumb,((SolidColorBrush)root.Resources["Muted"]).Color);
   root.Resources["OpenAIBlossom"]=root.Resources[surface.R*0.299+surface.G*0.587+surface.B*0.114>155?"OpenAIBlossomBlack":"OpenAIBlossomWhite"];
   PaletteBrush("Hover",p.Hover,Blend(surface,fg,0.065)); PaletteBrush("Selection",p.Selection,Blend(bg,accent,0.2));
   PaletteBrush("SidebarSelection",p.SidebarSelection,((SolidColorBrush)root.Resources["Selection"]).Color);PaletteBrush("SidebarHover",p.SidebarHover,Blend(sidebar,fg,0.055));
   PutBrush("Accent",accent); PutBrush("AccentText",Readable(accent));
   PutBrush("RightBubble",ParseColor(p.Right)); PutBrush("LeftBubble",ParseColor(p.Left));
   PaletteBrush("RightText",p.RightText,Readable(ParseColor(p.Right))); PaletteBrush("LeftText",p.LeftText,Readable(ParseColor(p.Left)));
   Background=(Brush)root.Resources["AppBg"]; Foreground=(Brush)root.Resources["Text"]; FontFamily=new FontFamily(store.Data.Appearance.Font);
   ApplyLogo(bg,accent);
   ApplyDesktopAppearance();ApplyDesktopOrbAppearance();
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
    for(int i=start;i<group.Children.Count;i++)((GeometryDrawing)group.Children[i]).Brush=new SolidColorBrush(i-start==0?color:i-start==1?secondary:Blend(color,secondary,.5));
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
  void AddColorRow(StackPanel body,Window owner,string label,string initial,Action<string> set,TextBlock validation) {
   var border=new Border {BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(0,10,0,10)}; border.SetResourceReference(Border.BorderBrushProperty,"Line");body.Children.Add(border);
   var row=new Grid();row.ColumnDefinitions.Add(new ColumnDefinition());row.ColumnDefinitions.Add(new ColumnDefinition {Width=GridLength.Auto});row.ColumnDefinitions.Add(new ColumnDefinition {Width=new GridLength(92)});border.Child=row;
   row.Children.Add(new TextBlock {Text=label,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,8,0),VerticalAlignment=VerticalAlignment.Center});
   var swatch=new Border {Width=16,Height=16,CornerRadius=new CornerRadius(8),Background=new SolidColorBrush(ParseColor(initial))};
   var picker=new Button {Content=swatch,Padding=new Thickness(9,5,9,5),ToolTip="Scegli colore"};Grid.SetColumn(picker,1);row.Children.Add(picker);
   var hex=new TextBox {Text=initial,MaxLength=7,FontSize=12,Padding=new Thickness(7,6,7,6),BorderThickness=new Thickness(1),VerticalContentAlignment=VerticalAlignment.Center};hex.SetResourceReference(TextBox.BorderBrushProperty,"Line");System.Windows.Automation.AutomationProperties.SetName(hex,label);Grid.SetColumn(hex,2);row.Children.Add(hex);
   Action commit=delegate {
    var value=hex.Text.Trim().ToUpperInvariant(); var invalid=(System.Collections.Generic.HashSet<TextBox>)validation.Tag;
    if(!Palette.Valid(value)) invalid.Add(hex);
    else {invalid.Remove(hex);set(value);swatch.Background=new SolidColorBrush(ParseColor(value));ApplyAppearance();}
    validation.Text=invalid.Count>0?"Usa un colore esadecimale, per esempio #5482FF.":"";
   };
   hex.TextChanged+=delegate {commit();};
   picker.Click+=delegate {
    var dialog=BuildColorPicker(Palette.Valid(hex.Text)?hex.Text:initial);
    if(OpenDialog(dialog,owner)){hex.Text=(string)dialog.Result;commit();}
   };
  }
 }
}
