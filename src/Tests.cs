using System;
using System.IO;
using System.Windows;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Shell;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
namespace Turan {
 partial class Browser {
  void Log(string msg)=>File.AppendAllText("test.log",msg+Environment.NewLine);
  void Check(bool pass,string msg){if(!pass)throw new Exception("FAIL "+msg);Log("OK "+msg);}
  void Mock(CoreWebView2 core,CoreWebView2Environment env){
   core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
   core.WebResourceRequested+=(s,e)=>{
    var stream=new MemoryStream(Encoding.UTF8.GetBytes("<!doctype html><title>Turan Test</title><h1>Test</h1><a href='/next'>next</a>"));
    e.Response=env.CreateWebResourceResponse(stream,200,"OK","Content-Type: text/html; charset=utf-8");
   };
  }
  async Task WaitFor(Func<bool> fn){
   for(int i=0;i<200&&!fn();i++)await Task.Delay(100);
   if(!fn())throw new TimeoutException(active.Status);
  }
  void NextDialog(Action<Window> test){
   w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>{
    var dialog=Application.Current.Windows.Cast<Window>().First(x=>x!=w&&x.IsVisible&&x.OwnedWindows.Count==0);
    test(dialog);
   }));
  }
  void Click(Window d,string name){
   var button=Body(d).Children.OfType<WrapPanel>().SelectMany(row=>row.Children.OfType<Button>()).First(x=>x.Content.ToString()==name);
   button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  }
  void TestDialogs(string pass){
   NextDialog(d=>{
    Body(d).Children.OfType<PasswordBox>().Single().Password=pass;
    Click(d,"Kilidi aç");
   });
   NextDialogVault();
   void NextDialogVault(){
    var watcher=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(60)};
    watcher.Tick+=(s,e)=>{
     var d=Application.Current.Windows.Cast<Window>().FirstOrDefault(x=>x!=w&&x.Title.StartsWith("Parola kasası")&&Body(x).Children.OfType<ListBox>().Any());
     if(d==null)return;watcher.Stop();
     NextDialog(edit=>{
      var fields=Body(edit).Children.OfType<TextBox>().ToArray();
      fields[0].Text="example.org/signin";fields[1].Text="turan-test";
      Click(edit,"Şifre üret");Click(edit,"Kaydet");
     });
     Click(d,"+ Yeni kayıt");
     Check(Body(d).Children.OfType<ListBox>().Single().Items.Count==2,"UI add password");
     Click(d,"Kilitle");
    };watcher.Start();
   }
   Passwords();
   using(var v=Vault.Open(vaultFile,pass))Check(v.Items.Any(x=>x.Site=="https://example.org"&&x.User=="turan-test"&&x.Secret.Length==24),"UI record after lock");
   NextDialog(d=>{Body(d).Children.OfType<ComboBox>().First().SelectedIndex=0;Click(d,"Ayarları kaydet");});Settings();
   Check(Profile.Load(settings).Provider==0&&p.Parse("deneme").StartsWith("https://duckduckgo.com/")&&Txt("Hint").Text.Contains("DuckDuckGo"),"user search selection persisted");
   NextDialog(d=>{Body(d).Children.OfType<ComboBox>().First().SelectedIndex=1;Click(d,"Ayarları kaydet");});Settings();
   NextDialog(d=>d.Close());Links(true);
   NextDialog(d=>d.Close());Links(false);
   Check(p.Idle==2&&p.Remember,"settings and lists");
  }
  [StructLayout(LayoutKind.Sequential)]struct RectI{public int Left,Top,Right,Bottom;}
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out RectI rect);
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,uint m,IntPtr wParam,IntPtr lParam);
  static void Snapshot(FrameworkElement element,string name){
   var screenshot=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(element.ActualWidth),(int)Math.Ceiling(element.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
   screenshot.Render(element);var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(screenshot));
   using(var f=File.Create(name))enc.Save(f);
  }
  async Task TestShell(){
   Check(p.Parse("deneme").StartsWith("https://www.google.com/search?q=")&&Txt("Hint").Text.Contains("Google"),"Google as default");
   string legacy=Path.Combine(root,"v1.json");
   File.WriteAllText(legacy,"{\"Provider\":0}");
   Check(Profile.Load(legacy).Provider==1,"migrate old DuckDuckGo default");
   File.WriteAllText(legacy,"{\"Provider\":2}");
   Check(Profile.Load(legacy).Provider==2,"respect old Bing preference");
   var h=new WindowInteropHelper(w).Handle;
   var origin=w.PointToScreen(new Point(0,0));
   Check(GetWindowRect(h,out var bounds)&&Math.Abs(origin.Y-bounds.Top)<=2&&WindowChrome.GetWindowChrome(w)!=null,"no separate Windows caption");
   int Hit(Point pt){
    var screen=w.PointToScreen(pt);
    return SendMessage(h,0x84,IntPtr.Zero,new IntPtr(((int)screen.Y<<16)|((int)screen.X&65535))).ToInt32();
   }
   var drag=Hit(new Point(465,23));
   Check(drag==2,"native window drag area");
   foreach(string name in new[]{"Minimize","Maximize","Quit","NewTab","AllTabs"}){
    var b=Btn(name);var point=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),w);
    Check(Hit(point)==1,"clickable "+name);
   }
   Check(Hit(active.Frame.TranslatePoint(new Point(15,15),w))==1,"clickable tab");
   Check(measuredProcesses==1&&measuredBytes>0&&Get<Border>("RamFill").Width>0&&Get<Border>("RamFill").Width<=98,"system RAM and native app sampling");
   var menu=MainMenu();menu.Measure(new Size(340,680));menu.Arrange(new Rect(menu.DesiredSize));menu.UpdateLayout();
   Check(menu.Items.OfType<MenuItem>().Count()==15&&menu.ActualHeight>200,"themed menu layout");
   Snapshot(menu,"menu.png");
   menu.Items.OfType<MenuItem>().First().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
   await Task.Delay(100);Check(tabs.Count==2,"new tab from main menu");Close(active);
  }
  void TestUpdatePolicy(){
   const string tag="v1.2.3",name="TURAN_Coin_1.2.3_Setup_x64.exe";
   string url=BrowserUpdate.ReleaseRoot+"download/"+tag+"/"+name;
   var bytes=new byte[]{20,30,40};
   string sha;
   using(var hash=SHA256.Create())sha=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
   string fixture(string dest,string digest,bool pre=false,bool draft=false)=>new System.Web.Script.Serialization.JavaScriptSerializer()
    .Serialize(new{tag_name=tag,prerelease=pre,draft,assets=new[]{new{name,state="uploaded",size=3,browser_download_url=dest,digest}}});
   var cur=new Version(1,1,2);
   var plan=BrowserUpdate.Parse(fixture(url,"sha256:"+sha),cur);
   Check(plan!=null&&plan.Tag==tag&&plan.Size==3,"stable newer release selected");
   Check(BrowserUpdate.Parse(fixture(url,"sha256:"+sha,true),cur)==null
      &&BrowserUpdate.Parse(fixture(url,"sha256:"+sha,false,true),cur)==null
      &&BrowserUpdate.Parse(fixture(url,"sha256:"+sha),new Version(1,2,3))==null
      &&BrowserUpdate.Parse(fixture(url,"sha256:"+sha),new Version(1,2,4))==null,"no beta, draft, reinstall or downgrade");
   bool rejected(string payload){try{BrowserUpdate.Parse(payload,cur);}catch(InvalidDataException){return true;}return false;}
   Check(rejected(fixture(url,""))&&rejected(fixture("https://example.invalid/"+name,"sha256:"+sha))
      &&rejected(fixture(url+"?extra=1","sha256:"+sha)),"unexpected installer or missing digest rejected");
   Check(BrowserUpdate.Cdn(new Uri("https://release-assets.githubusercontent.com/a?token=1"))
      &&!BrowserUpdate.Cdn(new Uri("http://release-assets.githubusercontent.com/a"))
      &&!BrowserUpdate.Cdn(new Uri("https://release-assets.githubusercontent.com.example.invalid/a")),"restricted asset redirects");
   string file=Path.Combine(root,"updater-check.bin");
   File.WriteAllBytes(file,bytes);
   Check(plan.ValidFile(file),"correct file digest");
   BrowserUpdate.MarkInternet(file);
   Check(plan.ValidFile(file),"internet marking preserves verified bytes");
   bytes[1]=99; File.WriteAllBytes(file,bytes);
   Check(!plan.ValidFile(file),"modified installer rejected");
  }
  async Task Tests(){
   int code=1;
   try{
    await Task.Delay(350);Log("Home working set MiB: "+System.Diagnostics.Process.GetCurrentProcess().WorkingSet64/1048576);
    Check(environment==null&&active.View==null&&tabs.Count==1,"native start");
    Snapshot(w,"home.png");await TestShell();TestUpdatePolicy();
    Check(p.Parse("example.org")=="https://example.org/"&&p.Parse("Turan Coin").Contains("Turan%20Coin")&&p.Parse("javascript:alert(1)")==null&&p.Parse("file:///C:/example.txt")==null&&!Profile.Valid("https://a@b.test/"),"URL and search rules");
    New();Close(active);Check(tabs.Count==1,"native tabs");
    var vector=Store.Derive("PA55word",Encoding.ASCII.GetBytes("1234567890123456"));
    Check(BitConverter.ToString(vector).Replace("-","").ToLowerInvariant()=="2731ecb1f7ba79b3f51d1ba308c479f4a96f6849ecb6c2f7da4194a9b653d138e7da8aa1063a69a24e35addd361a8fa649480c9d33954610478b9a11aabfba2c","PBKDF2 reference vector");
    Check(StartUrl(new[]{"https://example.org/a"})=="https://example.org/a"&&StartUrl(new[]{"file:///C:/a"})==""&&StartUrl(new[]{"--x"})=="","command line URL");
    Check(External("mailto:a@example.org")&&!External("file:///C:/a")&&!External("javascript:alert(1)")&&!External("ms-msdt:x"),"external scheme allow list");
    string damaged=Path.Combine(root,"damaged.json");
    File.WriteAllText(damaged,"{bozuk");File.WriteAllText(damaged+".bak","{\"Provider\":2}");
    Check(Profile.LoadSafe(damaged,out var note).Provider==2&&note!=null&&!File.Exists(damaged),"damaged profile falls back to backup");
    ToggleFullScreen();Check(Get<FrameworkElement>("ToolBar").Visibility==Visibility.Collapsed&&w.WindowStyle==WindowStyle.None,"enter full screen");
    ToggleFullScreen();Check(Get<FrameworkElement>("ToolBar").Visibility==Visibility.Visible&&WindowChrome.GetWindowChrome(w)!=null,"leave full screen");
    string pass="test-parola-2026";string backup=Path.Combine(root,"test.turan");
    var a=new Login{Site="https://example.test",User="kişi",Secret=Store.Generate()};
    Check(a.Secret.Length==24,"random password");
    using(var v=Vault.Create(pass))v.Save(vaultFile,new List<Login>{a});
    using(var v=Vault.Open(vaultFile,pass)){
     Check(v.Items.Single().Secret==a.Secret&&!Encoding.UTF8.GetString(File.ReadAllBytes(vaultFile)).Contains(a.Secret),"encrypted save and unlock");
     using(var copy=Vault.Create(pass+"backup"))copy.Save(backup,v.Items.ToList());
    }
    using(var v=Vault.Open(backup,pass+"backup")){
     var restored=Merge(new List<Login>(),v.Items);
     Check(restored[0].Secret==a.Secret&&restored[0].User==a.User&&Merge(restored,v.Items).Count==1,"backup, restore and deduplication");
     v.Save(vaultFile,restored);
    }
    bool blocked=false;try{using(var v=Vault.Open(backup,pass)){} }catch(CryptographicException){blocked=true;}
    Check(blocked,"wrong backup password rejected");
    var data=File.ReadAllBytes(backup);data[41]^=1;File.WriteAllBytes(backup,data);
    blocked=false;try{using(var v=Vault.Open(backup,pass+"backup")){} }catch(CryptographicException){blocked=true;}
    Check(blocked,"tamper rejected");
    TestDialogs(pass+"backup");
    var tab=active;Navigate("https://example.test/");
    await WaitFor(()=>!tab.Busy&&tab.Title=="Turan Test");
    Check(tab.Core!=null&&p.History.Count==1,"WebView2 synthetic page, title and history");
    SampleMemory();Check(measuredProcesses>1&&measuredBytes>0,"WebView2 process memory included");
    Favorite();Check(Profile.Load(settings).Stars.Count==1,"bookmark persisted");
    Navigate("https://example.test/next");await WaitFor(()=>tab.Core.CanGoBack&&!tab.Busy);
    tab.Core.GoBack();await WaitFor(()=>tab.Core.CanGoForward&&!tab.Busy);
    Check(tab.Url=="https://example.test/","back and forward");
    New();await Task.Delay(550);await Suspend(tab);Check(tab.Sleeping,"background suspension");
    Select(tab);Check(!tab.Sleeping&&!tab.Core.IsSuspended,"resume");Close(tab);
    Check(active.View==null&&tabs.Count==1,"web tab disposed");
    Log("PASS");code=0;
   }catch(Exception ex){Log(ex.ToString());}
   Application.Current.Shutdown(code);
  }
 }
}
