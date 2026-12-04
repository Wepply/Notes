using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Nota {
 public partial class MainWindow {
  Window desktopWindow;
  bool desktopMode,desktopHover,desktopFocus;
  int desktopInteractions,desktopFocusRequest;
  DispatcherTimer desktopFadeTimer;
  Window PresentationWindow {get{return desktopMode&&desktopWindow!=null?desktopWindow:this;}}
  public bool IsDesktopMode {get{return desktopMode;}}

  void InitializeDesktopMode(){
   desktopFadeTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
   desktopFadeTimer.Tick+=delegate{desktopFadeTimer.Stop();EvaluateDesktopVisibility();};
   Find<Button>("DesktopMode").Click+=delegate{EnterDesktopMode(true);};
   Find<Button>("RestoreDesktop").Click+=delegate{ExitDesktopMode(true);};
   Find<Button>("DesktopOptions").Click+=delegate{OpenDesktopMenu(BuildDesktopMenu());};
   root.MouseEnter+=delegate{SetDesktopHover(true);};root.MouseLeave+=delegate{SetDesktopHover(false);};
   composer.GotKeyboardFocus+=delegate{if(desktopMode){desktopFocus=true;SetDesktopRevealed(true);}};
  }
  void EnterDesktopMode(bool show){
   if(desktopMode){if(show)FocusDesktop(true);return;}
   if(!SafeSaveDraft())return;
   if(chatLocked)ToggleChatLock();
   var position=CaptureReadingPosition();
   desktopWindow=new Window{Title="Nota · Desktop",WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,ShowActivated=false,Topmost=true,Width=400,Height=360,FontFamily=FontFamily,FontSize=FontSize,Icon=Icon,WindowStartupLocation=WindowStartupLocation.Manual,AllowDrop=true};
   desktopWindow.PreviewKeyDown+=WindowKey;
   desktopWindow.PreviewDragOver+=ImageDragOver;desktopWindow.Drop+=ImageDrop;
   desktopWindow.Activated+=delegate{desktopFocus=true;SetDesktopRevealed(true);};
   desktopWindow.Deactivated+=delegate{desktopFocus=false;ScheduleDesktopFade();};
   desktopWindow.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(desktopMode&&!quitting){e.Cancel=true;Dispatcher.BeginInvoke(new Action(()=>ExitDesktopMode(show)));}};
   desktopWindow.SourceInitialized+=delegate{
    var source=HwndSource.FromHwnd(new WindowInteropHelper(desktopWindow).Handle);
    source.AddHook(delegate(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
     if(msg==0x7e||msg==0x1a||msg==0x2e0)Dispatcher.BeginInvoke(new Action(PositionDesktop),DispatcherPriority.Loaded);
     return IntPtr.Zero;
    });PositionDesktop();
   };
   desktopMode=true;desktopHover=false;desktopFocus=false;
   if(motionOverlay!=null)motionOverlay.Children.Clear();UiMotion.Settle(Find<Grid>("ChatBody"));
   Content=null;desktopWindow.Content=root;ApplyDesktopLayout();ApplyDesktopAppearance();
   if(show){Hide();desktopWindow.Show();PositionDesktop();}
   QueueReadingPosition(position.Bottom?new ReadingPosition{Bottom=true}:position);
   SetDesktopRevealed(true);if(MotionActive)UiMotion.Enter(Find<Border>("ComposerArea"),0,16,.97,200);ScheduleDesktopFade();
  }
  void ExitDesktopMode(bool show){
   if(!desktopMode)return;var position=CaptureReadingPosition();desktopFadeTimer.Stop();ReleaseShareManager();
   ResetDesktopOrb();var previous=desktopWindow;desktopMode=false;desktopWindow=null;desktopHover=false;desktopFocus=false;desktopInteractions=0;
   previous.Content=null;Content=root;
   root.SetResourceReference(Panel.BackgroundProperty,"AppBg");Find<Grid>("WindowHeader").Visibility=Visibility.Visible;
   Find<Grid>("ChatBody").Background=null;
   Find<Button>("CollapseDesktop").Visibility=Visibility.Collapsed;Find<Button>("RestoreDesktop").Visibility=Visibility.Collapsed;Find<Button>("DesktopOptions").Visibility=Visibility.Collapsed;
   composer.MaxHeight=145;Find<ScrollViewer>("PendingImagesViewport").MaxHeight=144;
   entries.VerticalAlignment=VerticalAlignment.Stretch;
   Grid.SetRow(Find<Border>("SelectionArea"),4);
   foreach(string name in DesktopFadingParts){var element=Find<FrameworkElement>(name);UiMotion.Settle(element);element.IsHitTestVisible=true;if(name=="FeedbackArea")element.Visibility=Visibility.Visible;}
   UiMotion.Settle(Find<Border>("ComposerArea"));Find<Border>("ComposerArea").SetResourceReference(Border.BackgroundProperty,"ComposerBg");
   Find<Border>("ComposerArea").Visibility=selecting?Visibility.Collapsed:Visibility.Visible;
   Find<Grid>("TimelineViewport").OpacityMask=null;ApplyLockVisuals();ApplySidebar();UpdateTimelineFade();previous.Close();
   QueueReadingPosition(position);
   if(show)ShowWindow();
  }
  static readonly string[] DesktopFadingParts={"TimelineViewport","PinnedMessages","Search","SelectionArea","FeedbackArea"};
  void ApplyDesktopLayout(){
   if(!desktopMode)return;
   root.Background=null;root.RowDefinitions[0].Height=new GridLength(0);Find<Grid>("WindowHeader").Visibility=Visibility.Collapsed;
   Find<Grid>("ChatBody").Margin=new Thickness(8,0,8,2);
   Find<Button>("CollapseDesktop").Visibility=Visibility.Visible;Find<Button>("RestoreDesktop").Visibility=Visibility.Visible;Find<Button>("DesktopOptions").Visibility=Visibility.Visible;
   composer.MaxHeight=90;Find<ScrollViewer>("PendingImagesViewport").MaxHeight=60;
   entries.VerticalAlignment=VerticalAlignment.Bottom;
   Grid.SetRow(Find<Border>("SelectionArea"),4);Find<Border>("ComposerArea").Visibility=Visibility.Visible;
   ApplySidebar();
  }
  void ApplyDesktopAppearance(){
   if(!desktopMode||desktopWindow==null)return;
   desktopWindow.FontFamily=FontFamily;desktopWindow.Foreground=Foreground;desktopWindow.Icon=Icon;
   var color=((SolidColorBrush)root.Resources["ComposerBg"]).Color;color.A=236;
   Find<Border>("ComposerArea").Background=new SolidColorBrush(color);
   PositionDesktop();
  }
  void PositionDesktop(){PositionDesktopOrb();if(desktopMode&&desktopWindow!=null&&new WindowInteropHelper(desktopWindow).Handle!=IntPtr.Zero)WindowSupport.DockAboveTaskbar(desktopWindow,this,store.Data.Appearance.DesktopWidth,store.Data.Appearance.DesktopPosition,store.Data.Appearance.DesktopHeight);}
  void SetDesktopHover(bool over){if(!desktopMode||desktopCollapsed)return;desktopHover=over;if(over)SetDesktopRevealed(true);else ScheduleDesktopFade();}
  void ScheduleDesktopFade(){if(!desktopMode||desktopCollapsed)return;desktopFadeTimer.Stop();desktopFadeTimer.Start();}
  void EvaluateDesktopVisibility(){if(desktopMode)SetDesktopRevealed(desktopHover||desktopFocus||desktopInteractions>0);}
  void SetDesktopRevealed(bool reveal){
   if(!desktopMode||desktopCollapsed)return;bool changed=desktopRevealed!=reveal;desktopRevealed=reveal;desktopFadeTimer.Stop();if(reveal&&passivePreview!=null){previewRevision++;previewTimer.Stop();passivePreview.Visibility=Visibility.Collapsed;}
   // Alpha 1 keeps the gaps between bubbles hoverable while revealed. At rest
   // those pixels become fully transparent and let clicks reach the desktop.
   Find<Grid>("ChatBody").Background=reveal?new SolidColorBrush(Color.FromArgb(1,0,0,0)):null;
   foreach(string name in DesktopFadingParts){var element=Find<FrameworkElement>(name);element.IsHitTestVisible=reveal;if(name=="FeedbackArea")element.Visibility=reveal?Visibility.Visible:Visibility.Collapsed;DesktopOpacity(element,reveal?1:0);}
   DesktopOpacity(Find<Border>("ComposerArea"),reveal?1:.68);
   if(changed){var timeline=Find<Grid>("TimelineViewport");var move=new TranslateTransform();timeline.RenderTransform=move;if(MotionActive)UiMotion.Animate(move,TranslateTransform.YProperty,reveal?36:0,reveal?0:14,reveal?240:120);else move.Y=0;}
   UpdateTimelineFade();
  }
  void DesktopOpacity(FrameworkElement element,double opacity){if(MotionActive)UiMotion.Animate(element,UIElement.OpacityProperty,element.Opacity,opacity,100);else{UiMotion.Stop(element,UIElement.OpacityProperty);element.Opacity=opacity;}}
  void FocusDesktop(bool activate){
   if(!desktopMode)return;if(desktopCollapsed){ExpandDesktopOrb(false);}desktopFocus=true;SetDesktopRevealed(true);
   var dialog=desktopWindow.OwnedWindows.Cast<Window>().FirstOrDefault(w=>w.IsVisible);
   if(activate)ActivateDesktopWindow(dialog??desktopWindow);
  }
  protected virtual void ActivateDesktopWindow(Window window){
   if(!window.IsVisible)window.Show();WindowSupport.Foreground(window);if(window!=desktopWindow)return;
   // Native activation and WPF focus restoration can finish after Foreground returns.
   // Set both the logical focus of the new window and keyboard focus after that work.
   int request=++desktopFocusRequest;
   WindowSupport.FocusInput(window);FocusManager.SetFocusedElement(window,composer);Keyboard.Focus(composer);
   Action focus=delegate{if(request!=desktopFocusRequest||!desktopMode||desktopWindow!=window||!window.IsActive||!composer.IsVisible||window.OwnedWindows.Cast<Window>().Any(d=>d.IsVisible))return;WindowSupport.FocusInput(window);FocusManager.SetFocusedElement(window,composer);Keyboard.Focus(composer);};
   Dispatcher.BeginInvoke(focus,DispatcherPriority.Input);
  }
  void RestDesktop(){desktopFocusRequest++;desktopFocus=false;desktopHover=false;Keyboard.ClearFocus();SetDesktopRevealed(false);SafeSaveDraft();}
  void HoldDesktop(bool hold){if(!desktopMode)return;desktopInteractions=Math.Max(0,desktopInteractions+(hold?1:-1));if(hold)SetDesktopRevealed(true);else ScheduleDesktopFade();}
  void OpenDesktopMenu(ContextMenu menu){menu.PlacementTarget=Find<Button>("DesktopOptions");menu.Placement=PlacementMode.Top;menu.IsOpen=true;}
  ContextMenu BuildDesktopMenu(){
   var menu=CreateMenu();
   AddDesktopAction(menu,"Chat · "+chat.Name,"chat",delegate{OpenDesktopMenu(BuildDesktopChats());});
   AddDesktopAction(menu,L.T("Search chat"),"search",delegate{SetSearchVisible(true);});
   AddDesktopAction(menu,L.T("Settings"),"settings",ShowAppearance);
   AddDesktopAction(menu,L.T("Chat options"),"more",delegate{OpenDesktopMenu(BuildChatMenu());});
   menu.Items.Add(new Separator());AddDesktopAction(menu,L.T("Return to window"),"restore",delegate{ExitDesktopMode(true);});
   return menu;
  }
  ContextMenu BuildDesktopChats(){
   var menu=CreateMenu();foreach(var c in store.Data.Chats.Where(c=>!store.Data.Preferences.OnlyOnlineChats||!c.IsPerson||c.Online).OrderByDescending(c=>c.Pinned)){var target=c;AddDesktopAction(menu,(c==chat?"✓  ":"")+c.Name,c.Pinned?"pin":"chat",delegate{Switch(target);});((MenuItem)menu.Items[menu.Items.Count-1]).Header=NotificationHeader((c==chat?"✓  ":"")+c.Name,c.UnreadCount);}
   menu.Items.Add(new Separator());AddDesktopAction(menu,L.T("New chat…"),"edit",NewChat);return menu;
  }
  void AddDesktopAction(ContextMenu menu,string label,string icon,Action action){var item=new MenuItem{Header=NotificationHeader(label,icon=="chat"?store.Data.Chats.Where(c=>c!=chat).Sum(c=>c.UnreadCount):0),ToolTip=label,Icon=MenuIcon(icon)};item.Click+=delegate{action();};menu.Items.Add(item);}
 }
}
