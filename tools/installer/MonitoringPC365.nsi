Unicode true
RequestExecutionLevel admin
ManifestSupportedOS all
Name "MonitoringPC365 ${AppVersion}"
OutFile "${Output}"
SetCompressor zlib
VIProductVersion "${AppVersion}.0"
VIAddVersionKey "ProductName" "MonitoringPC365"
VIAddVersionKey "FileDescription" "Instalace MonitoringPC365"
VIAddVersionKey "FileVersion" "${AppVersion}"
VIAddVersionKey "LegalCopyright" "Copyright © 2026 Radek Vlach"

!include "LogicLib.nsh"
!include "nsDialogs.nsh"
!include "WinVer.nsh"
!include "x64.nsh"
!include "${Stage}\manifest.nsh"
!define AppKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\MonitoringPC365"
!define Link "$SMPROGRAMS\MonitoringPC365.lnk"
!define Target "$PROGRAMFILES64\MonitoringPC365"
Var ShortcutAttempted
Var RegistrationAttempted

Page custom ConfirmInstallation
Page instfiles
UninstPage uninstConfirm
UninstPage instfiles
LoadLanguageFile "${NSISDIR}\Contrib\Language files\Czech.nlf"
LoadLanguageFile "${NSISDIR}\Contrib\Language files\English.nlf"
LangString Unsupported ${LANG_CZECH} "Instalace vyžaduje Windows 11 x64."
LangString Unsupported ${LANG_ENGLISH} "Setup requires Windows 11 x64."
LangString ConfirmInstall ${LANG_CZECH} "Nainstalovat MonitoringPC365 ${AppVersion} pro všechny uživatele do $INSTDIR?"
LangString ConfirmInstall ${LANG_ENGLISH} "Install MonitoringPC365 ${AppVersion} for all users in $INSTDIR?"
LangString Redirected ${LANG_CZECH} "Cesta obsahuje přesměrovanou složku. Operace byla zastavena."
LangString Redirected ${LANG_ENGLISH} "The path contains a redirected folder. The operation has been stopped."
LangString Occupied ${LANG_CZECH} "Instalační složku nelze vytvořit nebo již existuje zástupce či registrace. Nejprve odinstalujte předchozí verzi."
LangString Occupied ${LANG_ENGLISH} "Setup cannot create the installation folder, or a shortcut or registration already exists. Uninstall the previous version first."
LangString RolledBack ${LANG_CZECH} "Instalace se nezdařila. Instalační soubory byly odstraněny."
LangString RolledBack ${LANG_ENGLISH} "Installation failed. The installation files have been removed."
LangString Incomplete ${LANG_CZECH} "Instalace se nezdařila. Ověřte, zda ve složce $INSTDIR, nabídce Start nebo seznamu nainstalovaných aplikací nezůstaly položky MonitoringPC365."
LangString Incomplete ${LANG_ENGLISH} "Installation failed. Check $INSTDIR, the Start menu and the list of installed apps for remaining MonitoringPC365 items."
LangString un.Failed ${LANG_CZECH} "Odinstalaci nelze dokončit. Zavřete aplikaci a zkontrolujte registraci instalace."
LangString un.Failed ${LANG_ENGLISH} "Uninstallation could not finish. Close the app and check its installation registration."

; Ignore /D and the uninstaller's internal _?= directory override.
!macro FixedTarget
  SetRegView 64
  SetShellVarContext all
  StrCmp "$PROGRAMFILES64" "" 0 +2
    Abort
  StrCpy $INSTDIR "${Target}"
!macroend

; FILE_ATTRIBUTE_REPARSE_POINT includes junctions. Never traverse them.
!macro CheckDirectory Path
  System::Call 'kernel32::GetFileAttributesW(w "${Path}") i .r0'
  ${If} $0 != -1
    IntOp $0 $0 & 0x400
    ${If} $0 != 0
      MessageBox MB_ICONSTOP "$(Redirected)" /SD IDOK
      Abort
    ${EndIf}
  ${EndIf}
