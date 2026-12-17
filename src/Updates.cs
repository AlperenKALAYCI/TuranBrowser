using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace Turan {
 sealed class BrowserUpdate {
  internal const string Repository = "AlperenKALAYCI/TuranBrowser";
  internal const string ReleaseRoot = "https://github.com/" + Repository + "/releases/";
  const string Api = "https://api.github.com/repos/" + Repository + "/releases/latest";
  const long MaxSetup = 128 * 1024 * 1024;
  static readonly HttpClient Http = CreateClient();
  internal static Version Current {
   get {
    var v=Assembly.GetExecutingAssembly().GetName().Version;
    return new Version(v.Major,v.Minor,v.Build);
   }
  }
  internal string Tag, Name, Digest, Download;
  internal long Size;
  static HttpClient CreateClient(){
   var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false});
   http.Timeout=TimeSpan.FromMinutes(3);
   http.DefaultRequestHeaders.UserAgent.ParseAdd("TuranBrowser-Updater/"+Current);
   return http;
  }
  public sealed class ReleaseData {
   public string tag_name {get;set;} public bool draft {get;set;} public bool prerelease {get;set;}
   public AssetData[] assets {get;set;}
  }
  public sealed class AssetData {
   public string name {get;set;} public string state {get;set;} public long size {get;set;}
   public string browser_download_url {get;set;} public string digest {get;set;}
  }
  internal static BrowserUpdate Parse(string json, Version current){
   var release=new JavaScriptSerializer{MaxJsonLength=512*1024,RecursionLimit=20}.Deserialize<ReleaseData>(json);
   if(release==null||release.draft||release.prerelease) return null;
   string tag=release.tag_name??"";
   if(!Regex.IsMatch(tag,@"\Av(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})\z")||
      !Version.TryParse(tag.Substring(1),out var next)) throw new InvalidDataException();
   if(next.CompareTo(current)<=0) return null;
   string name="TURAN_Coin_"+next+"_Setup_x64.exe";
   var assets=(release.assets??new AssetData[0]).Where(a=>a!=null&&a.name==name).ToArray();
   string expected=ReleaseRoot+"download/"+tag+"/"+name;
   if(assets.Length!=1||assets[0].state!="uploaded"||assets[0].size<=0||assets[0].size>MaxSetup||
      assets[0].browser_download_url!=expected||!Regex.IsMatch(assets[0].digest??"",@"\Asha256:[a-fA-F0-9]{64}\z"))
    throw new InvalidDataException();
   return new BrowserUpdate{Tag=tag,Name=name,Digest=assets[0].digest.Substring(7),Download=expected,Size=assets[0].size};
  }
  internal static async Task<BrowserUpdate> Check(){
   using(var requestDeadline=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(20)))
   using(var req=new HttpRequestMessage(HttpMethod.Get,Api)){
    req.Headers.Accept.ParseAdd("application/vnd.github+json");
    using(var res=await Http.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,requestDeadline.Token).ConfigureAwait(false)){
     res.EnsureSuccessStatusCode();
     using(var deadline=new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15)))
     using(var output=new MemoryStream()){
      await Copy(res,output,512*1024,deadline.Token).ConfigureAwait(false);
      return Parse(Encoding.UTF8.GetString(output.ToArray()),Current);
     }
    }
   }
  }
  internal static bool Cdn(Uri uri)=>uri!=null&&uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.IsDefaultPort&&
      string.IsNullOrEmpty(uri.UserInfo)&&string.IsNullOrEmpty(uri.Fragment)&&
      string.Equals(uri.Host,"release-assets.githubusercontent.com",StringComparison.OrdinalIgnoreCase);
  static async Task<long> Copy(HttpResponseMessage res, Stream output,long limit,System.Threading.CancellationToken token) {
   if(res.Content.Headers.ContentLength.GetValueOrDefault()>limit) throw new InvalidDataException();
   using(var input=await res.Content.ReadAsStreamAsync().ConfigureAwait(false)){
    var bytes=new byte[81920];long total=0;int n;
    while((n=await input.ReadAsync(bytes,0,bytes.Length,token).ConfigureAwait(false))>0){
     total+=n;if(total>limit)throw new InvalidDataException();
     await output.WriteAsync(bytes,0,n,token).ConfigureAwait(false);
    }
    return total;
   }
  }
  internal bool ValidFile(string file){
   using(var stream=File.OpenRead(file))
   using(var hash=SHA256.Create())
    return stream.Length==Size&&string.Equals(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-",""),Digest,StringComparison.OrdinalIgnoreCase);
  }
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
  static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr sec,uint disposition,uint flags,IntPtr template);
  internal static void MarkInternet(string file){
   // Keep the Windows reputation check for the unsigned, user-approved update.
   using(var handle=CreateFileW(file+":Zone.Identifier",0x40000000,0,IntPtr.Zero,2,0x80,IntPtr.Zero)){
    if(handle.IsInvalid)throw new IOException("Internet origin could not be recorded.");
    using(var stream=new FileStream(handle,FileAccess.Write)){
     byte[] mark=Encoding.ASCII.GetBytes("[ZoneTransfer]\r\nZoneId=3\r\n");
     stream.Write(mark,0,mark.Length);
    }
   }
  }
  internal async Task<string> Fetch() {
   string dir=Path.Combine(Path.GetTempPath(),"TuranUpdate-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(dir);
   string target=Path.Combine(dir,Name);
   try {
    Uri url=new Uri(Download);
    using(var deadline=new System.Threading.CancellationTokenSource(TimeSpan.FromMinutes(2))){
     for(int i=0;i<4;i++){
      using(var res=await Http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,deadline.Token).ConfigureAwait(false)){
       if((int)res.StatusCode>=300&&(int)res.StatusCode<400){
        var next=res.Headers.Location;
        if(!Cdn(next))throw new InvalidDataException();
        url=next;continue;
       }
       res.EnsureSuccessStatusCode();
       using(var f=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,true))
        if(await Copy(res,f,Size,deadline.Token).ConfigureAwait(false)!=Size)throw new InvalidDataException();
       if(!ValidFile(target))throw new InvalidDataException();
       MarkInternet(target);
       return target;
      }
     }
    }
    throw new InvalidDataException();
   }catch{Discard(target);throw;}
  }
  internal static void Discard(string file){
   try{if(File.Exists(file))File.Delete(file);Directory.Delete(Path.GetDirectoryName(file),false);}catch(IOException){}catch(UnauthorizedAccessException){}
  }
  internal static string InstallMode(){
   const string key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{6F2B8C14-3A7D-4E59-9B61-5D0C7A21E8F3}_is1";
   try{
    string exe=Path.GetFullPath(Assembly.GetExecutingAssembly().Location);
    foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
     using(var root=RegistryKey.OpenBaseKey(hive,RegistryView.Registry64))
     using(var entry=root.OpenSubKey(key)){
      string dir=entry?.GetValue("InstallLocation") as string;
      if(!string.IsNullOrWhiteSpace(dir)&&Path.IsPathRooted(dir)&&string.Equals(exe,Path.GetFullPath(Path.Combine(dir,"Turan.exe")),StringComparison.OrdinalIgnoreCase))
       return hive==RegistryHive.CurrentUser?"/CURRENTUSER":"/ALLUSERS";
     }
   }catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}catch(ArgumentException){}catch(IOException){}
   return null;
  }
 }

 partial class Browser {
  readonly DispatcherTimer updateClock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
  bool updateBusy;
  string notifiedTag, pendingUpdatePath, pendingUpdateMode;
  void StartUpdateChecks(){
   if(testing)return;
   updateClock.Tick+=async(s,e)=>{
    updateClock.Interval=TimeSpan.FromHours(6);
    await CheckUpdates(false);
   };
   w.Loaded+=(s,e)=>updateClock.Start();
   w.Closed+=(s,e)=>updateClock.Stop();
  }
  static void OpenRelease(string tag){
   Process.Start(new ProcessStartInfo(BrowserUpdate.ReleaseRoot+"tag/"+tag){UseShellExecute=true})?.Dispose();
  }
  void UpdateNote(string message)=>MessageBox.Show(w,message,"TuranBrowser | Güncellemeler",MessageBoxButton.OK,MessageBoxImage.Information);
  bool UpdateYes(string message)=>MessageBox.Show(w,message,"TuranBrowser | Güncellemeler",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
  async Task CheckUpdates(bool manual){
   if(testing||closing)return;
   if(!manual&&!p.CheckUpdates)return;
   if(updateBusy){if(manual)UpdateNote("Güncelleme kontrolü veya indirmesi zaten sürüyor.");return;}
   updateBusy=true;
   string downloaded=null;
   try{
    var update=await BrowserUpdate.Check();
    if(closing)return;
    if(update==null){if(manual)UpdateNote("TuranBrowser "+BrowserUpdate.Current+" güncel.");return;}
    if(!manual&&notifiedTag==update.Tag)return;
    notifiedTag=update.Tag;
    string mode=BrowserUpdate.InstallMode();
    if(mode==null){
     if(UpdateYes(update.Tag+" hazır. Taşınabilir ZIP sürümünü indirmek için resmi GitHub sürüm sayfası açılsın mı?"))
      OpenRelease(update.Tag);
     return;
    }
    if(!UpdateYes(update.Tag+" hazır. Kurulum dosyası GitHub'dan indirilsin mi? Kurulum için ayrıca onay istenecek."))return;
    downloaded=await update.Fetch();
    if(closing)return;
    if(inProgress>0){
     UpdateNote("Tarayıcıda indirmeler sürüyor. Bitince menüden güncellemeyi yeniden kontrol et.");
     return;
    }
    if(!UpdateYes("Kurulum dosyasının SHA-256 özeti doğrulandı. Dosya kod imzası taşımıyorsa Windows uyarı gösterebilir.\n\nTarayıcı kapatılıp normal kurulum sihirbazı açılsın mı?"))return;
    pendingUpdatePath=downloaded;
    pendingUpdateMode=mode;
    try{w.Close();}finally{
     if(closing)downloaded=null;
     else {pendingUpdatePath=null;pendingUpdateMode=null;}
    }
   }catch(HttpRequestException){if(manual&&!closing)UpdateNote("GitHub'a ulaşılamadı veya sürüm bilgisi alınamadı. Daha sonra tekrar dene.");}
   catch(Exception ex) when(ex is InvalidOperationException||ex is ArgumentException||ex is IOException||ex is InvalidDataException||ex is UnauthorizedAccessException||ex is OperationCanceledException||ex is System.ComponentModel.Win32Exception){
    if(!closing&&(manual||notifiedTag!=null)) UpdateNote("Güncelleme doğrulanamadı veya indirilemedi. Kurulum başlatılmadı.");
   }finally{
    if(downloaded!=null)BrowserUpdate.Discard(downloaded);
    updateBusy=false;
   }
  }
  static void LaunchApprovedUpdate(string file,string mode){
   try{Process.Start(new ProcessStartInfo(file,mode){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(file)})?.Dispose();}
   catch(System.ComponentModel.Win32Exception){
    MessageBox.Show("Kurulum açılmadı. Güncellemeyi tarayıcı menüsünden yeniden deneyebilirsin.","TuranBrowser");
    BrowserUpdate.Discard(file);
   }
  }
 }
}

