using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;

namespace Nota {
 public static class DesktopContrast {
  [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr window);
  [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
  [DllImport("gdi32.dll")]static extern uint GetPixel(IntPtr dc,int x,int y);
  static double Luminance(Color color){Func<byte,double> linear=v=>v/255.0<=.04045?v/255.0/12.92:Math.Pow((v/255.0+.055)/1.055,2.4);return .2126*linear(color.R)+.7152*linear(color.G)+.0722*linear(color.B);}
  public static bool UseWhite(IEnumerable<Color> colors,bool? previous){
   var values=colors.Select(Luminance).OrderBy(v=>v).ToArray();if(values.Length==0)return previous??true;
   double value=values[values.Length/2];if(previous.HasValue&&value>.16&&value<.20)return previous.Value;
   return value<.179;
  }
  public static Color[] ReadAround(Rect icon){
   // Read only eight RGB pixels outside the mark. No screenshots, storage or network.
   // https://learn.microsoft.com/windows/win32/api/wingdi/nf-wingdi-getpixel
   double left=icon.Left-4,right=icon.Right+4,top=icon.Top-4,bottom=icon.Bottom+4,x=(left+right)/2,y=(top+bottom)/2;
   var points=new[]{new Point(left,top),new Point(x,top),new Point(right,top),new Point(left,y),new Point(right,y),new Point(left,bottom),new Point(x,bottom),new Point(right,bottom)};
   var result=new List<Color>();IntPtr dc=GetDC(IntPtr.Zero);if(dc==IntPtr.Zero)return result.ToArray();
   try{foreach(var p in points){uint rgb=GetPixel(dc,(int)Math.Round(p.X),(int)Math.Round(p.Y));if(rgb!=0xffffffff)result.Add(Color.FromRgb((byte)rgb,(byte)(rgb>>8),(byte)(rgb>>16)));}}
   finally{ReleaseDC(IntPtr.Zero,dc);}return result.ToArray();
  }
 }
 public partial class MainWindow {
  Image desktopOrbLogo;Border orbPreview;DispatcherTimer orbToneTimer,orbPreviewTimer;
  string orbPreviewChatId,orbLogoCache;int orbPreviewRevision;bool? orbUsesWhite;volatile bool orbSampling;
  void InitializeCollapsedPreview(){
   orbPreview=new Border{CornerRadius=new CornerRadius(14),Padding=new Thickness(12,9,12,9),MaxHeight=190,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Bottom,Visibility=Visibility.Collapsed,Opacity=.78,Cursor=Cursors.Hand,Focusable=true};
   orbPreview.SetResourceReference(Border.BackgroundProperty,"LeftBubble");Grid.SetColumnSpan(orbPreview,2);Grid.SetRowSpan(orbPreview,2);Panel.SetZIndex(orbPreview,51);root.Children.Add(orbPreview);
   orbPreview.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;OpenOrbPreview();};
   orbPreview.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter||e.Key==Key.Space){e.Handled=true;OpenOrbPreview();}else if(e.Key==Key.Escape){e.Handled=true;HideOrbPreview();}};
   orbPreviewTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};orbPreviewTimer.Tick+=delegate{ExpireOrbPreview();};
   orbPreview.MouseEnter+=delegate{orbPreviewTimer.Stop();};orbPreview.MouseLeave+=delegate{if(orbPreview.Visibility==Visibility.Visible)orbPreviewTimer.Start();};
   orbToneTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};orbToneTimer.Tick+=delegate{UpdateAutomaticDesktopLogo();};
   ApplyDesktopOrbAppearance();
  }
  void PositionOrbPreview(){
   if(orbPreview==null||!desktopMode)return;double available=root.ActualWidth>0?root.ActualWidth:store.Data.Appearance.DesktopWidth;
   orbPreview.Width=Math.Max(0,Math.Min(320,available-16));orbPreview.Margin=new Thickness(8+Math.Max(0,available-16-orbPreview.Width)*DesktopAnchor,0,0,62);
  }
  void ApplyDesktopOrbAppearance(){
   if(desktopOrbLogo==null||orbToneTimer==null)return;var a=store.Data.Appearance;
   bool white=a.DesktopLogoMode=="White"||(a.DesktopLogoMode=="Auto"&&(orbUsesWhite??!IsShellLight()));
   string key=a.DesktopLogoMode=="Custom"?"custom:"+a.DesktopLogoColor+a.DesktopLogoSecondaryColor:white?"white":"black";
   if(orbLogoCache!=key){
    var logo=((DrawingImage)root.Resources["BrandOnDark"]).Clone();var group=(DrawingGroup)logo.Drawing;
    Color first=a.DesktopLogoMode=="Custom"?ParseColor(a.DesktopLogoColor):white?Colors.White:Colors.Black;
    Color second=a.DesktopLogoMode=="Custom"?ParseColor(a.DesktopLogoSecondaryColor):white?Color.FromRgb(210,210,210):Color.FromRgb(65,65,65);
    for(int i=0;i<group.Children.Count;i++)((GeometryDrawing)group.Children[i]).Brush=new SolidColorBrush(i==0?first:i==1?second:Blend(first,second,.5));
    logo.Freeze();desktopOrbLogo.Source=logo;orbLogoCache=key;
   }
   if(desktopMode&&desktopCollapsed&&a.DesktopLogoMode=="Auto")orbToneTimer.Start();else orbToneTimer.Stop();
   if(!a.DesktopCollapsedPreview)HideOrbPreview();
  }
  protected virtual Color[] ReadDesktopLogoSurroundings(Rect bounds){return DesktopContrast.ReadAround(bounds);}
  async void UpdateAutomaticDesktopLogo(){
   if(orbSampling||!desktopMode||!desktopCollapsed||!desktopOrbLogo.IsVisible||store.Data.Appearance.DesktopLogoMode!="Auto")return;
   orbSampling=true;var window=desktopWindow;
   try{var start=desktopOrbLogo.PointToScreen(new Point());var end=desktopOrbLogo.PointToScreen(new Point(desktopOrbLogo.ActualWidth,desktopOrbLogo.ActualHeight));var bounds=new Rect(start,end);
    var colors=await Task.Run(()=>ReadDesktopLogoSurroundings(bounds));
    if(!Dispatcher.HasShutdownStarted)Dispatcher.Invoke(new Action(delegate{
     if(desktopMode&&desktopCollapsed&&desktopWindow==window&&store.Data.Appearance.DesktopLogoMode=="Auto"){
      orbUsesWhite=DesktopContrast.UseWhite(colors,orbUsesWhite);ApplyDesktopOrbAppearance();
     }
    }));
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(OperationCanceledException){}finally{orbSampling=false;}
  }
  void ShowOrbPreview(Chat target,Entry note){
   var content=new StackPanel();var sender=new TextBlock{Text=target.IsGroup?target.Name+" · "+note.SenderName:target.Name,FontSize=11,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(0,0,0,4)};sender.SetResourceReference(TextBlock.ForegroundProperty,"LeftText");content.Children.Add(sender);
   if(note.Images.Count>0)content.Children.Add(new Image{Source=GalleryThumbnail(note.Images[0],280),Height=82,Stretch=Stretch.UniformToFill,Margin=new Thickness(0,0,0,6)});
   string text=string.IsNullOrEmpty(note.Text)?(note.Quote!=null?note.Quote.Text:note.Images.Count>0?L.T("Image"):L.T("Message")):note.Text;
   var caption=new TextBlock{Text=(note.Done?"FATTO | ":"")+(text??""),FontSize=13,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,MaxHeight=55};caption.SetResourceReference(TextBlock.ForegroundProperty,"LeftText");content.Children.Add(caption);
   orbPreviewRevision++;orbPreviewChatId=target.Id;orbPreview.Child=content;orbPreview.Visibility=Visibility.Visible;orbPreview.Opacity=.78;PositionOrbPreview();
   System.Windows.Automation.AutomationProperties.SetName(orbPreview,L.T("Open chat ")+target.Name);orbPreview.ToolTip=L.T("Open chat ")+target.Name;
   orbPreview.RenderTransform=new TranslateTransform();if(MotionActive){UiMotion.Animate((TranslateTransform)orbPreview.RenderTransform,TranslateTransform.YProperty,12,0,180);UiMotion.Animate(orbPreview,UIElement.OpacityProperty,0,.78,150);}
   orbPreviewTimer.Stop();orbPreviewTimer.Start();
  }
  void OpenOrbPreview(){
   var target=store.Data.Chats.FirstOrDefault(c=>c.Id==orbPreviewChatId);if(target==null){HideOrbPreview();return;}
   Switch(target);if(chat!=target)return;HideOrbPreview();FocusDesktop(true);
  }
  void HideOrbPreview(){orbPreviewRevision++;orbPreviewChatId=null;if(orbPreviewTimer!=null)orbPreviewTimer.Stop();if(orbPreview!=null){UiMotion.Settle(orbPreview);orbPreview.Visibility=Visibility.Collapsed;}}
  void ExpireOrbPreview(){
   orbPreviewTimer.Stop();int version=orbPreviewRevision;if(MotionActive)UiMotion.Exit(orbPreview,delegate{if(version==orbPreviewRevision)HideOrbPreview();});else HideOrbPreview();
  }
  void BuildCollapsedPreviewSettings(Panel body,Window owner,TextBlock validation,Action rebuild){
   body.Children.Add(SettingsToggle(L.T("Preview incoming messages when collapsed to the logo"),store.Data.Appearance.DesktopCollapsedPreview,v=>{store.Data.Appearance.DesktopCollapsedPreview=v;if(!v)HideOrbPreview();}));
   var heading=SettingsText(L.T("Collapsed bar logo"),13);heading.Margin=new Thickness(0,20,0,8);body.Children.Add(heading);
   body.Children.Add(SettingsSegments(new[]{L.T("Automatic"),L.T("White"),L.T("Black"),L.T("Two colors")},new[]{"Auto","White","Black","Custom"},store.Data.Appearance.DesktopLogoMode,"orb-logo:",value=>{if(validation.Text.Length>0)return;store.Data.Appearance.DesktopLogoMode=value;ApplyDesktopOrbAppearance();UpdateAutomaticDesktopLogo();rebuild();}));
   if(store.Data.Appearance.DesktopLogoMode=="Custom"){
    var colors=new StackPanel();AddColorRow(colors,owner,L.T("Bar logo · color 1"),store.Data.Appearance.DesktopLogoColor,v=>store.Data.Appearance.DesktopLogoColor=v,validation);AddColorRow(colors,owner,L.T("Bar logo · color 2"),store.Data.Appearance.DesktopLogoSecondaryColor,v=>store.Data.Appearance.DesktopLogoSecondaryColor=v,validation);body.Children.Add(SettingsCard(colors));
   }else body.Children.Add(SettingsText(L.T("No background. Automatic adjusts the logo to the brightness of the windows underneath."),11,true));
  }
 }
}
