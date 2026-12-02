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
  [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
  [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr h,ref MonitorInfo info);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
 }
}
