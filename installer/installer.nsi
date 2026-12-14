Unicode true
!include "MUI2.nsh"
!include "FileFunc.nsh"

!define APPNAME "Quest APK Installer"
!define APPEXE "Quest APK Installer.exe"
!define APPVERSION "4.0.26"

Name "${APPNAME}"
OutFile "..\dist\Quest APK Installer Setup.exe"
InstallDir "$PROGRAMFILES64\${APPNAME}"
InstallDirRegKey HKLM "Software\${APPNAME}" "InstallDir"
RequestExecutionLevel admin
SetCompressor /SOLID lzma

VIProductVersion "${APPVERSION}.0"
VIAddVersionKey "ProductName" "${APPNAME}"
VIAddVersionKey "FileDescription" "${APPNAME} Setup"
VIAddVersionKey "FileVersion" "${APPVERSION}"
VIAddVersionKey "ProductVersion" "${APPVERSION}"
VIAddVersionKey "LegalCopyright" "Copyright (C) 2026"

!define MUI_ABORTWARNING
!define MUI_ICON "..\source\Assets\app.ico"
!define MUI_UNICON "..\source\Assets\app.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "assets\modern-wizard.bmp"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APPEXE}"
!define MUI_FINISHPAGE_RUN_TEXT "Start ${APPNAME} now"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ; The app is .NET Framework 4.8. Windows 11 has it; older Windows may not.
  ReadRegDWORD $0 HKLM "Software\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "${APPNAME} needs Microsoft .NET Framework 4.8. Install it first, then run this setup again."
    Abort
  ${EndIf}
FunctionEnd

Section "Install" SecInstall
  ; Close a running copy first. Windows can hold the old exe for a moment after
  ; the process ends, so wait before the copy.
  ExecWait '"$SYSDIR\taskkill.exe" /IM "${APPEXE}" /F'
  Sleep 2000
  SetShellVarContext all
  SetOutPath "$INSTDIR"
  File "app\${APPEXE}"
  ; A locked old exe can leave the old version in place. Stop and say so instead
  ; of reporting a good install with the wrong file.
  ${GetFileVersion} "$INSTDIR\${APPEXE}" $0
  StrCmp $0 "${APPVERSION}.0" +3
    MessageBox MB_OK|MB_ICONSTOP "The app file did not update. Close Quest APK Installer and run this setup again."
    Abort
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateDirectory "$SMPROGRAMS\${APPNAME}"
  CreateShortcut "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk" "$INSTDIR\${APPEXE}"
  CreateShortcut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\${APPEXE}"

  WriteRegStr HKLM "Software\${APPNAME}" "InstallDir" "$INSTDIR"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayName" "${APPNAME}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayVersion" "${APPVERSION}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "DisplayIcon" "$INSTDIR\${APPEXE}"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "NoModify" 1
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "NoRepair" 1
  WriteRegDWORD HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}" "EstimatedSize" 14000
SectionEnd

Section "Uninstall"
  SetShellVarContext all
  ; Close the app first, or a running exe cannot be deleted.
  ExecWait '"$SYSDIR\taskkill.exe" /IM "${APPEXE}" /F'
  Sleep 1500
  Delete "$INSTDIR\${APPEXE}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"

  Delete "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk"
  RMDir "$SMPROGRAMS\${APPNAME}"
  Delete "$DESKTOP\${APPNAME}.lnk"

  DeleteRegKey HKLM "Software\Microsoft\Windows\CurrentVersion\Uninstall\${APPNAME}"
  DeleteRegKey HKLM "Software\${APPNAME}"
SectionEnd
