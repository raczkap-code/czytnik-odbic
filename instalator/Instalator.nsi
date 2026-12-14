; Instalator programu "Czytnik odbic" - jeden plik exe, bez uprawnien administratora.
; Budowa: makensis -DWERSJA=2.2 Instalator.nsi
; W folderze "pliki" musza byc: CzytnikOdbic.exe, BS_SDK.dll, libeay32.dll, ssleay32.dll, WERSJE.txt, Instrukcja.pdf

Unicode true
!ifndef WERSJA
  !define WERSJA "2.2"
!endif
!define NAZWA "Czytnik odbic"
!define KLUCZ_ODINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\CzytnikOdbic"

Name "Czytnik odbić ${WERSJA}"
OutFile "CzytnikOdbic-Instalator.exe"
InstallDir "C:\Odbicia"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "Czytnik odbić ${WERSJA}"
VIProductVersion "${WERSJA}.0.0"
VIAddVersionKey /LANG=1045 "ProductName" "Czytnik odbić"
VIAddVersionKey /LANG=1045 "FileDescription" "Instalator programu Czytnik odbić"
VIAddVersionKey /LANG=1045 "FileVersion" "${WERSJA}"
VIAddVersionKey /LANG=1045 "ProductVersion" "${WERSJA}"
VIAddVersionKey /LANG=1045 "LegalCopyright" " "

!include "MUI2.nsh"
!include "LogicLib.nsh"

!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Instalacja programu Czytnik odbić ${WERSJA}"
!define MUI_WELCOMEPAGE_TEXT "Program pilnuje czytników kart Suprema i codziennie zapisuje odbicia w pliku dla programu obecności.$\r$\n$\r$\nInstalator skopiuje program wraz z potrzebnymi bibliotekami, doda go do autostartu i uruchomi.$\r$\n$\r$\nJeśli na komputerze jest starsza wersja programu, zostanie zastąpiona - ustawienia i lista czytników zostaną zachowane.$\r$\n$\r$\nKliknij Dalej, aby kontynuować."
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_TEXT "Uruchom program (przy pierwszej instalacji otworzy się okno ustawień)"
!define MUI_FINISHPAGE_RUN_FUNCTION Uruchom

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Polish"

; ---------------- .NET Framework 4.5 lub nowszy (wbudowany w Windows 8/10/11) ----------------
Function SprawdzNet
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 >= 378389
    DetailPrint ".NET Framework jest zainstalowany (Release $0)."
    Return
  ${EndIf}
  MessageBox MB_YESNO|MB_ICONEXCLAMATION "Na tym komputerze brakuje środowiska .NET Framework 4.8, potrzebnego do działania programu.$\r$\n$\r$\nCzy pobrać i zainstalować je teraz z serwerów Microsoftu?$\r$\n(Potrzebny internet i uprawnienia administratora, instalacja trwa kilka minut.)" /SD IDNO IDYES pobierz
  MessageBox MB_OK|MB_ICONSTOP "Program nie będzie działał bez .NET Framework 4.8.$\r$\nZainstaluj go ze strony Microsoftu i uruchom instalator ponownie." /SD IDOK
  Abort
  pobierz:
  DetailPrint "Pobieranie .NET Framework 4.8 z serwerów Microsoftu..."
  nsExec::ExecToLog 'powershell -NoProfile -ExecutionPolicy Bypass -Command "[Net.ServicePointManager]::SecurityProtocol=3072; (New-Object Net.WebClient).DownloadFile(''https://go.microsoft.com/fwlink/?linkid=2088631'', ''$TEMP\ndp48.exe'')"'
  Pop $1
  ${IfNot} ${FileExists} "$TEMP\ndp48.exe"
    MessageBox MB_OK|MB_ICONSTOP "Nie udało się pobrać .NET Framework 4.8.$\r$\nPobierz go ręcznie ze strony Microsoftu (dotnet.microsoft.com) i uruchom instalator ponownie." /SD IDOK
    Abort
  ${EndIf}
  DetailPrint "Instalowanie .NET Framework 4.8 (może potrwać kilka minut)..."
  ExecShellWait "runas" "$TEMP\ndp48.exe" "/passive /norestart"
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 378389
    MessageBox MB_OK|MB_ICONSTOP "Instalacja .NET Framework nie została zakończona (może być potrzebny restart komputera).$\r$\nUruchom komputer ponownie i powtórz instalację programu." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function Uruchom
  Exec '"$INSTDIR\CzytnikOdbic.exe" /instaluj'
FunctionEnd

