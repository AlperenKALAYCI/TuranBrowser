using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Turan {
 partial class Browser {
  int inProgress;
  readonly List<CoreWebView2DownloadOperation> downloads=new List<CoreWebView2DownloadOperation>();
  async Task LoadPage(Tab t,CoreWebView2NewWindowRequestedEventArgs popup=null){
   int id=++t.Generation;
   bool Alive()=>!closing&&id==t.Generation;
   t.Busy=true;t.Status="Web motoru başlatılıyor…";
   var v=new WebView2();t.View=v;pages.Children.Add(v);Refresh();
   try{
    if(environment==null||environment.IsFaulted)environment=CoreWebView2Environment.CreateAsync(null,Path.Combine(root,"WebView2"),new CoreWebView2EnvironmentOptions{Language="tr-TR"});
    var env=await environment;if(!Alive())return;
    await v.EnsureCoreWebView2Async(env);if(!Alive())return;
    var core=v.CoreWebView2;
    var cfg=core.Settings;
    cfg.IsPasswordAutosaveEnabled=false;cfg.IsGeneralAutofillEnabled=false;
    cfg.AreHostObjectsAllowed=false;cfg.IsWebMessageEnabled=false;cfg.IsStatusBarEnabled=false;
    cfg.AreDevToolsEnabled=false;cfg.IsReputationCheckingRequired=true;
    cfg.AreDefaultScriptDialogsEnabled=true;
    core.Profile.PreferredTrackingPreventionLevel=CoreWebView2TrackingPreventionLevel.Balanced;
    core.ServerCertificateErrorDetected+=(s,e)=>e.Action=CoreWebView2ServerCertificateErrorAction.Cancel;
    core.LaunchingExternalUriScheme+=(s,e)=>{e.Cancel=true;if(Alive()&&t==active&&e.IsUserInitiated)AskExternal(e.Uri);};
    core.ContainsFullScreenElementChanged+=(s,e)=>{if(Alive()&&t==active){pageFull=core.ContainsFullScreenElement;ApplyFullScreen();}};
    core.WindowCloseRequested+=(s,e)=>{if(Alive()&&t.Popup)w.Dispatcher.BeginInvoke(new Action(()=>{
     var back=t.Opener;bool wasActive=t==active;Close(t);if(wasActive&&tabs.Contains(back))Select(back);
    }));};
    core.PermissionRequested+=(s,e)=>{
     e.SavesInProfile=false;e.State=CoreWebView2PermissionState.Deny;
     if(!Alive()||t!=active||!e.IsUserInitiated||!Profile.Valid(e.Uri)||Profile.Site(e.Uri)!=Profile.Site(core.Source)||new Uri(e.Uri).Scheme!="https")return;
     string name;
     switch(e.PermissionKind){
      case CoreWebView2PermissionKind.Camera:name="kamera";break;
      case CoreWebView2PermissionKind.Microphone:name="mikrofon";break;
      case CoreWebView2PermissionKind.Geolocation:name="konum";break;
      default:return;
     }
     if(Yes(w,Profile.Site(e.Uri)+" için "+name+" erişimine bu defa izin verilsin mi?"))e.State=CoreWebView2PermissionState.Allow;
    };
    core.NewWindowRequested+=(s,e)=>{
     e.Handled=true;if(!Alive()||!e.IsUserInitiated)return;
     if(External(e.Uri)){AskExternal(e.Uri);return;}
     if(Profile.Valid(e.Uri)||e.Uri==""||e.Uri=="about:blank")OpenPopup(t,e);
    };
    core.DownloadStarting+=(s,e)=>{
     if(!Alive()){e.Cancel=true;return;}
     var op=e.DownloadOperation;downloads.Insert(0,op);inProgress++;Refresh();
     EventHandler<object> handler=null;
     handler=(sender,args)=>{
      if(op.State==CoreWebView2DownloadState.InProgress)return;
      op.StateChanged-=handler;inProgress=Math.Max(0,inProgress-1);
      if(Alive()){t.Status=op.State==CoreWebView2DownloadState.Completed?"İndirme tamamlandı  ·  Ctrl+J":"İndirme durdu  ·  Ctrl+J";Refresh();}
     };op.StateChanged+=handler;
    };
    core.NavigationStarting+=(s,e)=>{
     if(Alive()&&External(e.Uri))return;
     if(!Alive()||!(Profile.Valid(e.Uri)||(t.Popup&&e.Uri=="about:blank"))){e.Cancel=true;return;}
     t.Busy=true;t.Loaded=false;t.Status="Yükleniyor  ·  "+Profile.Site(e.Uri);Refresh();
    };
    core.StatusBarTextChanged+=(s,e)=>{
     if(!Alive()||t!=active||t.Busy)return;
     if(Profile.Valid(core.StatusBarText))Txt("Status").Text=core.StatusBarText;
     else Txt("Status").Text=t.Status;
    };
    core.SourceChanged+=(s,e)=>{
     if(!Alive()||!Profile.Valid(core.Source))return;
     t.Url=core.Source;Refresh(t==active&&!address.IsKeyboardFocusWithin);SaveSession();
     if(!e.IsNewDocument){t.Title=TitleOf(t);AddHistory(t);}
    };
    core.HistoryChanged+=(s,e)=>{if(Alive())Refresh();};
    core.DocumentTitleChanged+=(s,e)=>{if(Alive()){t.Title=TitleOf(t);RenameHistory(t);Refresh();}};
    core.NavigationCompleted+=(s,e)=>{
     if(!Alive())return;t.Busy=false;t.Loaded=e.IsSuccess;
     if(Profile.Valid(core.Source))t.Url=core.Source;
     t.Title=TitleOf(t);
     t.Status=e.IsSuccess?Profile.Site(t.Url):"Sayfa yüklenemedi  ·  "+e.WebErrorStatus;
     if(e.IsSuccess)AddHistory(t);
     Refresh();
    };
    core.ProcessFailed+=(s,e)=>{
     if(!Alive()||!(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited||e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited))return;
     w.Dispatcher.BeginInvoke(new Action(()=>{if(Alive()){Release(t);t.Busy=false;t.Status="Sekme durdu. Yenilemek için F5 tuşuna basın.";Refresh();}}));
    };
    if(testing)Mock(core,env);
    if(t==active)v.Focus();
    if(popup!=null)popup.NewWindow=core;else core.Navigate(t.Url);
   }catch(Exception ex){
    if(!Alive())return;
    Release(t);t.Busy=false;t.Status="Web motoru başlatılamadı. WebView2 Runtime kurulumunu kontrol edin.";
    Refresh();if(testing)Log(ex.ToString());else MessageBox.Show(w,t.Status+"\n"+ex.Message,"TURAN Coin");
   }
  }
  string TitleOf(Tab t){
   string s=t.Core?.DocumentTitle??"";
   s=new string(s.Where(c=>!char.IsControl(c)&&char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format).Take(140).ToArray());
   if(!string.IsNullOrWhiteSpace(s))return s;
   return Profile.Valid(t.Url)?Profile.Site(t.Url):"Yeni sekme";
  }
  void Downloads(){
   if(active.Core!=null){if(active.Core.IsDefaultDownloadDialogOpen)active.Core.CloseDefaultDownloadDialog();else active.Core.OpenDefaultDownloadDialog();return;}
   Window d=Dialog("İndirmeler",590);var body=Body(d);
   body.Children.Add(Label("Bu oturumdaki indirmeler",15,teal));
   if(downloads.Count==0)body.Children.Add(Note("Henüz indirme yok. Bir web sayfasında Ctrl+J ile indirme yöneticisini açabilirsiniz."));
   foreach(var op in downloads.Take(15)){
    try{body.Children.Add(Note(Path.GetFileName(op.ResultFilePath)+"   ·   "+(op.State==CoreWebView2DownloadState.Completed?"Tamamlandı":op.State==CoreWebView2DownloadState.InProgress?"Devam ediyor":"Durduruldu")));}
    catch{body.Children.Add(Note("İndirme bilgisi alınamadı."));}
   }d.ShowDialog();
  }
  void Favorite(){
   if(!Profile.Valid(active.Url))return;
   if(p.Stars.RemoveAll(x=>x.Url==active.Url)==0)p.Stars.Insert(0,new Link{Url=active.Url,Name=active.Title});
   Save();UpdateHome();Refresh();
  }
  void Zoom(double change){if(active.View==null)return;var v=active.View;v.ZoomFactor=change==0?1:Math.Max(.3,Math.Min(4,v.ZoomFactor+change));active.Status="Yakınlaştırma  %"+Math.Round(v.ZoomFactor*100);Refresh();}
  bool Shortcut(Key key,ModifierKeys m){
   if(m==ModifierKeys.Control){
    switch(key){
     case Key.T:New();break;case Key.W:Close(active);break;
     case Key.L:Focus(address);break;case Key.R:Reload();break;
     case Key.D:Favorite();break;case Key.H:Links(false);break;case Key.J:Downloads();break;
     case Key.Tab:Select(tabs[(tabs.IndexOf(active)+1)%tabs.Count]);break;
     case Key.P:active.Core?.ShowPrintUI();break;
     case Key.OemPlus:case Key.Add:Zoom(.1);break;case Key.OemMinus:case Key.Subtract:Zoom(-.1);break;
     case Key.D0:Zoom(0);break;
     default:return false;
    }return true;
   }
   if(m==(ModifierKeys.Control|ModifierKeys.Shift)){
    switch(key){
     case Key.K:Passwords();break;
     case Key.O:Links(true);break;
     case Key.T:if(closed.Count>0)New(closed.Pop());break;
     case Key.Tab:Select(tabs[(tabs.IndexOf(active)+tabs.Count-1)%tabs.Count]);break;
     default:return false;
    }return true;
   }
   if(m==ModifierKeys.Alt&&key==Key.Left){if(active.Core?.CanGoBack==true)active.Core.GoBack();return true;}
   if(m==ModifierKeys.Alt&&key==Key.Right){if(active.Core?.CanGoForward==true)active.Core.GoForward();return true;}
   if(m==ModifierKeys.None&&key==Key.F5){Reload();return true;}
   if(m==ModifierKeys.None&&key==Key.F11){ToggleFullScreen();return true;}
   if(m==ModifierKeys.None&&key==Key.Escape&&userFull&&!pageFull){ToggleFullScreen();return true;}
   return false;
  }
 }
}
