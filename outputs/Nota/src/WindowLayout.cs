using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shell;

namespace Nota {
 public partial class MainWindow {
  bool chatLocked,scrolled;
  double normalWidth,normalHeight,normalLeft,normalTop;
  WindowState normalState;
  public bool IsChatLocked {get{return chatLocked;}}
  void InitializeLayout() {
   Find<Button>("LockChat").Click+=delegate{ToggleChatLock();};
   Find<Thumb>("SidebarResize").DragDelta+=delegate(object sender,DragDeltaEventArgs e){if(chatLocked)return;store.Data.SidebarWidth=Math.Max(172,Math.Min(320,root.ColumnDefinitions[0].Width.Value+e.HorizontalChange));ApplySidebar();};
   Find<Thumb>("SidebarResize").DragCompleted+=delegate{Save();};
   root.SizeChanged+=delegate{ApplySidebar();UpdateTitleFade();};
   Find<Border>("TitleViewport").SizeChanged+=delegate{UpdateTitleFade();};
   entries.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler(delegate(object sender,ScrollChangedEventArgs e){scrolled=e.VerticalOffset>0;UpdateTimelineFade();}));
   ApplyLockVisuals();
  }
  void ToggleChatLock() {
   if(desktopMode)ExitDesktopMode(false);
   if(!chatLocked) {
    normalState=WindowState;normalWidth=Width;normalHeight=Height;normalLeft=Left;normalTop=Top;
    if(WindowState!=WindowState.Normal)WindowState=WindowState.Normal;
    chatLocked=true;Topmost=true;MinWidth=380;MinHeight=280;Width=Math.Min(440,normalWidth);Height=Math.Min(560,normalHeight);
    SetSearchVisible(false);
   } else {
    chatLocked=false;Topmost=false;MinWidth=490;MinHeight=390;Width=Math.Max(490,normalWidth);Height=Math.Max(390,normalHeight);
    if(!double.IsNaN(normalLeft))Left=normalLeft;if(!double.IsNaN(normalTop))Top=normalTop;WindowState=normalState;
   }
   ApplyLockVisuals();ApplySidebar();UpdateTitleFade();AnimateWindowEntry();
  }
  void ApplyLockVisuals() {
   foreach(string name in new[]{"ToggleSidebar","AppearanceButton","WindowButtons"})Find<FrameworkElement>(name).Visibility=chatLocked?Visibility.Collapsed:Visibility.Visible;
   Find<Image>("BrandLogo").Margin=new Thickness(14,0,10,0);
   Find<Grid>("ChatBody").Margin=chatLocked?new Thickness(12,0,12,12):new Thickness(20,4,20,16);
   root.RowDefinitions[0].Height=new GridLength(chatLocked?44:54);WindowChrome.GetWindowChrome(this).CaptionHeight=chatLocked?44:54;
   Find<System.Windows.Shapes.Path>("LockIcon").Data=Geometry.Parse(chatLocked?"M8,3 H16 M9,3 V10 L6,14 V15 H18 V14 L15,10 V3 M12,15 V22":"M8,3 H16 M9,3 V10 L6,14 V15 H18 V14 L15,10 V3 M12,15 V22");
   var button=Find<Button>("LockChat");button.ToolTip=chatLocked?"Sblocca · torna alla finestra normale":"Blocca · compatta e sempre in primo piano";
   System.Windows.Automation.AutomationProperties.SetName(button,chatLocked?"Sblocca chat":"Blocca chat in primo piano");SetButtonActive(button,chatLocked);
  }
  void UpdateTitleFade() {
   if(title==null)return;var view=Find<Border>("TitleViewport");double width=view.ActualWidth;
   if(width<=0)return;
   var text=new FormattedText(title.Text??"",CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,new Typeface(title.FontFamily,title.FontStyle,title.FontWeight,title.FontStretch),title.FontSize,Brushes.Black,VisualTreeHelper.GetDpi(title).PixelsPerDip);
   if(text.WidthIncludingTrailingWhitespace<=width){view.OpacityMask=null;return;}
   var fade=new LinearGradientBrush(Colors.Black,Colors.Transparent,new Point(Math.Max(0,width-24),0),new Point(width,0)){MappingMode=BrushMappingMode.Absolute};fade.Freeze();view.OpacityMask=fade;
  }
  void UpdateTimelineFade() {
   var timeline=Find<Grid>("TimelineViewport");
   if(desktopMode){double height=Math.Max(1,timeline.ActualHeight);var mask=new LinearGradientBrush();mask.StartPoint=new Point(0,0);mask.EndPoint=new Point(0,1);mask.GradientStops.Add(new GradientStop(Colors.Transparent,0));mask.GradientStops.Add(new GradientStop(Colors.Black,Math.Min(.3,64/height)));mask.GradientStops.Add(new GradientStop(Colors.Black,1));timeline.OpacityMask=mask;return;}
   if(!scrolled){timeline.OpacityMask=null;return;}
   if(timeline.OpacityMask==null){var fade=new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,0),new Point(0,20)){MappingMode=BrushMappingMode.Absolute};fade.Freeze();timeline.OpacityMask=fade;}
  }
  void ApplySidebar() {
   bool hidden=desktopMode||chatLocked||store.Data.SidebarCollapsed;
   double available=root.ActualWidth>0?root.ActualWidth:Width;
   double wanted=store.Data.SidebarWidth<172?172:store.Data.SidebarWidth;
   double width=Math.Min(Math.Min(320,wanted),Math.Max(172,available-340));
   root.ColumnDefinitions[0].Width=new GridLength(hidden?0:width);
   Find<Border>("Sidebar").Visibility=hidden?Visibility.Collapsed:Visibility.Visible;Find<Thumb>("SidebarResize").Visibility=hidden?Visibility.Collapsed:Visibility.Visible;
   SetButtonActive(Find<Button>("ToggleSidebar"),!hidden);
  }
 }
}
