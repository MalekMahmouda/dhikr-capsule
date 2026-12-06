Unicode true
!include "MUI2.nsh"

!define APP_VERSION "1.3.1"
!define APP_EXE "DhikrCapsule.exe"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Dhikr Capsule WPF"
!define PRODUCT_KEY "Software\Dhikr Capsule WPF"

Name "Dhikr Capsule for Windows"
OutFile "package\Dhikr-Capsule-WPF-Setup-${APP_VERSION}.exe"
InstallDir "$LOCALAPPDATA\Programs\Dhikr Capsule WPF"
InstallDirRegKey HKCU "${PRODUCT_KEY}" "InstallDir"
RequestExecutionLevel user
SetCompressor /SOLID lzma

VIProductVersion "1.3.1.0"
VIAddVersionKey "ProductName" "Dhikr Capsule for Windows"
VIAddVersionKey "CompanyName" "Dhikr Capsule"
VIAddVersionKey "LegalCopyright" "Copyright 2026 Dhikr Capsule"
VIAddVersionKey "FileDescription" "Dhikr Capsule WPF Setup"
VIAddVersionKey "FileVersion" "${APP_VERSION}"
VIAddVersionKey "ProductVersion" "${APP_VERSION}"
VIAddVersionKey "OriginalFilename" "Dhikr-Capsule-WPF-Setup-${APP_VERSION}.exe"

!define MUI_ICON "src\DhikrCapsule.Wpf\Assets-dhikr-capsule.ico"
!define MUI_UNICON "src\DhikrCapsule.Wpf\Assets-dhikr-capsule.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "assets\installer-sidebar.bmp"
!define MUI_BGCOLOR "F4F1E8"
!define MUI_TEXTCOLOR "183B30"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "$(WELCOME_TITLE)"
!define MUI_WELCOMEPAGE_TEXT "$(WELCOME_TEXT)"
!define MUI_DIRECTORYPAGE_TEXT_TOP "$(DIRECTORY_TEXT)"
!define MUI_FINISHPAGE_TITLE "$(FINISH_TITLE)"
!define MUI_FINISHPAGE_TEXT "$(FINISH_TEXT)"
!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "$(FINISH_RUN)"

LangString WELCOME_TITLE 1033 "A calmer prayer companion for your desktop"
LangString WELCOME_TITLE 1025 "رفيق هادئ للصلاة على سطح المكتب"
LangString WELCOME_TEXT 1033 "This installs the independent Dhikr Capsule widget for your Windows user.$\r$\n$\r$\nIt uses its own app folder and settings. Existing SalahNest and Dhikr Capsule data are not changed."
LangString WELCOME_TEXT 1025 "سيتم تثبيت أداة كبسولة الذكر المستقلة لمستخدم Windows الحالي.$\r$\n$\r$\nللأداة مجلد إعدادات مستقل، ولن تتغير بيانات سلاحنست أو كبسولة الذكر السابقة."
LangString DIRECTORY_TEXT 1033 "Choose the separate install folder for Dhikr Capsule."
LangString DIRECTORY_TEXT 1025 "اختر مجلد التثبيت المستقل لكبسولة الذكر."
LangString FINISH_TITLE 1033 "Dhikr Capsule is ready"
LangString FINISH_TITLE 1025 "كبسولة الذكر جاهزة"
LangString FINISH_TEXT 1033 "Setup is complete. Your local prayer-time settings remain on this Windows account."
LangString FINISH_TEXT 1025 "اكتمل التثبيت. تبقى إعدادات مواقيت الصلاة المحلية ضمن حساب Windows هذا."
LangString FINISH_RUN 1033 "Launch Dhikr Capsule"
LangString FINISH_RUN 1025 "تشغيل كبسولة الذكر"
LangString SECTION_MAIN 1033 "Dhikr Capsule"
LangString SECTION_MAIN 1025 "كبسولة الذكر"
LangString CLOSE_APP 1033 "Dhikr Capsule is still running. Close it from the taskbar, then choose Retry. Choosing Cancel keeps the old copy running until you restart."
LangString CLOSE_APP 1025 "كبسولة الذكر ما زالت تعمل. أغلقها من شريط المهام ثم اضغط «إعادة المحاولة». اختيار «إلغاء» يبقي النسخة القديمة تعمل حتى تعيد تشغيل الجهاز."

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Arabic"

Section "$(SECTION_MAIN)" SEC_MAIN
  SetShellVarContext current
  ; Close every running copy of the capsule before copying, whatever its exe is named.
  ; The broken 1.1.0/1.2.0 builds keep running with no window, so matching by install
  ; path catches them where "taskkill /IM" could miss. ~15 s of retries, then ask.
  kill_loop:
    nsExec::ExecToStack 'powershell -NoProfile -ExecutionPolicy Bypass -Command "1..20 | %% { $$alive = Get-Process | Where-Object { $$_.Path -like \"$INSTDIR\*\" }; if (-not $$alive) { exit 0 }; $$alive | Stop-Process -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 700 }; exit 1"'
    Pop $0
    Pop $1
    IntCmp $0 0 app_closed
    MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(CLOSE_APP)" /SD IDRETRY IDRETRY kill_loop
  app_closed:
  SetOutPath "$INSTDIR"
  ; A running exe can always be renamed even when it cannot be overwritten, so moving
  ; any leftover aside guarantees the fresh copy lands even if a process survived.
  IfFileExists "$INSTDIR\${APP_EXE}" 0 copy_files
    Delete /REBOOTOK "$INSTDIR\${APP_EXE}.old"
    ClearErrors
    Rename "$INSTDIR\${APP_EXE}" "$INSTDIR\${APP_EXE}.old"
    IfErrors copy_files
    Delete /REBOOTOK "$INSTDIR\${APP_EXE}.old"
  copy_files:
  File "package\publish\win-x64\${APP_EXE}"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  CreateDirectory "$SMPROGRAMS\Dhikr Capsule"
  CreateShortcut "$SMPROGRAMS\Dhikr Capsule\Dhikr Capsule.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
  CreateShortcut "$SMPROGRAMS\Dhikr Capsule\Uninstall Dhikr Capsule.lnk" "$INSTDIR\Uninstall.exe"

  WriteRegStr HKCU "${PRODUCT_KEY}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayName" "Dhikr Capsule WPF ${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "Publisher" "Dhikr Capsule"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKCU "${UNINSTALL_KEY}" "UninstallString" "$\"$INSTDIR\Uninstall.exe$\""
  WriteRegStr HKCU "${UNINSTALL_KEY}" "QuietUninstallString" "$\"$INSTDIR\Uninstall.exe$\" /S"
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINSTALL_KEY}" "NoRepair" 1
SectionEnd

Section "Uninstall"
  SetShellVarContext current
  Delete "$SMPROGRAMS\Dhikr Capsule\Dhikr Capsule.lnk"
  Delete "$SMPROGRAMS\Dhikr Capsule\Uninstall Dhikr Capsule.lnk"
  RMDir "$SMPROGRAMS\Dhikr Capsule"
  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${UNINSTALL_KEY}"
  DeleteRegKey HKCU "${PRODUCT_KEY}"
  ; Settings in %LOCALAPPDATA%\DhikrCapsuleWpf are deliberately preserved.
SectionEnd
