using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Turan {
 partial class Browser {
  ContextMenu currentMenu;
  ContextMenu Flyout(Button anchor,double width){
   var m=new ContextMenu{
    Style=(Style)w.FindResource("flyout"),PlacementTarget=anchor,Width=width,
    MaxHeight=Math.Max(260,Math.Min(w.ActualHeight-128,SystemParameters.WorkArea.Height-110)),
    Placement=anchor==null?PlacementMode.MousePoint:PlacementMode.Bottom
   };
   if(anchor!=null){m.HorizontalOffset=anchor.ActualWidth-width;m.VerticalOffset=8;}
   m.Closed+=(s,e)=>{if(currentMenu==m)currentMenu=null;};
   return m;
  }
  void Command(ContextMenu m,string glyph,string title,string keys,Action run,bool enabled=true){
   var item=new MenuItem{Header=title,Tag=glyph,InputGestureText=keys,Style=(Style)w.FindResource("flyItem"),IsEnabled=enabled};
   if(title=="Çıkış")item.Foreground=red;
   item.Click+=(s,e)=>{m.IsOpen=false;w.Dispatcher.BeginInvoke(run);};
   m.Items.Add(item);
  }
  void Rule(ContextMenu m){
   var line=new Separator{Height=1,Margin=new Thickness(10,5,10,5),Background=ColorOf("#2C4657")};
   var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.BackgroundProperty,ColorOf("#2C4657"));
   line.Template=new ControlTemplate(typeof(Separator)){VisualTree=border};m.Items.Add(line);
  }
  void OpenMenu(ContextMenu m){
   if(currentMenu!=null)currentMenu.IsOpen=false;
   currentMenu=m;m.IsOpen=true;
  }
  ContextMenu MainMenu(){
   var m=Flyout(Btn("Menu"),340);
   bool web=active.Core!=null;
   Command(m,"\uE710","Yeni sekme","Ctrl+T",()=>New());
   Command(m,"\uE7A7","Kapatılan sekmeyi aç","Ctrl+Shift+T",()=>{if(closed.Count>0)New(closed.Pop());},closed.Count>0);
   Rule(m);
   Command(m,"\uE734","Favoriler","Ctrl+Shift+O",()=>Links(true));
   Command(m,"\uE81C","Geçmiş","Ctrl+H",()=>Links(false));
   Command(m,"\uE896","İndirmeler","Ctrl+J",Downloads);
   Command(m,"\uE8D7","Parola kasası ve yedekler","Ctrl+Shift+K",Passwords);
   Rule(m);
   Command(m,"\uE8A3","Yakınlaştır","Ctrl++",()=>Zoom(.1),web);
   Command(m,"\uE71F","Uzaklaştır","Ctrl+−",()=>Zoom(-.1),web);
   Command(m,"\uE9A6","Gerçek boyut","Ctrl+0",()=>Zoom(0),web);
   Command(m,"\uE740","Tam ekran","F11",ToggleFullScreen);
   Command(m,"\uE749","Yazdır","Ctrl+P",()=>active.Core?.ShowPrintUI(),web);
   Rule(m);
   Command(m,"\uE708","Arka plan sekmelerini uyut","",SleepOthers,tabs.Count>1);
   Command(m,"\uE713","Ayarlar ve gizlilik","",Settings);
   Command(m,"\uE72C","Güncellemeleri kontrol et","",()=>{_ = CheckUpdates(true);});
   Command(m,"\uE7E8","Çıkış","Alt+F4",w.Close);
   return m;
  }
  void Menu()=>OpenMenu(MainMenu());
 }
}
