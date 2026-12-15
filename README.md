## Remake classic Set Default Programs page from Default Programs Control Panel (sud.dll) for Windows 10 1809 and above (x64) and Windows 11 

<img width="763" height="538" alt="Screenshot 2026-11-30 133358" src="https://github.com/user-attachments/assets/061c12a9-0f85-4b06-aeee-9e4c3f6a337d" />

<img width="770" height="539" alt="Screenshot 2026-11-30 132658" src="https://github.com/user-attachments/assets/c40856da-86f6-4b70-b828-fe036cfd2d99" />

<img width="786" height="592" alt="Screenshot 2026-11-30 134206" src="https://github.com/user-attachments/assets/ec7099f7-42ad-461d-b22b-4383b21ad151" />

## Misc

To restore classic **Default Programs\Set Associations page** from Default Programs Control Panel download modified version of windows 10 1703 (x64) sud.dll and sud.dll.mui files from [here](https://github.com/MehranAkbarii/DefaultProgramsRemake/files/15055799/Modified_Windows10_1703_sud.dll.zip) and then copy and replace sud.dll to %systemroot%\System32 and sud.dll.mui file to %systemroot%\System32\en-US directories, **_dont forget to take a backup of your original sud.dll and sud.dll.mui files before copy and replace the files_** or you could actually restore the Default Programs Applet using [this](https://raw.githubusercontent.com/babamohammed2022/windhawk-mods/4660826e777aa9e7752b1ae9cebd946fe0de3664/mods/win7-default-programs-applet-restorer.wh.cpp) Windhawk mod It fetches the files directly from Microsoft's servers and does not replace files, leaving the original sud.dll and correlated files intact.

## Build

Targets **.NET Framework 4.8.1** (already part of Windows 11, so nothing has to be installed or bundled).
Build with Visual Studio 2022 or `dotnet build -c Release -p:Platform=x64`; the output is `DefaultPrograms\bin\x64\Release\net481\DefaultPrograms.exe` together with `SetUserFTA.exe`.
