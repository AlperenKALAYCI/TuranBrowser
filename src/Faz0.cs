using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shell;
using System.Windows.Controls;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;

namespace Turan {
 partial class Browser {
  // ---------- Komut satırı ve tek örnek ----------
  static readonly string PipeName="TuranCoinBrowser.v1."+Environment.UserDomainName+"."+Environment.UserName+"."+Process.GetCurrentProcess().SessionId;
  static string StartUrl(string[] args)=>args.Length==1&&Profile.Valid(args[0])?new Uri(args[0]).AbsoluteUri:"";
  static bool SendToRunning(string url){
   try{
    using(var pipe=new NamedPipeClientStream(".",PipeName,PipeDirection.Out)){
     pipe.Connect(3000);
     var data=Encoding.UTF8.GetBytes(url+"\n");pipe.Write(data,0,data.Length);pipe.Flush();return true;
    }
   }catch(Exception){return false;}
  }
  async Task Listen(){
   while(!closing){
    try{
     using(var pipe=new NamedPipeServerStream(PipeName,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous)){
      // .NET Framework 4.8 uyumlu bağlantı bekleme.
      await Task.Factory.FromAsync(pipe.BeginWaitForConnection,pipe.EndWaitForConnection,null);
      var buffer=new byte[8200];int n=0,read;
      var limit=Task.Delay(3000);
      while(n<buffer.Length){
       var reading=pipe.ReadAsync(buffer,n,buffer.Length-n);
       if(await Task.WhenAny(reading,limit)!=reading||(read=await reading)==0)break;
       n+=read;
      }
      string url=Encoding.UTF8.GetString(buffer,0,n).Trim();
      if(closing)return;
      if(w.WindowState==WindowState.Minimized)w.WindowState=WindowState.Normal;
      w.Activate();w.Topmost=true;w.Topmost=false;
      if(Profile.Valid(url))New(url);
     }
    }catch(Exception){await Task.Delay(1000);}
   }
  }

  // ---------- Varsayılan tarayıcı kaydı (yalnızca bu kullanıcı) ----------
  void RegisterBrowser(Window owner){
   try{
    string exe=Assembly.GetExecutingAssembly().Location,cmd="\""+exe+"\" \"%1\"";
    const string client=@"Software\Clients\StartMenuInternet\TuranCoin";
    void Set(string key,string name,string value){using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue(name,value);}
    Set(@"Software\Classes\TuranCoinURL","","TURAN Coin bağlantısı");
    Set(@"Software\Classes\TuranCoinURL","URL Protocol","");
    Set(@"Software\Classes\TuranCoinURL\DefaultIcon","",exe+",0");
    Set(@"Software\Classes\TuranCoinURL\shell\open\command","",cmd);
    Set(client,"","TURAN Coin");
    Set(client+@"\DefaultIcon","",exe+",0");
    Set(client+@"\shell\open\command","","\""+exe+"\"");
    Set(client+@"\Capabilities","ApplicationName","TURAN Coin");
    Set(client+@"\Capabilities","ApplicationDescription","TURAN Coin web tarayıcısı");
    Set(client+@"\Capabilities\URLAssociations","http","TuranCoinURL");
    Set(client+@"\Capabilities\URLAssociations","https","TuranCoinURL");
    Set(@"Software\RegisteredApplications","TuranCoin",client+@"\Capabilities");
    Process.Start(new ProcessStartInfo("ms-settings:defaultapps"){UseShellExecute=true});
    MessageBox.Show(owner,"Açılan Windows ayarlarında TURAN Coin'i seçip HTTP ve HTTPS için varsayılan yapın.","TURAN Coin");
   }catch(Exception ex){MessageBox.Show(owner,"Kayıt tamamlanamadı. "+ex.Message,"TURAN Coin");}
  }

  // ---------- Dış uygulama bağlantıları ----------
  static readonly string[] ExternalSchemes={"mailto","tel","zoommtg","zoomus","whatsapp","msteams","tg"};
  static bool External(string url)=>url!=null&&url.Length<=2048&&!url.Any(char.IsControl)&&Uri.TryCreate(url,UriKind.Absolute,out var u)&&ExternalSchemes.Contains(u.Scheme);
  void AskExternal(string url){
   w.Dispatcher.BeginInvoke(new Action(()=>{
    if(closing||!External(url))return;
    string shown=url.Length>120?url.Substring(0,120)+"…":url;
    if(!Yes(w,"Bu bağlantı başka bir uygulamada açılacak:\n\n"+shown+"\n\nDevam edilsin mi?"))return;
    try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
    catch(Exception){MessageBox.Show(w,"Bu bağlantıyı açacak bir uygulama bulunamadı.","TURAN Coin");}
   }));
  }