; ---------------- Instalacja ----------------
Section "Program" SecProgram
  SectionIn RO
  Call SprawdzNet

  DetailPrint "Zatrzymywanie poprzedniej wersji programu..."
  nsExec::Exec 'taskkill /F /IM CzytnikOdbic.exe'
  Pop $0
  ; stara wersja PowerShell (1.x): zatrzymanie i usuniecie jej autostartu
  nsExec::Exec `powershell -NoProfile -ExecutionPolicy Bypass -Command "Get-CimInstance Win32_Process -Filter \"Name='powershell.exe'\" | Where-Object { $$_.CommandLine -like '*Czytnik-Tray.ps1*' } | ForEach-Object { Stop-Process -Id $$_.ProcessId -Force }"`
  Pop $0
  Delete "$SMSTARTUP\Czytnik odbic.lnk"
  Sleep 1000

  SetOutPath "$INSTDIR"
  SetOverwrite on
  File "pliki\CzytnikOdbic.exe"
  File "pliki\BS_SDK.dll"
  File "pliki\libeay32.dll"
  File "pliki\ssleay32.dll"
  File "pliki\WERSJE.txt"
  File "pliki\Instrukcja.pdf"
  ; stare pliki wersji PowerShell nie sa juz potrzebne
  Delete "$INSTDIR\Czytnik-Tray.ps1"
  Delete "$INSTDIR\Czytnik-Tray.bat"
  Delete "$INSTDIR\Wspolne.ps1"
  Delete "$INSTDIR\Konfiguracja.ps1"
  Delete "$INSTDIR\Aktualizacja.ps1"
  Delete "$INSTDIR\Pobierz-Odbicia.ps1"
  Delete "$INSTDIR\Pobierz-Odbicia.bat"

  ; skrot w menu Start
  CreateDirectory "$SMPROGRAMS\Czytnik odbić"
  CreateShortcut "$SMPROGRAMS\Czytnik odbić\Czytnik odbić.lnk" "$INSTDIR\CzytnikOdbic.exe"
  CreateShortcut "$SMPROGRAMS\Czytnik odbić\Instrukcja obsługi.lnk" "$INSTDIR\Instrukcja.pdf"
  CreateShortcut "$SMPROGRAMS\Czytnik odbić\Odinstaluj.lnk" "$INSTDIR\Odinstaluj.exe"

  ; autostart programu (rejestr uzytkownika) - niezaleznie od pola "Uruchom program"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "CzytnikOdbic" '"$INSTDIR\CzytnikOdbic.exe"'

  ; deinstalator i wpis w "Aplikacje i funkcje" (dla biezacego uzytkownika)
  WriteUninstaller "$INSTDIR\Odinstaluj.exe"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "DisplayName" "Czytnik odbić"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "DisplayVersion" "${WERSJA}"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "Publisher" "Czytnik odbić"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "DisplayIcon" "$INSTDIR\CzytnikOdbic.exe"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KLUCZ_ODINST}" "UninstallString" '"$INSTDIR\Odinstaluj.exe"'
  WriteRegDWORD HKCU "${KLUCZ_ODINST}" "NoModify" 1
  WriteRegDWORD HKCU "${KLUCZ_ODINST}" "NoRepair" 1

  ; w trybie cichym (/S) od razu instaluje autostart i uruchamia program
  IfSilent 0 +2
    Exec '"$INSTDIR\CzytnikOdbic.exe" /instaluj /cicho'
SectionEnd

; ---------------- Odinstalowanie ----------------
Section "Uninstall"
  ExecWait '"$INSTDIR\CzytnikOdbic.exe" /odinstaluj /cicho'
  nsExec::Exec 'taskkill /F /IM CzytnikOdbic.exe'
  Pop $0
  Sleep 1000
  Delete "$INSTDIR\CzytnikOdbic.exe"
  Delete "$INSTDIR\CzytnikOdbic.old.exe"
  Delete "$INSTDIR\BS_SDK.dll"
  Delete "$INSTDIR\libeay32.dll"
  Delete "$INSTDIR\ssleay32.dll"
  Delete "$INSTDIR\WERSJE.txt"
  Delete "$INSTDIR\Instrukcja.pdf"
  Delete "$SMPROGRAMS\Czytnik odbić\Instrukcja obsługi.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "CzytnikOdbic"
  Delete "$INSTDIR\Odinstaluj.exe"
  RMDir /r "$INSTDIR\poprzednia_wersja"
  Delete "$SMPROGRAMS\Czytnik odbić\Czytnik odbić.lnk"
  Delete "$SMPROGRAMS\Czytnik odbić\Odinstaluj.lnk"
  RMDir "$SMPROGRAMS\Czytnik odbić"
  DeleteRegKey HKCU "${KLUCZ_ODINST}"
  MessageBox MB_OK "Program został odinstalowany.$\r$\nUstawienia, dziennik i pobrane pliki z odbiciami zostały zachowane w folderze $INSTDIR." /SD IDOK
SectionEnd
