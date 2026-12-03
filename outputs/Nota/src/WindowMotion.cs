using System;using System.Linq;using System.Collections.Generic;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;using System.Windows.Threading;
namespace Nota {
 public partial class MainWindow {
  Canvas motionOverlay;
  bool MotionActive {get{return (PresentationWindow.IsVisible||UiMotion.Testing)&&UiMotion.Enabled&&!store.Data.Appearance.ReduceMotion;}}
  static IEnumerable<DependencyObject> VisualChildren(DependencyObject root){for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){var child=VisualTreeHelper.GetChild(root,i);yield return child;foreach(var n in VisualChildren(child))yield return n;}}
  void InitializeMotion(){UiMotion.Register();motionOverlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};Grid.SetRowSpan(motionOverlay,2);Grid.SetColumnSpan(motionOverlay,2);Panel.SetZIndex(motionOverlay,100);root.Children.Add(motionOverlay);}
  FrameworkElement MessageHost(Entry note){var row=entries.ItemContainerGenerator.ContainerFromItem(note) as ListBoxItem;return row==null?null:VisualChildren(row).OfType<FrameworkElement>().FirstOrDefault(n=>n.Name=="MotionHost");}
  Point? MessagePosition(Entry note){if(!MotionActive)return null;var host=MessageHost(note);return host==null?(Point?)null:host.TranslatePoint(new Point(),root);}
  void AnimateMessage(Entry note,Point? previous,bool arrival=false,bool done=false){if(!MotionActive)return;Dispatcher.BeginInvoke(new Action(delegate{if(!MotionActive||!chat.Entries.Contains(note))return;entries.UpdateLayout();var host=MessageHost(note);if(host==null)return;var at=host.TranslatePoint(new Point(),root);double x=previous.HasValue?previous.Value.X-at.X:0,y=previous.HasValue?previous.Value.Y-at.Y:arrival?10:0;UiMotion.Enter(host,x,y,arrival ? .97 : done ? .985 : 1,arrival?180:done?160:220,arrival ? 0 : done ? .65 : 1);if(done){var action=VisualChildren(host).OfType<Button>().FirstOrDefault(b=>Convert.ToString(b.Tag)=="toggle");if(action!=null)UiMotion.Enter(action,0,0,.8,160,1);}}),DispatcherPriority.Loaded);}
  ListBoxItem ChatContainer(Chat value){return chats.ItemContainerGenerator.ContainerFromItem(value) as ListBoxItem??VisualChildren(chats).OfType<ListBoxItem>().FirstOrDefault(r=>r.DataContext==value);}
  Dictionary<string,Point> ChatPositions(){var result=new Dictionary<string,Point>();if(!MotionActive)return result;foreach(var c in store.Data.Chats){var row=ChatContainer(c);if(row!=null)result[c.Id]=row.TranslatePoint(new Point(),root);}return result;}
  void AnimateChatPositions(Dictionary<string,Point> before){if(!MotionActive||before.Count==0)return;Dispatcher.BeginInvoke(new Action(delegate{if(!MotionActive)return;chats.UpdateLayout();foreach(var c in store.Data.Chats){Point old;if(!before.TryGetValue(c.Id,out old))continue;var row=ChatContainer(c);if(row==null)continue;var at=row.TranslatePoint(new Point(),root);if(Math.Abs(old.Y-at.Y)>1)UiMotion.Enter(row,0,old.Y-at.Y,1,190,1);}}),DispatcherPriority.Loaded);}
  void AnimateSidebarToggle(){
   var body=Find<Grid>("ChatBody");var side=Find<Border>("Sidebar");bool closing=!store.Data.SidebarCollapsed;bool animate=MotionActive&&root.ActualWidth>0;Image snapshot=null,previousBody=null;
   if(motionOverlay!=null)motionOverlay.Children.Clear();
   if(animate){previousBody=MotionSnapshot(body);if(closing)snapshot=MotionSnapshot(side);}
   UiMotion.Settle(body);store.Data.SidebarCollapsed=closing;ApplySidebar();root.UpdateLayout();
   if(animate){UiMotion.Enter(body,0,0,1,180,0);if(previousBody!=null)FadeMotionSnapshot(previousBody,150);if(closing&&snapshot!=null){var move=new TranslateTransform();snapshot.RenderTransform=move;UiMotion.Animate(move,TranslateTransform.XProperty,0,-snapshot.Width,170);FadeMotionSnapshot(snapshot,170);}else if(!closing)UiMotion.Enter(side,-side.ActualWidth,0,1,210,0);}
   Save();
  }
  Image MotionSnapshot(FrameworkElement element){if(element.ActualWidth<=0||element.ActualHeight<=0)return null;var dpi=VisualTreeHelper.GetDpi(element);var visual=new DrawingVisual();using(var dc=visual.RenderOpen())dc.DrawRectangle(new VisualBrush(element){Stretch=Stretch.Fill},null,new Rect(0,0,element.ActualWidth,element.ActualHeight));var bitmap=new RenderTargetBitmap(Math.Max(1,(int)Math.Ceiling(element.ActualWidth*dpi.DpiScaleX)),Math.Max(1,(int)Math.Ceiling(element.ActualHeight*dpi.DpiScaleY)),dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);bitmap.Render(visual);bitmap.Freeze();var snapshot=new Image{Source=bitmap,Width=element.ActualWidth,Height=element.ActualHeight};var at=element.TranslatePoint(new Point(),root);Canvas.SetLeft(snapshot,at.X);Canvas.SetTop(snapshot,at.Y);motionOverlay.Children.Add(snapshot);return snapshot;}
  void FadeMotionSnapshot(Image image,int milliseconds){var fade=UiMotion.Animate(image,UIElement.OpacityProperty,1,0,milliseconds);fade.Completed+=delegate{motionOverlay.Children.Remove(image);};}
 }
}