  // ---------- Açılır pencereler (window.opener korunur) ----------
  void OpenPopup(Tab opener,CoreWebView2NewWindowRequestedEventArgs e){
   var deferral=e.GetDeferral();
   w.Dispatcher.BeginInvoke(new Action(async()=>{
    try{
     if(closing||!tabs.Contains(opener))return;
     New("",false);var t=tabs[tabs.Count-1];
     t.Popup=true;t.Opener=opener;if(Profile.Valid(e.Uri))t.Url=e.Uri;
     var loading=LoadPage(t,e);Select(t);await loading;
    }catch(Exception ex){Txt("Status").Text="Açılır pencere açılamadı. "+ex.Message;}
    finally{deferral.Complete();}
   }));
  }

  // ---------- Tam ekran ----------
  bool pageFull,userFull,isFull;
  WindowState stateBeforeFull;
  void ApplyFullScreen(){
   bool full=pageFull||userFull;
   if(full==isFull)return;isFull=full;
   var visible=full?Visibility.Collapsed:Visibility.Visible;
   foreach(string name in new[]{"TopBar","ToolBar","StatusBar"})Get<FrameworkElement>(name).Visibility=visible;
   if(full){
    stateBeforeFull=w.WindowState;WindowChrome.SetWindowChrome(w,null);
    w.WindowState=WindowState.Normal;w.WindowStyle=WindowStyle.None;w.ResizeMode=ResizeMode.NoResize;w.WindowState=WindowState.Maximized;
   }else{
    w.WindowState=WindowState.Normal;w.ResizeMode=ResizeMode.CanResize;w.WindowStyle=WindowStyle.SingleBorderWindow;
    CustomFrame(w,true);w.WindowState=stateBeforeFull;
   }
  }
  void ToggleFullScreen(){
   if(pageFull){LeavePageFull(active);userFull=false;}else userFull=!userFull;
   ApplyFullScreen();
  }
  void LeavePageFull(Tab t){
   if(!pageFull)return;pageFull=false;
   try{_=t?.Core?.ExecuteScriptAsync("document.exitFullscreen()");}catch(InvalidOperationException){}
  }

  // ---------- Çökme sonrası sekmeler ----------
  string SessionFile=>Path.Combine(root,"oturum.json");
  bool sessionReady;
  List<string> ReadCrashSession(){
   try{
    if(!File.Exists(SessionFile))return new List<string>();
    return (Store.Json().Deserialize<List<string>>(File.ReadAllText(SessionFile))??new List<string>()).Where(Profile.Valid).Take(50).ToList();
   }catch(Exception){return new List<string>();}
  }
  void SaveSession(){
   if(!sessionReady||closing)return;
   try{
    var urls=tabs.Select(t=>t.Url).Where(Profile.Valid).Take(50).ToList();
    if(urls.Count==0)File.Delete(SessionFile);else Store.Atomic(SessionFile,Encoding.UTF8.GetBytes(Store.Json().Serialize(urls)));
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }

  // ---------- Geçmiş ----------
  void AddHistory(Tab t){
   if(!p.Remember||!Profile.Valid(t.Url))return;
   p.History.RemoveAll(l=>l.Url==t.Url);p.History.Insert(0,new Link{Name=DateTime.Now.ToString("dd.MM HH:mm")+"    "+t.Title,Url=t.Url});
   if(p.History.Count>500)p.History.RemoveRange(500,p.History.Count-500);Save();
  }
  void RenameHistory(Tab t){
   var link=p.History.FirstOrDefault(l=>l.Url==t.Url);
   if(link==null||link.Name==null)return;
   int cut=link.Name.IndexOf("    ",StringComparison.Ordinal);
   if(cut>0)link.Name=link.Name.Substring(0,cut)+"    "+t.Title;
  }
  // Silinen kayıtlar yedek dosyalarda da kalmasın.
  void Purge(){
   Save();
   try{
    File.Delete(settings+".bak");
    foreach(var f in Directory.GetFiles(root,"profil.json.bozuk-*"))File.Delete(f);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }

 }
}
