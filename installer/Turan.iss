; TURAN Coin Tarayici - Inno Setup 6.3+ kurulum betigi
; Dogrudan derlemeyin; build.ps1 surumu ve kaynak klasoru parametre olarak gecer:
;   ISCC.exe /DAppVersion=1.1.0 /DSourceDir=..\bin /O..\artifacts installer\Turan.iss

#ifndef AppVersion
  #error AppVersion tanimli degil. build.ps1 kullanin veya /DAppVersion=X.Y.Z verin.
#endif
#ifndef SourceDir
  #define SourceDir "..\bin"
#endif

#define AppName "TURAN Coin Tarayıcı"
#define AppExe  "Turan.exe"

[Setup]
; AppId'yi ASLA degistirme: surum guncellemeleri ayni kimlikle uzerine kurulur.
AppId={{6F2B8C14-3A7D-4E59-9B61-5D0C7A21E8F3}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=TURAN Coin
VersionInfoVersion={#AppVersion}
VersionInfoProductName=TURAN Coin
VersionInfoDescription={#AppName} Kurulum
DefaultDirName={autopf}\TURAN Coin Browser
DefaultGroupName=TURAN Coin
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
SetupIconFile=..\src\Turan.ico
OutputBaseFilename=TURAN_Coin_{#AppVersion}_Setup_x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
; Varsayilan: kullanici bazli kurulum (yonetici gerekmez). Sihirbaz /ALLUSERS ile tum kullanicilara da kurabilir.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog commandline
AppMutex=Local\TuranCoinBrowser.v1
CloseApplications=yes
RestartApplications=no
UsePreviousTasks=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
turkish.DesktopIcon=Masaüstü kısayolu oluştur
turkish.LaunchApp=TURAN Coin Tarayıcı'yı başlat
turkish.OpenWebView2=Microsoft WebView2 Runtime indirme sayfasını aç (gerekli)
turkish.NeedNet48=TURAN Coin Tarayıcı için .NET Framework 4.8 gerekir.%n%nLütfen önce şu adresten kurun ve kurulumu yeniden çalıştırın:%nhttps://dotnet.microsoft.com/download/dotnet-framework/net48
turkish.AskRemoveData=Profil verileri (yer imleri, geçmiş, parola kasası, ayarlar) silinsin mi?%n%nKonum: %1%n%nParola kasasındaki kayıtlar geri getirilemez. Silmek istemiyorsanız Hayır'ı seçin.

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\Turan.exe";                              DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\Microsoft.Web.WebView2.Core.dll";        DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\Microsoft.Web.WebView2.Wpf.dll";         DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\WebView2Loader.dll";                     DestDir: "{app}"; Flags: ignoreversion
Source: "..\src\KULLANIM.txt";                                 DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.txt";                          DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\Kullanım kılavuzu"; Filename: "{app}\KULLANIM.txt"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent runasoriginaluser
Filename: "https://go.microsoft.com/fwlink/p/?LinkId=2124703"; Description: "{cm:OpenWebView2}"; Flags: shellexec postinstall skipifsilent unchecked runasoriginaluser; Check: not HasWebView2

[Code]
const
  WebView2Client = 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

function HasDotNet48: Boolean;
var
  Release: Cardinal;
begin
  // 528040 = .NET Framework 4.8 (Windows 10 May 2019 Update ve sonrasi)
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= 528040);
end;

function HasWebView2: Boolean;
var
  Version: String;
begin
  Result := False;
  if RegQueryStringValue(HKLM32, WebView2Client, 'pv', Version) then
    Result := (Version <> '') and (Version <> '0.0.0.0');
  if (not Result) and RegQueryStringValue(HKCU, WebView2Client, 'pv', Version) then
    Result := (Version <> '') and (Version <> '0.0.0.0');
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not HasDotNet48 then
  begin
    SuppressibleMsgBox(CustomMessage('NeedNet48'), mbCriticalError, MB_OK, IDOK);
    Result := False;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{localappdata}\TuranCoin\Browser');
    // Varsayilan olarak kullanici verisi korunur. Sessiz kaldirmada hic sorulmaz.
    if (not UninstallSilent) and DirExists(DataDir) then
      if MsgBox(FmtMessage(CustomMessage('AskRemoveData'), [DataDir]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(DataDir, True, True, True);
  end;
end;
