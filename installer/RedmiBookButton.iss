#define AppName "Redmi Book Button"
#define AppVersion "1.0.0"
#define AppExeName "RedmiBookButton.App.exe"
#define AppPublisher "Redmi Book Button"

[Setup]
AppId={{7F86B78F-61E7-4F03-8EA3-8B1CA4B5D129}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppComments=Requires .NET 10 Windows Desktop Runtime (x64)
DefaultDirName={localappdata}\Programs\RedmiBookButton
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\artifacts\installer
OutputBaseFilename=RedmiBookButton-Setup-{#AppVersion}
SetupIconFile=..\src\RedmiBookButton.App\Assets\active.ico
UninstallDisplayIcon={app}\{#AppExeName}
VersionInfoVersion=1.0.0.0
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Installer
VersionInfoProductName={#AppName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
english.WelcomeLabel2=This setup installs {#AppName} for the current Windows user. The .NET 10 Windows Desktop Runtime (x64) is required and is not included.

[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"; WorkingDir: "{app}"; IconFilename: "{app}\Assets\active.ico"
