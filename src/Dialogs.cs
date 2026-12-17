using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using System.Threading.Tasks;
namespace Turan {
 partial class Browser {
  bool Yes(Window owner,string message)=>MessageBox.Show(owner,message,"TURAN Coin",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
  Window Dialog(string title,int width=520,Window parent=null){
   var d=new Window{Owner=parent??w,Background=bg,Foreground=white,Width=width,Title=title+"  •  TURAN Coin",Icon=w.Icon,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.Height,MaxHeight=Math.Min(SystemParameters.WorkArea.Height-28,835),FontFamily=w.FontFamily,FontSize=14};
   if(testing){d.ShowActivated=false;d.WindowStartupLocation=WindowStartupLocation.Manual;d.Left=-20000;d.Top=-20000;}
   var content=new StackPanel{Margin=new Thickness(23,19,23,21)};
   CustomFrame(d,false);
   var container=new DockPanel();
   var top=new DockPanel{Height=46,Background=dark};DockPanel.SetDock(top,Dock.Top);
   var close=ButtonOf("\uE8BB",d.Close);close.Style=(Style)w.FindResource("caption");close.Tag="close";close.ToolTip="Kapat";
   System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(close,true);
   DockPanel.SetDock(close,Dock.Right);top.Children.Add(close);
   var coin=new Image{Source=w.Icon,Width=23,Height=23,Margin=new Thickness(19,0,10,0)};top.Children.Add(coin);
   var heading=Label(title,16,white);heading.FontWeight=FontWeights.SemiBold;top.Children.Add(heading);
   container.Children.Add(top);container.Children.Add(new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   d.Tag=content;d.Content=new Border{BorderBrush=ColorOf("#315062"),BorderThickness=new Thickness(1),Child=container};
   d.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;d.Close();}};
   return d;
  }
  StackPanel Body(Window d)=>(StackPanel)d.Tag;
  TextBlock Note(string text){var l=Label(text,13,muted);l.Margin=new Thickness(0,5,0,11);return l;}
  TextBox Field(Panel body,string label,string value="",int len=512){
   if(label!="")body.Children.Add(Note(label));
   var t=new TextBox{Background=dark,Foreground=white,Text=value,MaxLength=len,Padding=new Thickness(10,8,10,8),BorderThickness=new Thickness(1),BorderBrush=panel,Margin=new Thickness(0,0,0,9)};
   body.Children.Add(t);return t;
  }
  PasswordBox Password(Panel body,string label,int max=256){
   body.Children.Add(Note(label));var t=new PasswordBox{MaxLength=max,Padding=new Thickness(10,8,10,8),Background=dark,Foreground=white,CaretBrush=teal,BorderThickness=new Thickness(1),BorderBrush=panel,Margin=new Thickness(0,0,0,9)};
   body.Children.Add(t);return t;
  }
  Button ActionBtn(Panel body,string title,Action fn,bool primary=false){
   var b=ButtonOf(title,fn,primary?teal:panel,primary?dark:white);b.Margin=new Thickness(0,4,7,4);b.MinHeight=36;b.FontWeight=FontWeights.SemiBold;body.Children.Add(b);return b;
  }
  WrapPanel Bar(Panel body){var bar=new WrapPanel{Margin=new Thickness(0,5,0,3)};body.Children.Add(bar);return bar;}
  ListBox List(Panel body,int height=280){
   var list=new ListBox{Background=dark,Foreground=white,BorderBrush=panel,Height=height,Margin=new Thickness(0,2,0,9),Padding=new Thickness(6)};
   var style=new Style(typeof(ListBoxItem));
   style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(8,8,8,8)));
   var trig=new Trigger{Property=ListBoxItem.IsMouseOverProperty,Value=true};trig.Setters.Add(new Setter(Control.ForegroundProperty,dark));style.Triggers.Add(trig);
   var selected=new Trigger{Property=ListBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Control.ForegroundProperty,dark));style.Triggers.Add(selected);
   list.ItemContainerStyle=style;body.Children.Add(list);return list;
  }
  void ShowMenu(Button anchor,List<(string title,Action fn)> items){
   var m=Flyout(anchor,anchor==null?260:360);
   foreach(var a in items)Command(m,anchor==null?"\uE8A7":"\uE8B7",a.title,"",a.fn);
   OpenMenu(m);
  }
  void Context(Tab t){
   var entries=new List<(string,Action)>{("Sekmeyi aç",()=>Select(t)),("Sekmeyi çoğalt",()=>New(t.Url)),("Sekmeyi kapat",()=>Close(t))};
   if(t.Core!=null)entries.Insert(1,(t.Muted?"Sesi aç":"Sekmeyi sessize al",()=>{if(t.Core!=null){t.Core.IsMuted=t.Muted=!t.Muted;Refresh();}}));
   ShowMenu(null,entries);
  }
  void TabList()=>ShowMenu(Btn("AllTabs"),tabs.Select(t=>(t.Title.Length>50?t.Title.Substring(0,50)+"…":t.Title,(Action)(()=>Select(t)))).ToList());
  void Links(bool fav){
   var source=fav?p.Stars:p.History;
   Window d=Dialog(fav?"Favoriler":"Geçmiş",720);var body=Body(d);
   var search=Field(body,"Başlık veya adrese göre ara");var list=List(body);var count=Note("");body.Children.Add(count);
   void Filter(){
    string q=search.Text.Trim();var found=source.Where(l=>l.ToString().IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
    list.ItemsSource=found;count.Text=found.Count+" kayıt";if(found.Count>0)list.SelectedIndex=0;
   }
   void Open(bool tab){if(list.SelectedItem is Link l){d.Close();if(tab)New(l.Url);else Navigate(l.Url);}}
   Filter();search.TextChanged+=(s,e)=>Filter();list.MouseDoubleClick+=(s,e)=>Open(false);
   var bar=Bar(body);ActionBtn(bar,"Aç",()=>Open(false),true).IsDefault=true;ActionBtn(bar,"Yeni sekmede aç",()=>Open(true));
   ActionBtn(bar,"Kaldır",()=>{if(list.SelectedItem is Link l){source.Remove(l);Purge();UpdateHome();Refresh();Filter();}});
   if(!fav)ActionBtn(bar,"Geçmişi sil",()=>{if(Yes(d,"TURAN geçmiş listesi silinsin mi?")){source.Clear();closed.Clear();Purge();Filter();}});
   d.Loaded+=(s,e)=>search.Focus();d.ShowDialog();
  }
  void Settings(){
   var d=Dialog("Ayarlar ve gizlilik",565);var body=Body(d);
   ComboBox Choice(string title,string[] options,int selected){
    body.Children.Add(Note(title));var c=new ComboBox{ItemsSource=options,SelectedIndex=selected,Padding=new Thickness(8),Margin=new Thickness(0,0,0,12)};body.Children.Add(c);return c;
   }
   var provider=Choice("Arama motoru",Profile.Engines,p.Provider);
   var idle=new[]{0,1,2,5,10,30};
   var minutes=Choice("Arka plan sekmelerini uyut",idle.Select(n=>n==0?"Kapalı":n+" dakika sonra").ToArray(),Array.IndexOf(idle,p.Idle));
   body.Children.Add(Note("Ses çalan veya yüklenen sekmeler açık kalır. İndirme sırasında yeni sekmeler uyutulmaz."));
   CheckBox Check(string title,bool value){
    var c=new CheckBox{Content=title,Foreground=white,IsChecked=value,Margin=new Thickness(0,6,0,8)};body.Children.Add(c);return c;
   }
   var history=Check("TURAN geçmişinde son 500 adresi tut",p.Remember);
   var restore=Check("Açılışta son sekmeleri geri getir (en fazla 50 adres)",p.Restore);
   var updates=Check("Yeni sürümleri GitHub'dan otomatik kontrol et",p.CheckUpdates);
   ActionBtn(body,"Varsayılan tarayıcı olarak ayarla",()=>RegisterBrowser(d));
   body.Children.Add(Note("Favoriler, geçmiş ve açık sekme adresleri yerel profilde şifresiz tutulur. WebView2 ayrıca site verilerini saklayabilir."));
   var clear=ActionBtn(body,"Geçmişi, çerezleri ve önbelleği temizle",()=>{});
   clear.Click+=async(s,e)=>{
    if(inProgress>0){MessageBox.Show(d,"Önce indirmelerin tamamlanmasını bekleyin.");return;}
    if(!Yes(d,"Tüm web sekmeleri kapatılacak ve site oturumları sonlanacak. Favoriler ve parola kasası korunacak. Devam edilsin mi?"))return;
    d.IsEnabled=false;
    try{
     if(environment==null||environment.IsFaulted)environment=CoreWebView2Environment.CreateAsync(null,Path.Combine(root,"WebView2"),new CoreWebView2EnvironmentOptions{Language="tr-TR"});
     var env=await environment;
     var temp=new Microsoft.Web.WebView2.Wpf.WebView2{Visibility=Visibility.Hidden};pages.Children.Add(temp);
     try{
      await temp.EnsureCoreWebView2Async(env);var old=tabs.ToArray();New();foreach(var t in old)Close(t);
      closed.Clear();downloads.Clear();p.History.Clear();Purge();
      await temp.CoreWebView2.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllProfile);
      clear.Content="Temizlendi";
     }finally{pages.Children.Remove(temp);temp.Dispose();}
    }catch(Exception ex){MessageBox.Show(d,"Temizlik tamamlanamadı. "+ex.Message);}finally{d.IsEnabled=true;}
   };
   var actions=Bar(body);ActionBtn(actions,"Ayarları kaydet",()=>{p.Provider=provider.SelectedIndex;p.Idle=idle[minutes.SelectedIndex];p.Remember=history.IsChecked==true;p.Restore=restore.IsChecked==true;p.CheckUpdates=updates.IsChecked==true;
    if(!p.Remember)p.History.Clear();if(p.Idle==0)foreach(var t in tabs.Where(x=>x.Sleeping)){t.Core?.Resume();t.Sleeping=false;}
    if(p.Remember)Save();else Purge();UpdateHome();Refresh();d.Close();},true);
   ActionBtn(actions,"Vazgeç",d.Close);
   body.Children.Add(Note("TURAN Coin "+BrowserUpdate.Current+"   •   Windows x64   •   WebView2\n"+root));d.ShowDialog();
  }
 }
}
