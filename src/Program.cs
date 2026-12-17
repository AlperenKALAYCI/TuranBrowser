using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
[assembly:AssemblyTitle("TURAN Coin Tarayıcı")]
[assembly:AssemblyVersion("1.2.0.0")]
[assembly:AssemblyInformationalVersion("1.2.0")]
[assembly:AssemblyProduct("TURAN Coin")]
namespace Turan {
 partial class Browser {
  [STAThread] static int Main(string[] args) {
   bool test=args.Length==1&&args[0]=="--test";
   string startUrl=test?"":StartUrl(args);
   using(var guard=new Mutex(true,test?null:@"Local\TuranCoinBrowser.v1",out var unique)){
    if(!unique){if(SendToRunning(startUrl))return 0;MessageBox.Show("TURAN Coin zaten açık. Açık pencereye geçin.");return 1;}
    try{
     var app=new Application();var b=new Browser(test,startUrl);
     app.DispatcherUnhandledException+=(s,e)=>{if(test){b.Log(e.Exception.ToString());app.Shutdown(1);}else MessageBox.Show("İşlem tamamlanamadı.\n"+e.Exception.Message,"TURAN Coin");e.Handled=true;};
     if(test)b.w.Loaded+=async(s,e)=>await b.Tests();
     else b.w.Loaded+=(s,e)=>{_=b.Listen();};
     int exitCode=app.Run(b.w);
     if(b.pendingUpdatePath!=null){
      guard.ReleaseMutex();
      LaunchApprovedUpdate(b.pendingUpdatePath,b.pendingUpdateMode);
     }
     return exitCode;
    }catch(Exception ex){if(test)File.AppendAllText("test.log",ex.ToString());else MessageBox.Show("TURAN Coin açılamadı.\n"+ex.Message,"Başlatma hatası");return 1;}
   }
  }
  readonly Window w;
  readonly string root,settings,vaultFile;
  readonly Profile p;
  readonly Grid pages,start;
  readonly TextBox address,query;
  readonly DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
  readonly List<Tab> tabs=new List<Tab>();
  readonly Stack<string> closed=new Stack<string>();
  readonly bool testing;
  Tab active;
  bool closing;
  Task<CoreWebView2Environment> environment;
  static Brush ColorOf(string c)=> (Brush)new BrushConverter().ConvertFromString(c);
  static readonly Brush teal=ColorOf("#69DECA"),gold=ColorOf("#F3CC81"),white=ColorOf("#EBF4FA"),muted=ColorOf("#A4BDCA"),panel=ColorOf("#142B3B"),bg=ColorOf("#0C1C2A"),dark=ColorOf("#081722"),red=ColorOf("#FFAB98");
  T Get<T>(string name) where T:class=>(T)w.FindName(name);
  Button Btn(string name)=>Get<Button>(name);
  TextBlock Txt(string name)=>Get<TextBlock>(name);
  void On(string name,Action fn)=>Btn(name).Click+=(s,e)=>fn();
  static TextBlock Label(string text,double size=14,Brush brush=null)=>new TextBlock{Text=text,Foreground=brush??white,FontSize=size,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
  static Button ButtonOf(object content,Action action,Brush back=null,Brush fore=null) {
   var b=new Button{Content=content,Background=back??Brushes.Transparent,Foreground=fore??white};
   b.Click+=(s,e)=>action();return b;
  }
  class Tab {
   public WebView2 View;public bool Popup;public Tab Opener;public string Url="",Title="Yeni sekme";public bool Loaded,Busy,Sleeping,Pending,Muted;public DateTime Last;public Border Frame;public TextBlock Caption;public string Status="Yeni sekme";public int Generation;
   public CoreWebView2 Core=>View?.CoreWebView2;
  }
  Browser(bool test,string startUrl=""){
   testing=test;
   root=test?Path.Combine(Path.GetTempPath(),"TuranTest-"+Guid.NewGuid().ToString("N")):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TuranCoin","Browser");
   Directory.CreateDirectory(root);settings=Path.Combine(root,"profil.json");vaultFile=Path.Combine(root,"kasa.tcv");
   p=Profile.LoadSafe(settings,out var warning);
   var crashed=ReadCrashSession();
   var a=Assembly.GetExecutingAssembly();
   using(var f=a.GetManifestResourceStream("shell"))w=(Window)XamlReader.Load(f);
   Application.Current.Resources=w.Resources;
   InstallFrame();StartUpdateChecks();
   BitmapImage icon=new BitmapImage();icon.BeginInit();icon.CacheOption=BitmapCacheOption.OnLoad;icon.StreamSource=a.GetManifestResourceStream("coin");icon.EndInit();icon.Freeze();
   w.Icon=icon;Get<Image>("Brand").Source=Get<Image>("Logo").Source=icon;
   address=Get<TextBox>("Address");query=Get<TextBox>("Query");pages=Get<Grid>("Pages");start=Get<Grid>("Start");
   if(test){w.ShowInTaskbar=false;w.ShowActivated=false;w.Left=-20000;w.Top=-20000;w.WindowStartupLocation=WindowStartupLocation.Manual;}
   else if(SystemParameters.WorkArea.Width<1300||SystemParameters.WorkArea.Height<850)w.WindowState=WindowState.Maximized;
   On("Back",()=>{if(active.Core?.CanGoBack==true)active.Core.GoBack();});
   On("Forward",()=>{if(active.Core?.CanGoForward==true)active.Core.GoForward();});
   On("Reload",Reload);On("Home",()=>{if(active.View!=null)New();else Focus(query);});On("NewTab",()=>New());
   On("Menu",Menu);On("AllTabs",TabList);On("Star",Favorite);On("Favorites",()=>Links(true));On("SeeAll",()=>Links(true));
   On("Settings",Settings);On("Downloads",Downloads);On("Key",Passwords);On("Go",()=>Navigate(query.Text));
   address.PreviewMouseLeftButtonDown+=(s,e)=>{if(!address.IsKeyboardFocusWithin){Focus(address);e.Handled=true;}};
   address.LostKeyboardFocus+=(s,e)=>{if(active!=null)address.Text=active.Url;};
   foreach(var box in new[]{query,address}) box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Navigate(box.Text);e.Handled=true;}else if(e.Key==Key.Escape){address.Text=active.Url;active.View?.Focus();}};
   query.TextChanged+=(s,e)=>Txt("Hint").Visibility=query.Text.Length==0?Visibility.Visible:Visibility.Hidden;
   w.PreviewKeyDown+=(s,e)=>{if(!e.Handled)e.Handled=Shortcut(e.Key==Key.System?e.SystemKey:e.Key,Keyboard.Modifiers);};
   w.Closing+=(s,e)=>{if(closing)return;if(inProgress>0&&!Yes(w,"İndirmeler devam ediyor. Kapatmak indirmeleri kesebilir. Kapatılsın mı?")){e.Cancel=true;return;}closing=true;clock.Stop();Save();try{File.Delete(SessionFile);}catch(IOException){}catch(UnauthorizedAccessException){}ClearCopy();foreach(var t in tabs.ToArray())Release(t);};
   clock.Tick+=(s,e)=>Tick();clock.Start();
   var cv=Get<Canvas>("Pattern");cv.SizeChanged+=(s,e)=>{
    cv.Children.Clear();foreach(int side in new[]{0,1})for(int i=0;i<5;i++){
     double r=190+i*25, x=side*cv.ActualWidth+(side==0?-122:122)-r;
     var arc=new System.Windows.Shapes.Ellipse{Width=2*r,Height=2*r,Stroke=ColorOf("#1B4354"),Opacity=.48,StrokeThickness=1};
     Canvas.SetLeft(arc,x);Canvas.SetTop(arc,cv.ActualHeight*(side==0?.74:.32)-r);cv.Children.Add(arc);
    }
   };
   var shortcuts=Get<UniformGrid>("Shortcuts");
   void Tile(string text,string glyph,Action action,Brush color){
    var st=new StackPanel();var g=Label(glyph,23,color);g.HorizontalAlignment=HorizontalAlignment.Center;g.FontFamily=new FontFamily("Segoe MDL2 Assets");g.Margin=new Thickness(0,2,0,10);st.Children.Add(g);
    var lbl=Label(text,13);lbl.HorizontalAlignment=HorizontalAlignment.Center;st.Children.Add(lbl);var b=ButtonOf(st,action,panel);b.Margin=new Thickness(7,0,7,0);b.Height=86;b.Padding=new Thickness(0);shortcuts.Children.Add(b);
   }
   Tile("YouTube","\uE768",()=>Navigate("https://www.youtube.com/"),red);
   Tile("Google","\uE774",()=>Navigate("https://www.google.com/"),teal);
   Tile("Favoriler","\uE734",()=>Links(true),gold);
   Tile("Geçmiş","\uE81C",()=>Links(false),teal);
   Tile("İndirmeler","\uE896",Downloads,teal);
   Tile("Parola kasası","\uE8D7",Passwords,gold);
   UpdateHome();Tick();
   if(p.Restore)foreach(var url in crashed.Count>0?crashed:p.Session)New(url,false);
   if(startUrl!="")New(startUrl);
   else if(tabs.Count==0)New();else Select(tabs[0]);
   if(!test)w.Loaded+=(s,e)=>{
    if(warning!=null)MessageBox.Show(w,warning,"TURAN Coin");
    if(!p.Restore&&crashed.Count>0&&Yes(w,"TURAN Coin düzgün kapanmamış. "+crashed.Count+" sekme yeniden açılsın mı?")){
     foreach(var url in crashed)New(url,false);Select(tabs[tabs.Count-crashed.Count]);
    }
    sessionReady=true;SaveSession();
   };
  }
  void Focus(TextBox box){box.Focus();box.SelectAll();}
  void UpdateHome(){
   Txt("Hint").Text=Profile.Engines[p.Provider]+" ile ara veya web adresi gir";
   var st=Get<StackPanel>("Pinned");st.Children.Clear();
   if(p.Stars.Count==0)st.Children.Add(Label("Bir siteyi buraya eklemek için adres çubuğundaki yıldıza tıkla.     Ctrl+D",14,muted));
   foreach(var l in p.Stars.Take(4)){
    var txt=Label(l.Name??l.Url,13);txt.TextWrapping=TextWrapping.NoWrap;txt.TextTrimming=TextTrimming.CharacterEllipsis;
    var b=ButtonOf(txt,()=>Navigate(l.Url),panel);b.Width=165;b.Margin=new Thickness(0,0,10,0);b.ToolTip=l.Url;st.Children.Add(b);
   }
  }
  void Tick(){
   var now=DateTime.Now;Txt("Clock").Text=now.ToString("HH:mm");Txt("Date").Text=now.ToString("d MMMM yyyy • dddd",CultureInfo.GetCultureInfo("tr-TR"));
   if(p.Idle>0)foreach(var t in tabs.ToArray())if((DateTime.UtcNow-t.Last).TotalMinutes>=p.Idle)_=Suspend(t);
  }
  void Save(){
   try{p.Session=p.Restore?tabs.Select(t=>t.Url).Where(Profile.Valid).Take(50).ToList():new List<string>();Store.Atomic(settings,Encoding.UTF8.GetBytes(Store.Json().Serialize(p)),settings+".bak");}
   catch(Exception ex){MessageBox.Show(w,"Profil kaydedilemedi. "+ex.Message,"TURAN Coin");}
  }
  void New(string url="",bool select=true){
   var t=new Tab{Url=url,Last=DateTime.UtcNow};if(url!="")t.Title=new Uri(url).IdnHost;
   var row=new DockPanel();var x=ButtonOf("×",()=>Close(t));x.FontSize=17;x.Padding=new Thickness(7,0,7,2);x.ToolTip="Sekmeyi kapat  Ctrl+W";DockPanel.SetDock(x,Dock.Right);row.Children.Add(x);
   t.Caption=Label(t.Title,13);t.Caption.TextWrapping=TextWrapping.NoWrap;t.Caption.TextTrimming=TextTrimming.CharacterEllipsis;
   var name=ButtonOf(t.Caption,()=>Select(t));name.HorizontalContentAlignment=HorizontalAlignment.Stretch;row.Children.Add(name);
   t.Frame=new Border{Child=row,Margin=new Thickness(0,0,4,0),Padding=new Thickness(1,0,4,0),CornerRadius=new CornerRadius(8),Width=185};
   System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(t.Frame,true);
   t.Frame.MouseDown+=(s,e)=>{if(e.ChangedButton==MouseButton.Middle)Close(t);};
   t.Frame.MouseRightButtonUp+=(s,e)=>Context(t);
   tabs.Add(t);Get<StackPanel>("Tabs").Children.Add(t.Frame);
   if(select)Select(t);
   SaveSession();
  }
  void Select(Tab t){
   if(!tabs.Contains(t))return;
   if(active!=null&&active!=t){LeavePageFull(active);ApplyFullScreen();active.Last=DateTime.UtcNow;if(active.View!=null)active.View.Visibility=Visibility.Hidden;}
   active=t;query.Clear();start.Visibility=t.Url==""&&!t.Popup?Visibility.Visible:Visibility.Collapsed;
   if(t.View!=null){t.View.Visibility=Visibility.Visible;if(t.Sleeping)t.Core?.Resume();t.Sleeping=false;t.View.Focus();}
   else if(t.Url!="")_=LoadPage(t);else Focus(query);
   Refresh(true);t.Frame.BringIntoView();
  }
  void Close(Tab t){
   if(!tabs.Contains(t))return;
   int i=tabs.IndexOf(t);tabs.Remove(t);if(Profile.Valid(t.Url))closed.Push(t.Url);
   Get<StackPanel>("Tabs").Children.Remove(t.Frame);Release(t);
   if(active==t){active=null;if(tabs.Count==0)New();else Select(tabs[Math.Min(i,tabs.Count-1)]);}else Refresh();
   SaveSession();
  }
  void Release(Tab t){
   if(t==active){pageFull=false;ApplyFullScreen();}
   t.Generation++;t.Loaded=false;t.Sleeping=false;var v=t.View;t.View=null;if(v!=null){pages.Children.Remove(v);v.Dispose();}
  }
  void Refresh(bool reset=false){
   if(active==null||closing)return;var t=active;
   foreach(var item in tabs){
    item.Frame.Background=item==t?ColorOf("#1C3A4B"):Brushes.Transparent;
    item.Caption.Text=(item.Sleeping?"☾  ":item.Busy?"…  ":item.Muted?"×  ":"")+item.Title;
    item.Caption.Foreground=item==t?white:muted;item.Frame.ToolTip=item.Title+"\n"+item.Url;
   }
   if(reset||!address.IsKeyboardFocusWithin)address.Text=t.Url;
   bool local=string.IsNullOrEmpty(t.Url),secure=t.Url.StartsWith("https:",StringComparison.OrdinalIgnoreCase);
   Txt("Protocol").Text=local?"TURAN":!t.Loaded?"ADRES":secure?"HTTPS":"HTTP";Txt("Protocol").Foreground=local||secure?teal:red;
   Btn("Back").IsEnabled=t.Core?.CanGoBack==true;Btn("Forward").IsEnabled=t.Core?.CanGoForward==true;
   Btn("Star").IsEnabled=!local;Btn("Star").Content=p.Stars.Any(l=>l.Url==t.Url)?"\uE735":"\uE734";Btn("Star").Foreground=p.Stars.Any(l=>l.Url==t.Url)?gold:muted;
   Btn("Reload").Content=t.Busy?"\uE711":"\uE72C";
   Txt("Status").Text=t.Status+(inProgress>0?"    •    İndiriliyor: "+inProgress:"");
   Txt("Mode").Text=(p.Idle==0?"Standart":"Tasarruf  ·  "+p.Idle+" dk")+"     /     "+tabs.Count+" sekme    ·    "+tabs.Count(x=>x.Sleeping)+" uykuda";
   w.Title=t.Title+"  —  TURAN Coin";
  }
  void Navigate(string input){
   string url=p.Parse(input);if(url==null){Txt("Status").Text="Geçerli bir HTTP veya HTTPS adresi girin.";return;}
   var t=active;query.Clear();start.Visibility=Visibility.Collapsed;
   if(t.Core!=null){t.View.Focus();t.Core.Navigate(url);}else{t.Url=url;if(t.View==null)_=LoadPage(t);Refresh(true);}
  }
  void Reload(){if(active.Busy)active.Core?.Stop();else if(active.Core!=null)active.Core.Reload();else if(active.Url!="")Navigate(active.Url);else Focus(query);}
  async Task Suspend(Tab t){
   if(t==active||t.Popup||tabs.Any(x=>x.Opener==t)||t.Pending||t.Busy||t.Sleeping||t.Core==null||t.Core.IsDocumentPlayingAudio||inProgress>0)return;
   t.Pending=true;
   try{
    var core=t.Core;bool ok=await core.TrySuspendAsync();
    if(t.Core!=core)return;
    if(ok&&t==active)core.Resume();else t.Sleeping=ok;Refresh();
   }catch(InvalidOperationException){}catch(System.Runtime.InteropServices.COMException){}finally{t.Pending=false;}
  }
  async void SleepOthers(){
   if(inProgress>0){Txt("Status").Text="İndirme sürüyor. İşlem bitince tekrar deneyin.";return;}
   await Task.WhenAll(tabs.ToArray().Select(Suspend));
   if(!closing)Txt("Status").Text=tabs.Count(t=>t.Sleeping)+" sekme uykuda. Ses çalan ve yüklenen sayfalar açık kalır.";
  }
 }
}
