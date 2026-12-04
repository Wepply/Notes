using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Nota {
 public static class UiMotion {
  static bool registered;static bool? preferenceOverride=null;
  static readonly DependencyProperty SidebarColorProperty=DependencyProperty.RegisterAttached("SidebarColor",typeof(Color),typeof(UiMotion),new PropertyMetadata(Colors.Transparent));
  static readonly Dictionary<Tuple<DependencyObject,DependencyProperty>,AnimationClock> clocks=new Dictionary<Tuple<DependencyObject,DependencyProperty>,AnimationClock>();
  public static bool Enabled {get{return preferenceOverride??SystemParameters.ClientAreaAnimation;}}
  internal static bool Testing {get{return preferenceOverride==true;}}
  public static bool Allowed(FrameworkElement element){return Enabled&&!Equals(element.TryFindResource("ReduceMotion"),true);}
  public static DoubleAnimation Transition(double from,double to,int milliseconds){return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){EasingFunction=new QuarticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};}
  public static AnimationClock Animate(DependencyObject target,DependencyProperty property,double from,double to,int milliseconds){
   var key=Tuple.Create(target,property);Stop(target,property);target.SetCurrentValue(property,to);var clock=(AnimationClock)Transition(from,to,milliseconds).CreateClock(true);clocks[key]=clock;
   clock.Completed+=delegate{AnimationClock current;if(clocks.TryGetValue(key,out current)&&current==clock){Apply(target,property,null);target.SetCurrentValue(property,to);clocks.Remove(key);}};
   Apply(target,property,clock);return clock;
  }
  static void Apply(DependencyObject target,DependencyProperty property,AnimationClock clock){var ui=target as UIElement;if(ui!=null)ui.ApplyAnimationClock(property,clock,HandoffBehavior.SnapshotAndReplace);else ((Animatable)target).ApplyAnimationClock(property,clock,HandoffBehavior.SnapshotAndReplace);}
  public static void Stop(DependencyObject target,DependencyProperty property){clocks.Remove(Tuple.Create(target,property));Apply(target,property,null);}
  public static void Settle(FrameworkElement element){Stop(element,UIElement.OpacityProperty);element.Opacity=1;element.RenderTransform=Transform.Identity;}
  public static void Enter(FrameworkElement element,double x,double y,double scale,int milliseconds,double fromOpacity=0){
   if(!Allowed(element)){Settle(element);return;}var transforms=new TransformGroup();var sizing=new ScaleTransform(1,1);var move=new TranslateTransform();transforms.Children.Add(sizing);transforms.Children.Add(move);element.RenderTransformOrigin=new Point(0.5,0.5);element.RenderTransform=transforms;
   Animate(move,TranslateTransform.XProperty,x,0,milliseconds);Animate(move,TranslateTransform.YProperty,y,0,milliseconds);Animate(sizing,ScaleTransform.ScaleXProperty,scale,1,milliseconds);Animate(sizing,ScaleTransform.ScaleYProperty,scale,1,milliseconds);Animate(element,UIElement.OpacityProperty,fromOpacity,1,Math.Min(120,milliseconds));
  }
  public static void Exit(FrameworkElement element,Action complete){if(!Allowed(element)){complete();return;}var move=new TranslateTransform();element.RenderTransform=move;Animate(move,TranslateTransform.YProperty,0,4,100);var fade=Animate(element,UIElement.OpacityProperty,element.Opacity,0,100);fade.Completed+=delegate{complete();};}
  public static void Register(){if(registered)return;registered=true;
   EventManager.RegisterClassHandler(typeof(ListBoxItem),Mouse.MouseEnterEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){SidebarState(sender as ListBoxItem);}));
   EventManager.RegisterClassHandler(typeof(ListBoxItem),Mouse.MouseLeaveEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){SidebarState(sender as ListBoxItem);}));
   EventManager.RegisterClassHandler(typeof(ListBoxItem),ListBoxItem.SelectedEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){SidebarState(sender as ListBoxItem);}));
   EventManager.RegisterClassHandler(typeof(ListBoxItem),ListBoxItem.UnselectedEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){SidebarState(sender as ListBoxItem);}));
   EventManager.RegisterClassHandler(typeof(Border),FrameworkElement.LoadedEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){var b=sender as Border;if(b==null||e.OriginalSource!=b||(b.Name!="Actions"&&b.Name!="ShareManyFlyout")||Equals(b.Tag,"motion-watched"))return;b.Tag="motion-watched";b.IsVisibleChanged+=delegate{if(b.IsVisible&&Allowed(b))Enter(b,0,3,.98,120);};}));
   EventManager.RegisterClassHandler(typeof(ButtonBase),Mouse.MouseEnterEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){Hover(sender as ButtonBase,true);}));
   EventManager.RegisterClassHandler(typeof(ButtonBase),Mouse.MouseLeaveEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){Hover(sender as ButtonBase,false);}));
   EventManager.RegisterClassHandler(typeof(ButtonBase),UIElement.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler(delegate(object sender,MouseButtonEventArgs e){Press(sender as ButtonBase,.96,65);}),true);
   EventManager.RegisterClassHandler(typeof(ButtonBase),UIElement.PreviewMouseLeftButtonUpEvent,new MouseButtonEventHandler(delegate(object sender,MouseButtonEventArgs e){Press(sender as ButtonBase,1,120);}),true);
   EventManager.RegisterClassHandler(typeof(ButtonBase),Mouse.LostMouseCaptureEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){Press(sender as ButtonBase,1,120);ResetHover(sender as ButtonBase);}),true);
   EventManager.RegisterClassHandler(typeof(ButtonBase),FrameworkElement.UnloadedEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){ResetHover(sender as ButtonBase);}),true);
   EventManager.RegisterClassHandler(typeof(ButtonBase),ButtonBase.ClickEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){var b=sender as ButtonBase;if(b!=null)b.Dispatcher.BeginInvoke(new Action(()=>ResetHover(b)),System.Windows.Threading.DispatcherPriority.Input);if(b==null||!b.IsVisible||!Allowed(b))return;var current=b.RenderTransform as ScaleTransform;if(current!=null&&current.HasAnimatedProperties)return;var scale=new ScaleTransform(1,1);b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=scale;Animate(scale,ScaleTransform.ScaleXProperty,.95,1,140);Animate(scale,ScaleTransform.ScaleYProperty,.95,1,140);}),true);
  }
  static void Press(ButtonBase b,double target,int milliseconds){if(b==null||!b.IsVisible||!b.IsEnabled||!Allowed(b))return;var scale=b.RenderTransform as ScaleTransform;if(scale==null){scale=new ScaleTransform(1,1);b.RenderTransformOrigin=new Point(.5,.5);b.RenderTransform=scale;}Animate(scale,ScaleTransform.ScaleXProperty,scale.ScaleX,target,milliseconds);Animate(scale,ScaleTransform.ScaleYProperty,scale.ScaleY,target,milliseconds);}
  static void SidebarState(ListBoxItem row){
   if(row==null||!(row.DataContext is Chat)||row.Template==null||!Allowed(row))return;
   var border=row.Template.FindName("B",row) as Border;if(border==null)return;
   var current=border.ReadLocalValue(Border.BackgroundProperty) as SolidColorBrush;var target=row.IsSelected?row.TryFindResource("SidebarSelection") as SolidColorBrush:row.IsMouseOver?row.TryFindResource("SidebarHover") as SolidColorBrush:Brushes.Transparent;
   if(target==null)return;var brush=new SolidColorBrush(current==null?(Color)border.GetValue(SidebarColorProperty):current.Color);border.SetValue(SidebarColorProperty,target.Color);border.Background=brush;
   var animation=ColorTransition(brush.Color,target.Color,130);
   animation.Completed+=delegate{if(ReferenceEquals(border.Background,brush))border.ClearValue(Border.BackgroundProperty);};brush.BeginAnimation(SolidColorBrush.ColorProperty,animation);
  }
  public static void ResetHover(ButtonBase button){
   if(button==null||button.Template==null)return;
   var border=(button.Template.FindName("B",button)??button.Template.FindName("Round",button)??button.Template.FindName("ButtonBody",button)) as Border;
   // Remove only the temporary paint; the template keeps the actual selected state.
   if(border!=null)border.ClearValue(Border.BackgroundProperty);
  }
  static void Hover(ButtonBase button,bool over){if(button==null)return;if(!button.IsVisible||!button.IsEnabled){if(!over)ResetHover(button);return;}var template=button.Template;if(template==null)return;var border=(template.FindName("B",button)??template.FindName("Round",button)??template.FindName("ButtonBody",button)) as Border;if(border==null)return;var background=button.Background as SolidColorBrush;Color baseColor=background==null?Colors.Transparent:background.Color;var current=border.Background as SolidColorBrush;Color from=current==null?baseColor:current.Color;
   if(Equals(button.Tag,"image")||Equals(button.Tag,"goquote")||Equals(button.Tag,"desktop-orb"))return;
   var hover=button.TryFindResource("Hover") as SolidColorBrush;Color to=over?(baseColor.A==0?(hover==null?baseColor:hover.Color):Blend(baseColor,(button.Foreground as SolidColorBrush??Brushes.White).Color,.045)):baseColor;
   if(!Allowed(button)){border.Background=new SolidColorBrush(to);if(!over)border.SetBinding(Border.BackgroundProperty,new Binding("Background"){Source=button});return;}
   var brush=new SolidColorBrush(from);border.Background=brush;var animation=ColorTransition(from,to,over?110:90);animation.Completed+=delegate{if(!over&&ReferenceEquals(border.Background,brush))border.SetBinding(Border.BackgroundProperty,new Binding("Background"){Source=button});};brush.BeginAnimation(SolidColorBrush.ColorProperty,animation);
  }
  public static ColorAnimation ColorTransition(Color from,Color to,int milliseconds){
   // Transparent is transparent WHITE in WPF. Interpolating its RGB towards a
   // dark surface causes a bright flash halfway through the fade.
   if(from.A==0)from=Color.FromArgb(0,to.R,to.G,to.B);
   if(to.A==0)to=Color.FromArgb(0,from.R,from.G,from.B);
   return new ColorAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
  }
  static Color Blend(Color a,Color b,double t){return Color.FromArgb(a.A,(byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));}
 }
}
