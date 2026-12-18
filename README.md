# StudyCats

A Windows study companion built with C# and WPF. Two cats keep watch while you study.

![StudyCats window](Preview.png)

## Run

[Download StudyCats.exe](https://github.com/LauraGrego/StudyCats/raw/refs/heads/main/StudyCats.exe), open it and select **Start studying**. Codex, ChatGPT and Discord desktop apps stay available. StudyCats minimizes other supported foreground windows. It skips some Windows utilities and dialogs. It cannot distinguish individual browser tabs.

The optional close mode asks new windows to close. Save your work first because some apps close without prompting. Select **Stop studying** to end the session.

## Build

On 64-bit Windows with the .NET Framework 4.x compiler and WPF installed, open PowerShell in the repository and run

```powershell
.\build.ps1
```

The script builds a single executable with the artwork and layout embedded, then runs built-in checks.