!macroend

!macro RemoveRegistrationValues
  ; Preserve unrelated values or subkeys even in a partially written key.
  DeleteRegValue HKLM "${AppKey}" "DisplayName"
  DeleteRegValue HKLM "${AppKey}" "DisplayVersion"
  DeleteRegValue HKLM "${AppKey}" "InstallLocation"
  DeleteRegValue HKLM "${AppKey}" "InstallerLanguage"
  DeleteRegValue HKLM "${AppKey}" "DisplayIcon"
  DeleteRegValue HKLM "${AppKey}" "UninstallString"
  DeleteRegValue HKLM "${AppKey}" "NoModify"
  DeleteRegValue HKLM "${AppKey}" "NoRepair"
!macroend

Function .onInit
  ; LangDLL preselects $LANGUAGE even when Windows uses another language.
  StrCpy $LANGUAGE ${LANG_CZECH}
  ${IfNot} ${Silent}
    Push ""
    Push ${LANG_CZECH}
    Push "Czech"
    Push ${LANG_ENGLISH}
    Push "English"
    Push A
    LangDLL::LangDialog "MonitoringPC365" "Vyberte jazyk / Select language"
    Pop $0
    ${If} $0 == ${LANG_ENGLISH}
      StrCpy $LANGUAGE ${LANG_ENGLISH}
    ${ElseIf} $0 != ${LANG_CZECH}
      Abort
    ${EndIf}
  ${EndIf}
FunctionEnd

Function ValidatePlatform
  ; NSIS activates the selected language table after .onInit returns.
  ${IfNot} ${IsNativeAMD64}
  ${OrIfNot} ${AtLeastWin11}
  ${OrIf} ${IsServerOS}
    MessageBox MB_ICONSTOP "$(Unsupported)" /SD IDOK
    SetErrorLevel 2
    Quit
  ${EndIf}
FunctionEnd

Function ConfirmInstallation
  Call ValidatePlatform
  !insertmacro FixedTarget
  nsDialogs::Create 1018
  Pop $0
  ; Abort would skip this page and continue straight to installation.
  ${If} $0 == "error"
    SetErrorLevel 2
    Quit
  ${EndIf}
  ${NSD_CreateLabel} 0 8u 100% 80u "$(ConfirmInstall)"
  Pop $0
  ${If} $0 == "error"
  ${OrIf} $0 == 0
    SetErrorLevel 2
    Quit
  ${EndIf}
  nsDialogs::Show
FunctionEnd

Section
  ; Silent setup skips custom pages.
  Call ValidatePlatform
  !insertmacro FixedTarget
  !insertmacro CheckDirectory "$PROGRAMFILES64"
  !insertmacro CheckDirectory "$SMPROGRAMS"
  IfFileExists "${Link}" occupied
  ; HKLM, KEY_READ | KEY_WOW64_64KEY. Only ERROR_FILE_NOT_FOUND permits installation.
  System::Call 'advapi32::RegOpenKeyExW(p 0x80000002, w "${AppKey}", i 0, i 0x20119, *p .r1) i .r0'
  ${If} $0 == 0
    System::Call 'advapi32::RegCloseKey(p r1)'
  ${EndIf}
  StrCmp $0 2 0 occupied
  ; Atomic creation rejects even an empty directory or a dangling junction.
  System::Call 'kernel32::CreateDirectoryW(w "$INSTDIR", p 0) i .r0'
  StrCmp $0 0 occupied
  ClearErrors
  SetOutPath "$INSTDIR"
  IfErrors failed
  File /r "${Stage}\payload\*"
  IfErrors failed
  SetOutPath "$INSTDIR"
  IfErrors failed
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  IfErrors failed
  StrCpy $ShortcutAttempted 1
  CreateShortcut "${Link}" "$INSTDIR\MonitoringPC365.exe"
  IfErrors failed
  StrCpy $RegistrationAttempted 1
  WriteRegStr HKLM "${AppKey}" "DisplayName" "MonitoringPC365 ${AppVersion}"
  WriteRegStr HKLM "${AppKey}" "DisplayVersion" "${AppVersion}"
  WriteRegStr HKLM "${AppKey}" "InstallLocation" "$INSTDIR"
  ${If} $LANGUAGE == ${LANG_ENGLISH}
    WriteRegStr HKLM "${AppKey}" "InstallerLanguage" "en"
  ${Else}
    WriteRegStr HKLM "${AppKey}" "InstallerLanguage" "cs"
  ${EndIf}
  WriteRegStr HKLM "${AppKey}" "DisplayIcon" "$INSTDIR\MonitoringPC365.exe"
  WriteRegStr HKLM "${AppKey}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${AppKey}" "NoModify" 1
  WriteRegDWORD HKLM "${AppKey}" "NoRepair" 1
  IfErrors failed
  Goto done
