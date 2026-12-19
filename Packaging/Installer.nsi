Unicode true
!include "MUI2.nsh"
!include "x64.nsh"

!ifndef PUBLISH_DIR
  !error "Pass /DPUBLISH_DIR=<publish directory> to makensis."
!endif
!ifndef OUTPUT_FILE
  !error "Pass /DOUTPUT_FILE=<installer path> to makensis."
!endif
!ifndef PAYLOAD_UNINSTALL
  !error "Build with BuildInstaller.ps1 to generate the payload uninstall manifest."
!endif
!ifndef PRODUCT_ID
  !define PRODUCT_ID "EmojiFolderIcon"
!endif
!ifndef MENU_NAME
  !define MENU_NAME "Emoji Folder Icon"
!endif

!define APP_VERSION "2.1.0"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\${PRODUCT_ID}"

Name "Emoji Folder Icon"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\${PRODUCT_ID}"
InstallDirRegKey HKCU "${UNINSTALL_KEY}" "InstallLocation"
RequestExecutionLevel user
SetCompressor /SOLID lzma
Icon "..\UI\App.ico"
UninstallIcon "..\UI\App.ico"
VIProductVersion "2.1.0.0"
VIAddVersionKey "ProductName" "Emoji Folder Icon"
VIAddVersionKey "FileDescription" "Emoji Folder Icon Installer"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2024 EmojiFolderIcon Contributors"

!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\LICENSE"
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN "$INSTDIR\EmojiFolderIcon.UI.exe"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "Emoji Folder Icon requires 64-bit Windows."
    Abort
  ${EndIf}
FunctionEnd

Section "Emoji Folder Icon" SEC_APP
  SectionIn RO
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File /r "${PUBLISH_DIR}\*"
  File "..\LICENSE"
  File /oname=UNICODE-LICENSE.txt "..\Core\Data\UNICODE-LICENSE.txt"
  File "..\README.md"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateDirectory "$SMPROGRAMS\${MENU_NAME}"
  CreateShortcut "$SMPROGRAMS\${MENU_NAME}\Emoji Folder Icon.lnk" "$INSTDIR\EmojiFolderIcon.UI.exe"
  CreateShortcut "$SMPROGRAMS\${MENU_NAME}\Uninstall.lnk" "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "Emoji Folder Icon"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "Grouvya"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\EmojiFolderIcon.UI.exe"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" '$\"$INSTDIR\Uninstall.exe$\"'
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section /o "Desktop shortcut" SEC_DESKTOP
  SetShellVarContext current
  CreateShortcut "$DESKTOP\${MENU_NAME}.lnk" "$INSTDIR\EmojiFolderIcon.UI.exe"
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "DesktopShortcut" 1
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$SMPROGRAMS\${MENU_NAME}\Emoji Folder Icon.lnk"
  Delete "$SMPROGRAMS\${MENU_NAME}\Uninstall.lnk"
  RMDir "$SMPROGRAMS\${MENU_NAME}"
  ReadRegDWORD $0 HKCU "${UNINSTALL_KEY}" "DesktopShortcut"
  ${If} $0 == 1
    Delete "$DESKTOP\${MENU_NAME}.lnk"
  ${EndIf}
  !include "${PAYLOAD_UNINSTALL}"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\UNICODE-LICENSE.txt"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
SectionEnd
