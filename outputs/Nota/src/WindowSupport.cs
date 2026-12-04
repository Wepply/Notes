using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Nota {
 public static class WindowSupport {
  [StructLayout(LayoutKind.Sequential)] struct PointI {public int X,Y;}
  [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
  [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public int Size;public Rect Monitor,Work;public int Flags;}
  [StructLayout(LayoutKind.Sequential)] struct MinMax {public PointI Reserved,MaxSize,MaxPosition,MinTrackSize,MaxTrackSize;}
  public static void Attach(Window window) {
   window.SourceInitialized+=delegate {
    int rounded=2;try{DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,33,ref rounded,4);}catch{}
    HwndSource.FromHwnd(new WindowInteropHelper(window).Handle).AddHook(delegate(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled) {
     if(msg==0x2e0||msg==0x7e||msg==0x1a)window.Dispatcher.BeginInvoke(new Action(delegate{window.InvalidateMeasure();window.InvalidateVisual();}),System.Windows.Threading.DispatcherPriority.Loaded);
     if(msg==0x24) {
      var monitor=MonitorFromWindow(h,2);var info=new MonitorInfo {Size=Marshal.SizeOf(typeof(MonitorInfo))};
      if(GetMonitorInfo(monitor,ref info)) {
       var limits=(MinMax)Marshal.PtrToStructure(l,typeof(MinMax));
       limits.MaxPosition.X=info.Work.Left-info.Monitor.Left;limits.MaxPosition.Y=info.Work.Top-info.Monitor.Top;
       limits.MaxSize.X=info.Work.Right-info.Work.Left;limits.MaxSize.Y=info.Work.Bottom-info.Work.Top;
       var source=PresentationSource.FromVisual(window);var scale=source==null?System.Windows.Media.Matrix.Identity:source.CompositionTarget.TransformToDevice;
       limits.MinTrackSize.X=(int)Math.Ceiling(window.MinWidth*scale.M11);limits.MinTrackSize.Y=(int)Math.Ceiling(window.MinHeight*scale.M22);
       Marshal.StructureToPtr(limits,l,false);handled=true;
      }
     }
     return IntPtr.Zero;
    });
   };
  }
  public static void Foreground(Window window) {
   var h=new WindowInteropHelper(window).Handle;
   window.Activate();
   if(!SetForegroundWindow(h)) {
    // Briefly change Z order only when Windows declined activation. Never leave the app pinned.
    bool pinned=window.Topmost;window.Topmost=true;window.Topmost=pinned;window.Activate();SetForegroundWindow(h);
   }
  }
  public static void FocusInput(Window window){
   var h=new WindowInteropHelper(window).Handle;
   // Called only for an explicit focus request (or its still-active continuation).
   // SetForegroundWindow can reveal a layered window without restoring its input.
   if(h!=IntPtr.Zero){if(GetActiveWindow()!=h)SetActiveWindow(h);if(GetFocus()!=h)SetFocus(h);}
  }
  public static System.Windows.Rect DesktopBounds(System.Windows.Rect work,double scale){return DesktopBounds(work,scale,400,1);}
  public static System.Windows.Rect DesktopBounds(System.Windows.Rect work,double scale,double desiredWidth,double position,double desiredHeight=360){
   double gap=Math.Min(12*scale,Math.Min(work.Width,work.Height)/4);
   double width=Math.Min(Math.Max(320,Math.Min(720,desiredWidth))*scale,work.Width-gap*2),height=Math.Min(Math.Max(360,desiredHeight)*scale,work.Height-gap*2);
   return new System.Windows.Rect(work.Left+gap+(work.Width-gap*2-width)*Math.Max(0,Math.Min(1,position)),work.Bottom-gap-height,width,height);
  }
  static System.Windows.Rect WorkArea(Window reference,out double scale){
   var monitor=MonitorFromWindow(new WindowInteropHelper(reference).Handle,2);var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
   scale=1;uint x,y;try{uint dpi=GetDpiForWindow(new WindowInteropHelper(reference).Handle);if(dpi>0)scale=dpi/96.0;else if(GetDpiForMonitor(monitor,0,out x,out y)==0)scale=x/96.0;}catch(EntryPointNotFoundException){try{if(GetDpiForMonitor(monitor,0,out x,out y)==0)scale=x/96.0;}catch{}}catch(DllNotFoundException){}
   if(GetMonitorInfo(monitor,ref info))return new System.Windows.Rect(info.Work.Left,info.Work.Top,info.Work.Right-info.Work.Left,info.Work.Bottom-info.Work.Top);
   return SystemParameters.WorkArea;
  }
  public static double AvailableDesktopHeight(Window reference){double scale;return WorkArea(reference,out scale).Height/scale;}
  public static void DockAboveTaskbar(Window window,Window reference,double width=400,double position=1,double height=360){
   double scale;var work=WorkArea(reference,out scale);var bounds=DesktopBounds(work,scale,width,position,height);
   SetWindowPos(new WindowInteropHelper(window).Handle,new IntPtr(-1),(int)Math.Round(bounds.X),(int)Math.Round(bounds.Y),(int)Math.Round(bounds.Width),(int)Math.Round(bounds.Height),0x10);
  }
  public static void CenterWithinWorkArea(Window window,Window owner){
   double scale;var work=WorkArea(owner,out scale);Rect rect;var h=new WindowInteropHelper(window).Handle;
   if(h==IntPtr.Zero||!GetWindowRect(new WindowInteropHelper(owner).Handle,out rect))return;
   double width=Math.Min(window.Width*scale,work.Width-16),height=Math.Min(window.Height*scale,work.Height-16);
   double x=Math.Max(work.Left+8,Math.Min(work.Right-width-8,(rect.Left+rect.Right-width)/2));
   double y=Math.Max(work.Top+8,Math.Min(work.Bottom-height-8,(rect.Top+rect.Bottom-height)/2));
   SetWindowPos(h,IntPtr.Zero,(int)Math.Round(x),(int)Math.Round(y),(int)Math.Round(width),(int)Math.Round(height),0x14);
  }
  [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
  [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
  [DllImport("user32.dll")] static extern IntPtr SetActiveWindow(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr GetFocus();
  [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr h);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect rect);
  [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint x,out uint y);
  [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr window);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
 }
}
