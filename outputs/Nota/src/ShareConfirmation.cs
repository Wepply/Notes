using System;
namespace Nota {
 public enum SubmissionState {Confirmed,Submitted}
 public static class ShareConfirmation {
  public static SubmissionState Observe(Func<string> read,Action wait,int attempts){for(int i=0;i<attempts;i++){wait();string text;try{text=read();}catch(System.Windows.Automation.ElementNotAvailableException){continue;}catch(System.InvalidOperationException){continue;}catch(System.Runtime.InteropServices.COMException){continue;}catch(System.IO.IOException){continue;}if(text!=null&&string.IsNullOrWhiteSpace(text))return SubmissionState.Confirmed;}return SubmissionState.Submitted;}
 }
}
