$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:TaskbarCalendar.exe /resource:Erinnerung.html,Erinnerung.html /resource:Kalender.png,Kalender.png /resource:Dialog.xaml,Dialog.xaml /resource:Termin.xaml,Termin.xaml /resource:Einstellungen.xaml,Einstellungen.xaml /win32icon:Kalender.ico /win32manifest:app.manifest /r:System.Security.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:"$fx\WPF\PresentationFramework.dll" /r:"$fx\WPF\PresentationCore.dll" /r:"$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:"$fx\System.Runtime.dll" /r:"$fx\System.Runtime.WindowsRuntime.dll" /r:"$env:windir\System32\WinMetadata\Windows.UI.winmd" /r:"$env:windir\System32\WinMetadata\Windows.Foundation.winmd" /r:"$env:windir\System32\WinMetadata\Windows.Data.winmd" Language.cs Kalender.cs Meldungen.cs TerminMail.cs
if($LASTEXITCODE){throw 'Kompilierung fehlgeschlagen'}





