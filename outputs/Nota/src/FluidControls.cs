using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Nota {
 // Measure the natural content independently of the animated frame. Text stays at
 // its real size while the composer gently makes room for another line or a quote.
 public class ComposerFrame : Border {
  public static readonly DependencyProperty RevealHeightProperty=DependencyProperty.Register("RevealHeight",typeof(double),typeof(ComposerFrame),new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsMeasure));
  double targetHeight;bool initialized;
  protected override Size MeasureOverride(Size constraint){
   Size natural=base.MeasureOverride(new Size(constraint.Width,double.PositiveInfinity));
   bool animate=initialized&&(IsVisible||UiMotion.Testing)&&UiMotion.Allowed(this);
   if(Math.Abs(natural.Height-targetHeight)>.5||!initialized){
    double previous=(double)GetValue(RevealHeightProperty);targetHeight=natural.Height;
    if(animate)UiMotion.Animate(this,RevealHeightProperty,previous,targetHeight,160);
    else {UiMotion.Stop(this,RevealHeightProperty);SetCurrentValue(RevealHeightProperty,targetHeight);}
   }
   initialized=true;
   return new Size(natural.Width,Math.Min(constraint.Height,(double)GetValue(RevealHeightProperty)));
  }
 }
 // A small grace period lets the pointer cross the gap to the toolbar without
 // making it disappear. Timers exist only for realized rows and stop on unload.
 public static class HoverIntent {
  public static readonly DependencyProperty EnabledProperty=DependencyProperty.RegisterAttached("Enabled",typeof(bool),typeof(HoverIntent),new PropertyMetadata(false,Enable));
  public static readonly DependencyProperty IsActiveProperty=DependencyProperty.RegisterAttached("IsActive",typeof(bool),typeof(HoverIntent),new PropertyMetadata(false));
  static readonly DependencyProperty StateProperty=DependencyProperty.RegisterAttached("State",typeof(State),typeof(HoverIntent));
  public static void SetEnabled(DependencyObject d,bool value){d.SetValue(EnabledProperty,value);}
  public static bool GetEnabled(DependencyObject d){return (bool)d.GetValue(EnabledProperty);}
  public static bool GetIsActive(DependencyObject d){return (bool)d.GetValue(IsActiveProperty);}
  public static void SetIsActive(DependencyObject d,bool value){d.SetValue(IsActiveProperty,value);}
  static void Enable(DependencyObject d,DependencyPropertyChangedEventArgs e){var host=d as FrameworkElement;if(host==null||!(bool)e.NewValue||host.GetValue(StateProperty)!=null)return;host.SetValue(StateProperty,new State(host));}
  sealed class State {
   readonly FrameworkElement host;readonly DispatcherTimer timer;bool showing;
   public State(FrameworkElement element){host=element;timer=new DispatcherTimer(DispatcherPriority.Input,host.Dispatcher);timer.Tick+=Tick;host.MouseEnter+=Enter;host.MouseLeave+=Leave;host.IsKeyboardFocusWithinChanged+=Focus;host.Unloaded+=Reset;host.DataContextChanged+=delegate{Stop();};}
   void Enter(object sender,MouseEventArgs e){Schedule(true);}
   void Leave(object sender,MouseEventArgs e){Schedule(false);}
   void Focus(object sender,DependencyPropertyChangedEventArgs e){if(host.IsKeyboardFocusWithin){timer.Stop();SetIsActive(host,true);}else if(!host.IsMouseOver)Schedule(false);}
   void Reset(object sender,RoutedEventArgs e){Stop();}
   void Stop(){timer.Stop();SetIsActive(host,false);}
   void Schedule(bool show){timer.Stop();showing=show;timer.Interval=TimeSpan.FromMilliseconds(show?65:150);timer.Start();}
   void Tick(object sender,EventArgs e){timer.Stop();SetIsActive(host,showing||host.IsKeyboardFocusWithin);}
  }
 }
}
