<p align="center">
  <img src="src/Kalender.png" width="88" alt="">
</p>
<h1 align="center">Taskbar Calendar</h1>
<p align="center">Click the Windows 10 clock to see your day, add an event or set a reminder.</p>
<p align="center">
  <a href="https://github.com/BarracudaBits/windows-taskbar-calendar/releases/tag/v1.5.1"><img alt="Release v1.5.1" src="https://img.shields.io/badge/release-v1.5.1-087e87?style=flat-square"></a>
  <img alt="Windows 10 x64" src="https://img.shields.io/badge/Windows_10-x64-1675bf?style=flat-square">
  <img alt="English and German" src="https://img.shields.io/badge/Language-EN_%2F_DE-486581?style=flat-square">
  <a href="LICENSE"><img alt="MIT license" src="https://img.shields.io/badge/License-MIT-087e87?style=flat-square"></a>
</p>
<p align="center">
  <strong><a href="https://github.com/BarracudaBits/windows-taskbar-calendar/releases/download/v1.5.1/TaskbarCalendar-1.5.1-win-x64.zip">Download for Windows 10 x64 ↓</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/BarracudaBits/windows-taskbar-calendar/releases">Release notes</a>
  &nbsp; · &nbsp; <a href="#getting-started">Quick start</a>
  &nbsp; · &nbsp; <a href="#build-from-source">Build from source</a>
</p>

<p align="center">
  <a href="https://raw.githubusercontent.com/BarracudaBits/windows-taskbar-calendar/main/docs/calendar.png"><img src="docs/calendar.png" width="41%" alt="December calendar with today's agenda below the month"></a>
  &nbsp;&nbsp;
  <a href="https://raw.githubusercontent.com/BarracudaBits/windows-taskbar-calendar/main/docs/editor.png"><img src="docs/editor.png" width="49%" alt="A weekly project meeting with reminders one hour and fifteen minutes before it starts"></a>
</p>

| At a glance | On your schedule | On your PC |
| :--- | :--- | :--- |
| Colored dots mark busy days. Select a date to see its agenda. | Repeat events and pick several desktop or email reminders. | Keep events locally. No account or cloud sync is required. |

**AI-assisted development** · I used OpenAI Codex to add English language support to the calendar and write this guide.

## Getting started

1. **Extract the ZIP** to a folder you want to keep. Run **TaskbarCalendar.exe**. The app requires .NET Framework 4.8 and the executable is unsigned.
2. **Click the taskbar clock** and select a day. Press <kbd>Ctrl</kbd> + <kbd>N</kbd> or click **+**. Enter a title and press <kbd>Ctrl</kbd> + <kbd>Enter</kbd> to save.
3. **Press <kbd>Esc</kbd>** or click outside the calendar to hide it. The app keeps running for reminders.

> [!TIP]
> **Upgrading from 1.5.0 or earlier?** Disable startup at sign-in in the old app and quit it. Start **TaskbarCalendar.exe** and re-enable startup if desired. Your existing calendar and settings stay in place.

<img align="right" width="210" src="docs/menu.png" alt="Taskbar Calendar menu with Open calendar, New event, Settings and Quit calendar">

**Run TaskbarCalendar.exe again** to open the management menu. This works even when clock integration is disabled. There is no separate tray icon. Choose **Quit calendar** to restore the usual Windows clock behavior.

The interface follows the Windows display language at launch. German uses `DD.MM.YYYY`. Other languages use English and `YYYY-MM-DD`. Both use a Monday-first week and a 24-hour clock.

<br clear="right">

<details>
<summary>Verify the downloaded ZIP</summary>

Run this command in PowerShell from the download folder.

```powershell
Get-FileHash .\TaskbarCalendar-1.5.1-win-x64.zip -Algorithm SHA256
```

Expected SHA-256 `ea42abdad736f9abd1469a3a91d0fa92b4e0524c1fcbb87654cc9bb6661091f2`

</details>

## Scheduling events

| To do this | Use |
| --- | --- |
| Browse months or return to today | Page Up / Page Down or Home |
| Enter 09:30 quickly | Type `930`, then leave the field |
| Adjust a time by 15 minutes | Up / Down arrow |
| Schedule an overnight event | Set the end time earlier than the start |
| Repeat an event | Choose daily, weekly, monthly or yearly and an optional inclusive end date |

Click an event to edit or delete it. **Changes to recurring events apply to the entire series.** Dates that do not exist, such as April 31, are skipped.

## Reminders

Choose desktop notifications, email or both for each event. You can set several reminders and snooze desktop notifications. All-day reminders count back from midnight in local time.

Keep the app running while signed in. On startup it can deliver missed reminders from the past seven days, including email.

<details>
<summary>Email setup and privacy</summary>

Open **Settings** and enter your SMTP details. Use STARTTLS, typically on port 587. Implicit TLS on port 465 and OAuth are unsupported. Choose **Send test email**, save the settings and enable email for the events you want.

Email includes the event title, date, time, location and **full notes**. Check the recipient before enabling it.

<img src="docs/settings.png" width="480" alt="Light theme settings with optional startup and example SMTP configuration">
</details>

## Local data and taskbar integration

- Events and settings live in `%LOCALAPPDATA%\Tageskalender\Kalender.xml`. The previous version is stored as `Kalender.xml.bak`. Quit the app before copying the folder for a backup.
- Events are stored as plain text. Windows DPAPI protects the SMTP password for the current Windows user. No cloud account or sync service is required.
- The app uses a mouse hook to recognize clicks on the taskbar clock and registers a notification sender for your Windows account.
- The optional [Windhawk mod](src/tageskalender.wh.cpp) adds a right-click submenu in Explorer. It is separate from the ZIP. The app can start a portable Windhawk installation under `%LOCALAPPDATA%\Programs\Windhawk` if the local mod is enabled.

## Build from source

On Windows 10 x64 with .NET Framework 4.8, close any running copy of the build output. From the repository root, run the following in Windows PowerShell.

```powershell
powershell.exe -NoProfile -File .\src\Build.ps1
```

The build produces `src\TaskbarCalendar.exe`. To render the sample screens and run the self-tests in isolated folders, run the following from the repository root.

```powershell
foreach ($language in 'en', 'de') {
    $folder = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
    Start-Process -FilePath (Resolve-Path .\src\TaskbarCalendar.exe) -WorkingDirectory $folder.FullName -ArgumentList '/test', "/$language" -Wait
    Get-Content (Join-Path $folder.FullName 'test.log')
}
```

Each log should contain `OK`. The test writes sample calendars, images and email previews to the temporary folders.

