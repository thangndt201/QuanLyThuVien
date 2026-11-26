#define AppName "Quản lý Thư viện"
#define AppExe "QLThuVien.GUI.exe"
#define ReleaseDir "QLThuVien.GUI\bin\Release"
#define AppVersion GetFileVersion(ReleaseDir + "\" + AppExe)

[Setup]
AppId={{80C06CCA-DFAC-4BFC-B775-2A64ED7DE67F}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Nhóm 13
DefaultDirName={localappdata}\Programs\QuanLyThuVien
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
OutputDir=App
OutputBaseFilename=Setup_QuanLyThuVien_x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#AppExe}

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked

[Files]
Source: "{#ReleaseDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDir}\QLThuVien.BUS.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDir}\QLThuVien.DAL.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDir}\QLThuVien.ET.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ReleaseDir}\{#AppExe}.config"; DestDir: "{app}"; Flags: onlyifdoesntexist uninsneveruninstall
Source: "{#ReleaseDir}\Reports\DocGia.rpt"; DestDir: "{app}\Reports"; Flags: ignoreversion
Source: "{#ReleaseDir}\Reports\KhoanPhat.rpt"; DestDir: "{app}\Reports"; Flags: ignoreversion
Source: "{#ReleaseDir}\Reports\MuonTra.rpt"; DestDir: "{app}\Reports"; Flags: ignoreversion
Source: "{#ReleaseDir}\Reports\NhapSach.rpt"; DestDir: "{app}\Reports"; Flags: ignoreversion
Source: "{#ReleaseDir}\Reports\TinhTrangKho.rpt"; DestDir: "{app}\Reports"; Flags: ignoreversion
Source: "{#ReleaseDir}\Images\*"; DestDir: "{app}\Images"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExe}"; IconIndex: 0
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; IconFilename: "{app}\{#AppExe}"; IconIndex: 0; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent unchecked
