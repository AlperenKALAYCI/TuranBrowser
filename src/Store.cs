using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace Turan {
 public class Link {
  public string Name{get;set;} public string Url{get;set;}
  public override string ToString()=>Name+"    ·    "+Url;
 }
 public class Profile {
  public int Provider{get;set;}=1; public int Idle{get;set;}=2;
  public int SearchVersion{get;set;}
  public bool CheckUpdates{get;set;}=true;
  public bool Remember{get;set;}=true; public bool Restore{get;set;}=false;
  public List<Link> Stars{get;set;}=new List<Link>();
  public List<Link> History{get;set;}=new List<Link>();
  public List<string> Session{get;set;}=new List<string>();
  public static readonly string[] Engines={"DuckDuckGo","Google","Bing"};
  public static readonly string[] Prefix={"https://duckduckgo.com/?q=","https://www.google.com/search?q=","https://www.bing.com/search?q="};
  public static bool Valid(string url)=> !string.IsNullOrWhiteSpace(url) && url.Length<=8192 && Uri.TryCreate(url,UriKind.Absolute,out var uri) && (uri.Scheme=="https"||uri.Scheme=="http") && uri.UserInfo=="" && !string.IsNullOrEmpty(uri.Host) && !url.Any(char.IsControl);
  public static string Site(string url) {
   if(!Valid(url))return "";
   var uri=new Uri(url);
   return uri.Scheme+"://"+uri.IdnHost+(uri.IsDefaultPort?"":":"+uri.Port);
  }
  public string Parse(string q) {
   q=q.Trim(); if(q==""||q.Length>4096)return null;
   if(Valid(q))return new Uri(q).AbsoluteUri;
   if(!q.Any(char.IsWhiteSpace)) {
    if((q.Contains(".")||q.StartsWith("localhost")||q.StartsWith("["))&& Valid("https://"+q)&& !q.Contains("://"))return new Uri("https://"+q).AbsoluteUri;
    if(q.Contains("://")||System.Text.RegularExpressions.Regex.IsMatch(q,@"^[a-zA-Z][\w+.-]*:"))return null;
   }
   return Prefix[Provider]+Uri.EscapeDataString(q);
  }
  // Bozuk profil kenara alınır; yedek, o da yoksa temiz profil kullanılır.
  public static Profile LoadSafe(string path,out string warning){
   warning=null;
   bool Damaged(Exception ex)=>ex is ArgumentException||ex is InvalidDataException||ex is InvalidOperationException||ex is FormatException||ex is InvalidCastException||ex is NullReferenceException||ex is OverflowException;
   string backup=path+".bak";
   if(File.Exists(path)){
    try{return Load(path);}
    catch(Exception ex) when(Damaged(ex)){File.Move(path,path+".bozuk-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));}
   }else if(!File.Exists(backup))return Load(path);
   if(File.Exists(backup)){
    try{var old=Load(backup);warning="Profil dosyası okunamadı. Son yedek geri yüklendi.";return old;}
    catch(Exception ex) when(Damaged(ex)){}
   }
   warning="Profil dosyası okunamadı. Temiz bir profille açıldı; bozuk dosya profil klasöründe saklandı.";
   return new Profile{SearchVersion=1};
  }
  public static Profile Load(string path){
   if(!File.Exists(path))return new Profile{SearchVersion=1};
   var p=Store.Json().Deserialize<Profile>(File.ReadAllText(path));
   if(p==null||p.Provider<0||p.Provider>=Engines.Length||!new[]{0,1,2,5,10,30}.Contains(p.Idle)||p.Stars==null||p.History==null||p.Session==null)throw new InvalidDataException();
   if(p.SearchVersion==0 && p.Provider==0)p.Provider=1;
   p.SearchVersion=1;
   p.History=p.History.Where(x=>x!=null&&Valid(x.Url)).Take(500).ToList();
   p.Stars=p.Stars.Where(x=>x!=null&&Valid(x.Url)).ToList();
   p.Session=p.Session.Where(Valid).Take(50).ToList();return p;
  }
 }
 public class Login {
  public string Site{get;set;}
  public string User{get;set;}
  public string Secret{get;set;}
  public override string ToString()=>Site+"    ·    "+User;
  public bool Same(Login x)=>Site==x.Site&&User==x.User;
 }
 public static class Store {
  public static JavaScriptSerializer Json()=>new JavaScriptSerializer{MaxJsonLength=16777216,RecursionLimit=10};
  public static void Atomic(string path,byte[] data,string backup=null){
   string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   try {
    using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(data,0,data.Length);f.Flush(true);}
    if(File.Exists(path))File.Replace(tmp,path,backup);else File.Move(tmp,path);
   } finally {if(File.Exists(tmp))File.Delete(tmp);}
  }
  public static byte[] Random(int len){var b=new byte[len];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);return b;}
  public static string Generate(){
   const string alphabet="ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%+-_";
   while(true){
    var sb=new StringBuilder();
    foreach(var b in Random(64))if(b<256/alphabet.Length*alphabet.Length){sb.Append(alphabet[b%alphabet.Length]);if(sb.Length==24)break;}
    string s=sb.ToString();if(s.Length==24&&s.Any(char.IsUpper)&&s.Any(char.IsLower)&&s.Any(char.IsDigit)&&s.Any(c=>!char.IsLetterOrDigit(c)))return s;
   }
  }
  [DllImport("bcrypt.dll",CharSet=CharSet.Unicode)]static extern int BCryptOpenAlgorithmProvider(out IntPtr h,string a,string impl,uint flags);
  [DllImport("bcrypt.dll")]static extern int BCryptDeriveKeyPBKDF2(IntPtr h,byte[] p,int pl,byte[] s,int sl,ulong iter,[Out] byte[] key,int size,uint flags);
  [DllImport("bcrypt.dll")]static extern int BCryptCloseAlgorithmProvider(IntPtr h,uint flags);
  public static void Erase(byte[] a){if(a!=null)Array.Clear(a,0,a.Length);}
  public static byte[] Derive(string password,byte[] salt){
   byte[] p=Encoding.UTF8.GetBytes(password),key=new byte[64];IntPtr h=IntPtr.Zero;
   try{
    if(BCryptOpenAlgorithmProvider(out h,"SHA256",null,8)!=0||BCryptDeriveKeyPBKDF2(h,p,p.Length,salt,salt.Length,600000,key,64,0)!=0)throw new CryptographicException();
    return key;
   }finally{Erase(p);if(h!=IntPtr.Zero)BCryptCloseAlgorithmProvider(h,0);}
  }
 }
 // TCV1 = magic(4), salt(16), IV(16), ciphertext, HMAC-SHA256(32).
 // Encrypt then authenticate the whole header and ciphertext. Split independent keys.
 public sealed class Vault:IDisposable {
  readonly byte[] salt,enc,mac;
  static readonly byte[] Header=Encoding.ASCII.GetBytes("TCV1");
  public List<Login> Items=new List<Login>();
  Vault(string pass,byte[] s){
   salt=s;byte[] key=Store.Derive(pass,s);enc=key.Take(32).ToArray();mac=key.Skip(32).ToArray();Store.Erase(key);
  }
  public static Vault Create(string pass){
   if(pass==null||pass.Length<12||pass.Length>256||string.IsNullOrWhiteSpace(pass))throw new ArgumentException("En az 12 karakterli bir parola girin.");
   return new Vault(pass,Store.Random(16));
  }
  public byte[] Seal(List<Login> items){
   byte[] data=Encoding.UTF8.GetBytes(Store.Json().Serialize(items));
   try{
    if(data.Length>16000000||items.Count>10000)throw new InvalidDataException();
    using(var a=Aes.Create())using(var m=new MemoryStream())using(var auth=new HMACSHA256(mac)){
     a.Mode=CipherMode.CBC;a.Padding=PaddingMode.PKCS7;a.Key=enc;a.GenerateIV();
     foreach(var b in new[]{Header,salt,a.IV})m.Write(b,0,b.Length);
     using(var transform=a.CreateEncryptor()){
      var c=transform.TransformFinalBlock(data,0,data.Length);m.Write(c,0,c.Length);
     }
     var tag=auth.ComputeHash(m.ToArray());m.Write(tag,0,tag.Length);return m.ToArray();
    }
   }finally{Store.Erase(data);}
  }
  public void Save(string path,List<Login> next){Store.Atomic(path,Seal(next));Items=next;}
  public static Vault Open(string path,string pass){
   if(new FileInfo(path).Length>16777216)throw new InvalidDataException();
   byte[] b=File.ReadAllBytes(path);
   if(b.Length<84||!b.Take(4).SequenceEqual(Header)||(b.Length-68)%16!=0)throw new InvalidDataException();
   var v=new Vault(pass,b.Skip(4).Take(16).ToArray());
   try {
    using(var auth=new HMACSHA256(v.mac)){
     var tag=auth.ComputeHash(b,0,b.Length-32);int diff=0;
     for(int i=0;i<32;i++)diff|=tag[i]^b[b.Length-32+i];if(diff!=0)throw new CryptographicException();
    }
    using(var a=Aes.Create()){
     a.Mode=CipherMode.CBC;a.Padding=PaddingMode.PKCS7;a.Key=v.enc;a.IV=b.Skip(20).Take(16).ToArray();
     using(var t=a.CreateDecryptor()){
      byte[] bytes=t.TransformFinalBlock(b,36,b.Length-68);
      try{v.Items=Store.Json().Deserialize<List<Login>>(Encoding.UTF8.GetString(bytes));}finally{Store.Erase(bytes);}
     }
    }
    if(v.Items==null||v.Items.Count>10000||v.Items.Any(x=>x==null||!Profile.Valid(x.Site)||Profile.Site(x.Site)!=x.Site||string.IsNullOrWhiteSpace(x.User)||x.User.Length>512||string.IsNullOrEmpty(x.Secret)||x.Secret.Length>4096))throw new InvalidDataException();
    return v;
   } catch{v.Dispose();throw;}
  }
  public void Dispose(){Store.Erase(enc);Store.Erase(mac);Items.Clear();}
 }
}
