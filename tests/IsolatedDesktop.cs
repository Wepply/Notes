using System;using System.IO;using System.Text;using System.Runtime.InteropServices;
class IsolatedDesktop {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Startup{public int cb;public string reserved,desktop,title;public int x,y,width,height,xChars,yChars,fill,flags;public short show,reserved2;public IntPtr reservedPtr,input,output,error;}
 [StructLayout(LayoutKind.Sequential)]struct ProcessInfo{public IntPtr process,thread;public int id,threadId;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr security);
 [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr desktop);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcess(string app,StringBuilder cmd,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr environment,string directory,ref Startup startup,out ProcessInfo info);
 [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint ms);
 [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr handle,out uint code);
 [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr handle,uint code);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
 static int Main(string[] args){if(args.Length!=1)return 2;var program=Path.GetFullPath(args[0]);string name="Nota-QA-"+Guid.NewGuid().ToString("N");var desktop=CreateDesktop(name,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);if(desktop==IntPtr.Zero){Console.Error.WriteLine("CreateDesktop: "+Marshal.GetLastWin32Error());return 2;}ProcessInfo info=new ProcessInfo();try{var startup=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop=name,flags=1,show=0};if(!CreateProcess(program,new StringBuilder("\""+program+"\""),IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,Path.GetDirectoryName(program),ref startup,out info))throw new Exception("CreateProcess: "+Marshal.GetLastWin32Error());if(WaitForSingleObject(info.process,20000)!=0){TerminateProcess(info.process,3);throw new Exception("Test isolato oltre il tempo massimo");}uint code;GetExitCodeProcess(info.process,out code);return (int)code;}catch(Exception e){Console.Error.WriteLine(e.Message);return 2;}finally{if(info.thread!=IntPtr.Zero)CloseHandle(info.thread);if(info.process!=IntPtr.Zero)CloseHandle(info.process);CloseDesktop(desktop);}}
}
