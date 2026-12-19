# BatteryIcons

Check the battery levels of a **Logitech MX Keys S** and a **Keychron M3** from the Windows system tray. Each device has its own icon and battery bar. Hover over either icon to see the exact percentage.

BatteryIcons runs locally and talks directly to the USB receivers. You can close Logi Options+ and Keychron Engine.

## Supported hardware

| Device | USB receiver | Vendor ID | Product ID |
| --- | --- | --- | --- |
| Logitech MX Keys S keyboard | Logi Bolt | `046D` | `C548` |
| Keychron M3 mouse | 2.4 GHz 1K | `3434` | `D030` |

The current build targets these two receiver IDs. Bluetooth, wired connections and other receiver variants are outside its scope.

## Quick start

On 64-bit Windows 10 or 11, save [BatteryIcons.cs](BatteryIcons.cs) in the folder where you want to keep the app. Open PowerShell in that folder and compile it with the .NET Framework C# compiler.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryIcons.cs
```

This creates `BatteryIcons.exe` in the same folder. The build uses .NET Framework 4.5 or later and requires no NuGet packages.

**For a one-off check**, wake both devices and run the following command. Close the results window to finish.

```powershell
.\BatteryIcons.exe /check
```

**For continuous monitoring**, launch the app without arguments.

```powershell
.\BatteryIcons.exe
```

The app checks both devices at launch and every five minutes. If the icons are hidden, open the **^** menu beside the clock and drag both icons onto the taskbar.

## Using the tray icons

| Action | Result |
| --- | --- |
| Hover over an icon | See the device name and battery percentage |
| Double-click either icon | Refresh both readings immediately |
| Right-click → **Refresh now** | Refresh both readings from the menu |
| Right-click → **Start when I sign in** | Toggle automatic startup for your Windows account |
| Right-click → **Exit** | Stop monitoring and remove both tray icons |

The length of the coloured bar shows the remaining charge. **Green** means 15% or more. **Orange-red** means below 15%. A **grey** bar means the reading is unavailable.

BatteryIcons requests a Windows notification the first time it sees a reading below 15% for each device. It suppresses repeat alerts until the charge returns to at least 15% or the app restarts.

## Troubleshooting

### A device shows “Unavailable”

Wake the device, check that it is using its USB receiver and double-click either icon. If the reading is still unavailable, run this PowerShell command to list connected receivers from both manufacturers.

```powershell
Get-PnpDevice -PresentOnly |
    Where-Object { $_.InstanceId -match '^USB\\VID_(046D|3434)&PID_[0-9A-F]{4}\\' } |
    Select-Object FriendlyName, InstanceId
```

Compare the `VID_` and `PID_` values with the hardware table above. A matching receiver confirms that Windows can see the dongle. The paired device must also be awake and responding.

### No window appears when I launch the app

Normal mode runs in the system tray. Check the hidden icons beside the clock. Launching another copy in the same Windows session leaves the existing tray instance running. Use `/check` if you want a results window.

### Automatic startup stopped working after I moved the app

Run the executable from its new location and enable **Start when I sign in** again. The startup entry stores the full path to the executable.

## Device access and privacy

All application code is in [BatteryIcons.cs](BatteryIcons.cs). The app uses Windows HID APIs to send status requests and read replies. It does not capture keystrokes or pointer movements, change device settings, make network requests or save battery history.

- **Logitech** — The app checks the names of devices paired to the Bolt receiver, then requests the matching keyboard’s battery level using HID++ 2.0.
- **Keychron** — The app sends the `0x51 0x06` status query and checks the device ID and percentage in the reply.

Automatic startup is optional. Enabling it writes the value `BatteryIcons.MXKeysS.M3` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`. Disabling it removes that value.

## Uninstall

Untick **Start when I sign in**, choose **Exit**, then delete `BatteryIcons.exe`. You can also delete the source file if you no longer need it.

## Acknowledgements

The [Wireless Device Battery Monitor](https://github.com/gonjitti/wireless-device-battery-monitor) project provided the protocol references for the Keychron 1K receiver and Logitech HID++ battery queries.
