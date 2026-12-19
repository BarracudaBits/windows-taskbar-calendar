# Tageskalender

Click the Windows 10 taskbar clock to see your day. Pick a date to add an event, set reminders or check what’s coming up. Your calendar stays on your PC.

**[Download Tageskalender 1.5.0 for Windows 10 x64](https://raw.githubusercontent.com/BarracudaBits/windows-taskbar-calendar/main/downloads/Tageskalender-1.5.0-win-x64.zip)** · [Getting started](#getting-started) · [Build from source](#build-from-source) · [MIT license](LICENSE)

<p align="center">
  <img src="docs/calendar.png" width="38%" alt="December calendar with today's agenda below the month">
  &nbsp;
  <img src="docs/editor.png" width="57%" alt="Editing a weekly project meeting with reminders one hour and fifteen minutes before it starts">
</p>

## Getting started

1. Extract the ZIP to a folder you want to keep. Run **Kalender.exe**. The app requires .NET Framework 4.8 and the executable is unsigned.
2. Left-click the taskbar clock. Select a day and press **Ctrl+N** or click **+**. Enter a title and press **Ctrl+Enter** to save.
3. Press **Esc** or click outside the calendar to hide it. The app keeps running for reminders.

**Run Kalender.exe again** to open the management menu, even if clock integration is disabled. There is no separate tray icon. Choose **Quit calendar** to restore the usual Windows clock behavior. Startup at sign-in is optional. Disable it before moving the executable, then enable it again from the new location.

The app follows the Windows display language at launch. German uses `DD.MM.YYYY`. English is the default for all other languages and uses `YYYY-MM-DD`. Both use a Monday-first week and a 24-hour clock.

<details>
<summary>Verify the downloaded ZIP</summary>

Run this command in PowerShell from the download folder.

```powershell
Get-FileHash .\Tageskalender-1.5.0-win-x64.zip -Algorithm SHA256
```

Expected SHA-256 `6b094163ed00c7bdfee31baf026ea193eafe8668af2f0dab73a83d1cb2392b23`

</details>

## Scheduling events

| To do this | Use |
| --- | --- |
| Browse months or return to today | Page Up / Page Down or Home |
| Enter 09:30 quickly | Type `930`, then leave the field |
| Adjust a time by 15 minutes | Up / Down arrow |
| Schedule an overnight event | Set the end time earlier than the start |
| Repeat an event | Choose daily, weekly, monthly or yearly and an optional inclusive end date |

Colored dots mark event dates. Click an event to edit or delete it. **Changes to recurring events apply to the entire series.** Dates that do not exist, such as April 31, are skipped.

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

The build produces `src\Kalender.exe`. To render the sample screens and run the self-tests in isolated folders, run the following from the repository root.

```powershell
foreach ($language in 'en', 'de') {
    $folder = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
    Start-Process -FilePath (Resolve-Path .\src\Kalender.exe) -WorkingDirectory $folder.FullName -ArgumentList '/test', "/$language" -Wait
    Get-Content (Join-Path $folder.FullName 'test.log')
}
```

Each log should contain `OK`. The test writes sample calendars, images and email previews to the temporary folders.

