Unicode true
RequestExecutionLevel admin
ManifestSupportedOS all
Name "MonitoringPC365 1.0.0"
OutFile "${Output}"
SetCompressor zlib
VIProductVersion "1.0.0.0"
VIAddVersionKey "ProductName" "MonitoringPC365"
VIAddVersionKey "FileDescription" "Instalace MonitoringPC365"
VIAddVersionKey "FileVersion" "1.0.0"
VIAddVersionKey "LegalCopyright" "Copyright © 2026 Radek Vlach"

!include "LogicLib.nsh"
!include "WinVer.nsh"
!include "x64.nsh"
!include "${Stage}\manifest.nsh"
!define AppKey "Software\Microsoft\Windows\CurrentVersion\Uninstall\MonitoringPC365"
!define Link "$SMPROGRAMS\MonitoringPC365.lnk"
!define Target "$PROGRAMFILES64\MonitoringPC365"
Var ShortcutAttempted
Var RegistrationAttempted

Page instfiles
UninstPage uninstConfirm
UninstPage instfiles
LoadLanguageFile "${NSISDIR}\Contrib\Language files\Czech.nlf"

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
      MessageBox MB_ICONSTOP "Cesta obsahuje přesměrovanou složku. Operace byla zastavena." /SD IDOK
      Abort
    ${EndIf}
  ${EndIf}
!macroend

!macro RemoveRegistrationValues
  ; Preserve unrelated values or subkeys even in a partially written key.
  DeleteRegValue HKLM "${AppKey}" "DisplayName"
  DeleteRegValue HKLM "${AppKey}" "DisplayVersion"
  DeleteRegValue HKLM "${AppKey}" "InstallLocation"
  DeleteRegValue HKLM "${AppKey}" "DisplayIcon"
  DeleteRegValue HKLM "${AppKey}" "UninstallString"
  DeleteRegValue HKLM "${AppKey}" "NoModify"
  DeleteRegValue HKLM "${AppKey}" "NoRepair"
!macroend

Function .onInit
  !insertmacro FixedTarget
  ${IfNot} ${IsNativeAMD64}
  ${OrIfNot} ${AtLeastWin11}
  ${OrIf} ${IsServerOS}
    MessageBox MB_ICONSTOP "Instalace vyžaduje Windows 11 x64." /SD IDOK
    Abort
  ${EndIf}
  MessageBox MB_YESNO|MB_ICONQUESTION "Nainstalovat MonitoringPC365 1.0.0 pro všechny uživatele do $INSTDIR?" /SD IDYES IDYES +2
    Abort
FunctionEnd

Section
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
  WriteRegStr HKLM "${AppKey}" "DisplayName" "MonitoringPC365 1.0.0"
  WriteRegStr HKLM "${AppKey}" "DisplayVersion" "1.0.0"
  WriteRegStr HKLM "${AppKey}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${AppKey}" "DisplayIcon" "$INSTDIR\MonitoringPC365.exe"
  WriteRegStr HKLM "${AppKey}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKLM "${AppKey}" "NoModify" 1
  WriteRegDWORD HKLM "${AppKey}" "NoRepair" 1
  IfErrors failed
  Goto done
occupied:
  MessageBox MB_ICONSTOP "Instalační složku nelze vytvořit nebo již existuje zástupce či registrace. Nejprve odinstalujte předchozí verzi." /SD IDOK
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
  MessageBox MB_ICONSTOP "Instalace se nezdařila. Instalační soubory byly odstraněny." /SD IDOK
  Abort
incomplete:
  MessageBox MB_ICONSTOP "Instalace se nezdařila. Ověřte, zda ve složce $INSTDIR, nabídce Start nebo seznamu nainstalovaných aplikací nezůstaly položky MonitoringPC365." /SD IDOK
  Abort
done:
SectionEnd

Function un.onInit
  !insertmacro FixedTarget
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
  MessageBox MB_ICONSTOP "Odinstalaci nelze dokončit. Zavřete aplikaci a zkontrolujte registraci instalace." /SD IDOK
  Abort
done:
SectionEnd
