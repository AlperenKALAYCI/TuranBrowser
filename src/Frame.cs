using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace Turan {
 partial class Browser {
  readonly DispatcherTimer monitor = new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(3)};
  static void CustomFrame(Window win,bool resizable){
   WindowChrome.SetWindowChrome(win,new WindowChrome{
    CaptionHeight=resizable?40:46,ResizeBorderThickness=new Thickness(resizable?6:0),
    GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false
   });
  }
  void InstallFrame(){
   CustomFrame(w,true);
   foreach(string id in new[]{"Minimize","Maximize","Quit","AllTabs","NewTab"})
    WindowChrome.SetIsHitTestVisibleInChrome(Btn(id),true);
   On("Minimize",()=>w.WindowState=WindowState.Minimized);
   On("Maximize",()=>w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized);
   On("Quit",w.Close);
   w.StateChanged+=(s,e)=>{
    bool full=w.WindowState==WindowState.Maximized;
    var btn=Btn("Maximize");
    btn.Content=full?"\uE923":"\uE922";btn.ToolTip=full?"Önceki boyuta dön":"Ekranı kapla";
    AutomationProperties.SetName(btn,(string)btn.ToolTip);
    if(w.WindowState==WindowState.Minimized)monitor.Stop();
    else{SampleMemory();monitor.Start();}
   };
   monitor.Tick+=(s,e)=>SampleMemory();
   w.Loaded+=(s,e)=>{SampleMemory();if(w.WindowState!=WindowState.Minimized)monitor.Start();};
   w.Closed+=(s,e)=>monitor.Stop();
  }
  [StructLayout(LayoutKind.Sequential)]
  struct PhysicalMemory{
   public uint Length,Load;
   public ulong Total,Available,PageTotal,PageFree,VirtualTotal,VirtualFree,ExtendedFree;
  }
  [StructLayout(LayoutKind.Sequential)]
  struct Usage{
   public uint Size,Faults;
   public UIntPtr Peak,WorkingSet,PeakPaged,Paged,PeakNonPaged,NonPaged,PageFile,PeakPageFile;
  }
  [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref PhysicalMemory status);
  [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int id);
  [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(SafeProcessHandle process,out Usage info,uint size);
  [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
  int measuredProcesses;
  ulong measuredBytes;
  static string Amount(ulong bytes)=>bytes>=1073741824? (bytes/1073741824.0).ToString("0.00")+" GiB":(bytes/1048576.0).ToString("0")+" MiB";
  void SampleMemory(){
   if(closing)return;
   var ids=new HashSet<int>{GetCurrentProcessId()};
   bool partial=false;
   if(environment?.Status==System.Threading.Tasks.TaskStatus.RanToCompletion){
    try{foreach(var info in environment.Result.GetProcessInfos())if(info.ProcessId>0)ids.Add(info.ProcessId);}
    catch(COMException){partial=true;}catch(InvalidOperationException){partial=true;}catch(NotImplementedException){partial=true;}
   }
   ulong bytes=0;int count=0;
   foreach(int id in ids){
    using(var process=OpenProcess(0x1000,false,id)){
     if(!process.IsInvalid&&K32GetProcessMemoryInfo(process,out var mem,(uint)Marshal.SizeOf(typeof(Usage)))){
      bytes+=mem.WorkingSet.ToUInt64();count++;
     }else partial=true;
    }
   }
   measuredBytes=bytes;measuredProcesses=count;
   Txt("AppRam").Text=count==0?"—":(partial?"≈ ":"")+Amount(bytes);
   var physical=new PhysicalMemory{Length=(uint)Marshal.SizeOf(typeof(PhysicalMemory))};
   bool ok=GlobalMemoryStatusEx(ref physical)&&physical.Total>0;
   double pct=ok?Math.Max(0,Math.Min(100,100.0*(1.0-physical.Available/(double)physical.Total))):0;
   var fill=Get<Border>("RamFill");fill.Width=pct*0.98;
   fill.Background=Txt("RamPercent").Foreground=pct>=90?red:pct>=75?gold:teal;
   Txt("RamPercent").Text=ok?"%"+Math.Round(pct):"—";
   Get<StackPanel>("Memory").ToolTip="TURAN ve WebView2 • "+count+" işlemin çalışma kümesi toplamı\nPaylaşılan bellek birden fazla sayılabilir."+
    (partial?" Bazı işlemler ölçülemedi.":"")+(ok?"\nSistem RAM • "+Amount(physical.Total-physical.Available)+" / "+Amount(physical.Total):"")+"\n3 saniyede bir yenilenir.";
  }
 }
}
