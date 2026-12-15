using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Win32;
namespace Turan {
 partial class Browser {
  [DllImport("user32.dll")]static extern uint GetClipboardSequenceNumber();
  uint clipId;
  DispatcherTimer clearTimer;
  void ClearCopy(){
   clearTimer?.Stop();if(clipId==0)return;
   try{if(GetClipboardSequenceNumber()==clipId)Clipboard.Clear();}catch(COMException){}clipId=0;
  }
  void CopySecret(string value,Window owner){
   try{
    var data=new DataObject();
    data.SetData(DataFormats.UnicodeText,value);
    data.SetData("ExcludeClipboardContentFromMonitorProcessing",new MemoryStream(new byte[4]));
    data.SetData("CanIncludeInClipboardHistory",new MemoryStream(new byte[4]));
    data.SetData("CanUploadToCloudClipboard",new MemoryStream(new byte[4]));
    Clipboard.SetDataObject(data,true);clipId=GetClipboardSequenceNumber();
    if(clearTimer==null){clearTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(20)};clearTimer.Tick+=(s,e)=>ClearCopy();}
    clearTimer.Stop();clearTimer.Start();
   }catch(Exception){MessageBox.Show(owner,"Pano kullanılamıyor. Yeniden deneyin.");}
  }
  string AskPass(Window parent,string title,string note,bool create){
   var d=Dialog(title,490,parent);var b=Body(d);b.Children.Add(Note(note));
   var pass=Password(b,create?"Yeni parola  ·  En az 12 karakter":"Parola");
   var again=create?Password(b,"Parolayı doğrula"):null;
   var warn=Note("");warn.Foreground=red;b.Children.Add(warn);
   string answer=null;
   var row=Bar(b);ActionBtn(row,create?"Onayla":"Kilidi aç",()=>{
    if(pass.Password.Length<12||string.IsNullOrWhiteSpace(pass.Password)){warn.Text="En az 12 karakter girin.";return;}
    if(create&&again.Password!=pass.Password){warn.Text="Parolalar uyuşmuyor.";return;}
    answer=pass.Password;d.Close();
   },true).IsDefault=true;
   ActionBtn(row,"Vazgeç",d.Close);d.Loaded+=(s,e)=>pass.Focus();d.ShowDialog();pass.Clear();again?.Clear();return answer;
  }
  void Passwords(){
   bool first=!File.Exists(vaultFile);
   string pass=AskPass(w,first?"Parola kasası oluştur":"Parola kasası",first?"Ana parolanı güvenli bir yerde sakla. Unutursan mevcut kasa açılamaz. Yedeği içe aktarmak için önce boş bir kasa oluştur.":"Kasaya erişmek için ana parolanı gir. Pencere kapanınca kasa kilitlenir.",first);
   if(pass==null)return;
   try{
    using(var vault=first?Vault.Create(pass):Vault.Open(vaultFile,pass)){
     if(first)vault.Save(vaultFile,new List<Login>());
     pass=null;Manage(vault);
    }
   }catch(Exception ex){Failure(w,ex);}
  }
  void Failure(Window d,Exception ex){
   MessageBox.Show(d,ex is CryptographicException||ex is InvalidDataException?"Parola yanlış veya dosya geçersiz. İşlem tamamlanamadı.":ex.Message,"Parola kasası",MessageBoxButton.OK,MessageBoxImage.Warning);
  }
  void Manage(Vault vault){
   Window d=Dialog("Parola kasası",715);var b=Body(d);var current=Profile.Site(active.Url);
   var site=Label(current==""?"Yerel kasa":"Geçerli adres   "+current,14,teal);b.Children.Add(site);
   var q=Field(b,"Site veya kullanıcı adına göre ara");
   var list=List(b,212);
   var msg=Note("");b.Children.Add(msg);
   void Filter(){
    var shown=vault.Items.Where(x=>x.ToString().IndexOf(q.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).OrderByDescending(x=>x.Site==current).ThenBy(x=>x.Site).ToList();
    list.ItemsSource=shown;if(shown.Count>0)list.SelectedIndex=0;msg.Text=shown.Count+" kayıt   •   Kasa kapandığında veya 3 dakika işlem yapılmadığında kilitlenir.";
   }
   void Safe(Action act){try{act();}catch(Exception ex){Failure(d,ex);}}
   void Edit(Login old){
    var dlg=Dialog(old==null?"Yeni giriş":"Girişi düzenle",525,d);var form=Body(dlg);
    var url=Field(form,"Web sitesi  ·  Yalnızca site kökü saklanır",old?.Site??current,2048);
    var user=Field(form,"Kullanıcı adı veya e-posta",old?.User??"");
    var sec=Password(form,"Site şifresi",4096);if(old!=null)sec.Password=old.Secret;
    var info=Note("Bu bilgiler yalnızca kasaya kaydedilir. Site şifren otomatik değişmez.");form.Children.Add(info);
    var tools=Bar(form);
    ActionBtn(tools,"Şifre üret",()=>{sec.Password=Store.Generate();info.Text="24 karakterli yeni şifre üretildi. Kaydedip kopyalayabilirsin.";});
    ActionBtn(tools,"Kopyala",()=>{if(sec.Password.Length>0)CopySecret(sec.Password,dlg);});
    var controls=Bar(form);
    ActionBtn(controls,"Kaydet",()=>{
     string s=url.Text.Trim();if(!s.Contains("://"))s="https://"+s;
     var fresh=new Login{Site=Profile.Site(s),User=user.Text.Trim(),Secret=sec.Password};
     info.Foreground=red;
     if(fresh.Site==""||string.IsNullOrEmpty(fresh.User)||fresh.Secret.Length==0){info.Text="Geçerli site, kullanıcı adı ve şifre gerekli.";return;}
     if(vault.Items.Any(x=>x!=old&&x.Same(fresh))){info.Text="Bu site ve kullanıcı zaten kayıtlı. Mevcut kaydı düzenleyin.";return;}
     var next=vault.Items.Where(x=>x!=old).ToList();next.Add(fresh);
     try{vault.Save(vaultFile,next);dlg.Close();q.Clear();Filter();list.SelectedItem=fresh;list.ScrollIntoView(fresh);}
     catch(Exception ex){Failure(dlg,ex);}
    },true).IsDefault=true;ActionBtn(controls,"Vazgeç",dlg.Close);
    dlg.ShowDialog();sec.Clear();
   }
   void Backup(){
    if(vault.Items.Count==0){msg.Text="Yedeklemek için önce bir kayıt ekleyin.";return;}
    var file=new SaveFileDialog{Filter="TURAN şifreli yedek|*.turan",FileName="TURAN-"+DateTime.Now.ToString("yyyy-MM-dd-HHmm")+".turan",DefaultExt=".turan",AddExtension=true};
    if(file.ShowDialog(d)!=true)return;
    if(!file.FileName.EndsWith(".turan",StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Dosya uzantısı .turan olmalı.");
    var password=AskPass(d,"Yedeği şifrele","Yedek için güçlü bir parola belirle. Geri yüklemek için bu parola gerekecek. Yalnızca kasa kayıtları dahildir.",true);
    if(password==null)return;
    using(var copy=Vault.Create(password))copy.Save(file.FileName,vault.Items.ToList());
    msg.Text=vault.Items.Count+" kayıt şifreli olarak yedeklendi.";
   }
   void Restore(){
    var file=new OpenFileDialog{Filter="TURAN şifreli yedek|*.turan",CheckFileExists=true};
    if(file.ShowDialog(d)!=true)return;
    var password=AskPass(d,"Yedeği aç","Dosyayı oluştururken seçtiğin yedek parolasını gir.",false);if(password==null)return;
    using(var source=Vault.Open(file.FileName,password)){
     var next=Merge(vault.Items,source.Items);
     int n=next.Count-vault.Items.Count;
     if(n==0){msg.Text="Eklenecek yeni kayıt yok. Aynı site ve kullanıcı adına ait kayıtlar korundu.";return;}
     if(!Yes(d,n+" kayıt eklenecek. Mevcut site ve kullanıcı eşleşmeleri korunacak. Devam edilsin mi?"))return;
     vault.Save(vaultFile,next);q.Clear();Filter();msg.Text=n+" kayıt geri yüklendi.";
    }
   }
   Filter();q.TextChanged+=(s,e)=>Filter();var bar=Bar(b);
   ActionBtn(bar,"+ Yeni kayıt",()=>Edit(null),true);
   ActionBtn(bar,"Düzenle",()=>{if(list.SelectedItem is Login x)Edit(x);});
   ActionBtn(bar,"Kullanıcıyı kopyala",()=>{if(list.SelectedItem is Login x)CopySecret(x.User,d);});
   ActionBtn(bar,"Şifreyi kopyala",()=>{
    if(!(list.SelectedItem is Login x))return;
    if((current!=x.Site||!current.StartsWith("https://"))&&!Yes(d,"Açık sayfa kayıtlı HTTPS adresiyle eşleşmiyor.\nKayıt: "+x.Site+"\nSayfa: "+(current==""?"Yeni sekme":current)+"\nYine de kopyalansın mı?"))return;
    CopySecret(x.Secret,d);d.Close();
   });
   ActionBtn(bar,"Sil",()=>Safe(()=>{if(list.SelectedItem is Login x&&Yes(d,x.Site+" • "+x.User+" kaydı silinsin mi?")){vault.Save(vaultFile,vault.Items.Where(i=>i!=x).ToList());Filter();}}));
   var tools2=Bar(b);
   ActionBtn(tools2,"Şifreli yedek al",()=>Safe(Backup));ActionBtn(tools2,"Geri yükle",()=>Safe(Restore));
   ActionBtn(tools2,"Ana parolayı değiştir",()=>Safe(()=>{
    var password=AskPass(d,"Yeni ana parola","Önceki yedeklerin parolası değişmez.",true);if(password==null)return;
    using(var replacement=Vault.Create(password))replacement.Save(vaultFile,vault.Items.ToList());
    d.Close();
   }));
   ActionBtn(tools2,"Kilitle",d.Close,true);
   b.Children.Add(Note("Şifreyi kopyaladıktan sonra adresi kontrol edip Ctrl+V ile yapıştır. Pano değişmezse 20 saniye sonra temizlenir. Diğer uygulamalar bu sırada panoyu okuyabilir."));
   var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};DateTime last=DateTime.UtcNow;
   System.Windows.Input.PreProcessInputEventHandler input=(s,e)=>{if(e.StagingItem.Input is System.Windows.Input.KeyboardEventArgs||e.StagingItem.Input is System.Windows.Input.MouseEventArgs)last=DateTime.UtcNow;};
   System.Windows.Input.InputManager.Current.PreProcessInput+=input;
   timer.Tick+=(s,e)=>{if((DateTime.UtcNow-last).TotalMinutes>=3){timer.Stop();d.Close();}};
   timer.Start();try{d.ShowDialog();}finally{timer.Stop();System.Windows.Input.InputManager.Current.PreProcessInput-=input;list.ItemsSource=null;}
  }
  static List<Login> Merge(List<Login> local,List<Login> imported){
   var next=local.ToList();var used=new HashSet<(string,string)>(next.Select(x=>(x.Site,x.User)));
   foreach(var x in imported)if(used.Add((x.Site,x.User)))next.Add(x);return next;
  }
 }
}