occupied:
  MessageBox MB_ICONSTOP "$(Occupied)" /SD IDOK
  Abort
failed:
  SetErrorLevel 2
  ClearErrors
  SetOutPath "$PROGRAMFILES64"
  IfErrors incomplete
  !insertmacro CheckDirectory "$PROGRAMFILES64"
  !insertmacro CheckDirectory "$INSTDIR"
  !insertmacro CheckDirectories
  ${If} $ShortcutAttempted == 1
    !insertmacro CheckDirectory "$SMPROGRAMS"
  ${EndIf}
  ClearErrors
  ${If} $RegistrationAttempted == 1
    !insertmacro RemoveRegistrationValues
    DeleteRegKey /ifempty HKLM "${AppKey}"
  ${EndIf}
  ${If} $ShortcutAttempted == 1
    Delete "${Link}"
  ${EndIf}
  Delete "$INSTDIR\Uninstall.exe"
  Delete "$INSTDIR\MonitoringPC365.exe"
  !insertmacro RemovePayload
  !insertmacro RemoveEmptyDirectories
  RMDir "$INSTDIR"
  IfErrors incomplete
  MessageBox MB_ICONSTOP "$(RolledBack)" /SD IDOK
  Abort
incomplete:
  MessageBox MB_ICONSTOP "$(Incomplete)" /SD IDOK
  Abort
done:
SectionEnd

Function un.onInit
  !insertmacro FixedTarget
  StrCpy $LANGUAGE ${LANG_CZECH}
  ReadRegStr $0 HKLM "${AppKey}" "InstallerLanguage"
  StrCmpS $0 "en" 0 +2
    StrCpy $LANGUAGE ${LANG_ENGLISH}
FunctionEnd

Section "Uninstall"
  !insertmacro FixedTarget
  !insertmacro CheckDirectory "$PROGRAMFILES64"
  !insertmacro CheckDirectory "$INSTDIR"
  !insertmacro CheckDirectory "$SMPROGRAMS"
  !insertmacro CheckDirectories
  ReadRegStr $0 HKLM "${AppKey}" "InstallLocation"
  StrCmp $0 "$INSTDIR" 0 failed
  SetOutPath "$PROGRAMFILES64"
  ClearErrors
  ; Stop before deleting dependencies if the running app locks its executable.
  Delete "$INSTDIR\MonitoringPC365.exe"
  IfErrors failed
  !insertmacro RemovePayload
  IfErrors failed
  Delete "${Link}"
  IfErrors failed
  !insertmacro RemoveRegistrationValues
  IfErrors failed
  ; A retained key with unrelated entries must not block self-removal.
  DeleteRegKey /ifempty HKLM "${AppKey}"
  ClearErrors
  Delete "$INSTDIR\Uninstall.exe"
  IfErrors failed
  !insertmacro RemoveEmptyDirectories
  RMDir "$INSTDIR"
  Goto done
failed:
  SetErrorLevel 2
  MessageBox MB_ICONSTOP "$(un.Failed)" /SD IDOK
  Abort
done:
SectionEnd
