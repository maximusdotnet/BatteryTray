
FriendlyName                          InstanceId
------------                          ----------
HID-compliant bar code badge reader   HID\VID_3434&PID_D030&MI_01&COL01\9&16520D35&0&0000
HID Keyboard Device                   HID\VID_3434&PID_D030&MI_02&COL01\9&321F0F7&0&0000
USB Input Device                      USB\VID_046D&PID_C548&MI_01\8&320AB231&0&0001
HID-compliant device                  HID\VID_046D&PID_C548&MI_01&COL04\9&BD930C4&0&0003
HID-compliant system controller       HID\VID_046D&PID_C548&MI_01&COL03\9&BD930C4&0&0002
Brio 100                              USB\VID_046D&PID_094C&MI_02\9&2A6937C&0&0002
HID-compliant consumer control device HID\VID_046D&PID_C548&MI_01&COL02\9&BD930C4&0&0001
HID-compliant mouse                   HID\VID_046D&PID_C548&MI_01&COL01\9&BD930C4&0&0000
Brio 100                              USB\VID_046D&PID_094C&MI_00\9&2A6937C&0&0000
USB Composite Device                  USB\VID_3434&PID_D030\7&FEDE207&0&4
HID-compliant game controller         HID\VID_3434&PID_D030&MI_01&COL02\9&16520D35&0&0001
USB Input Device                      USB\VID_046D&PID_C548&MI_02\8&320AB231&0&0002
HID-compliant touch pad               HID\VID_046D&PID_C548&MI_03\9&3A80B9&0&0000
USB Composite Device                  USB\VID_046D&PID_C548\7&FEDE207&0&2
HID-compliant vendor-defined device   HID\VID_046D&PID_C548&MI_02&COL01\9&239CBD09&0&0000
USB Input Device                      USB\VID_046D&PID_C548&MI_03\8&320AB231&0&0003
HID-compliant vendor-defined device   HID\VID_046D&PID_C548&MI_02&COL02\9&239CBD09&0&0001
USB Input Device                      USB\VID_3434&PID_D030&MI_03\8&FE5BE91&0&0003
HID-compliant mouse                   HID\VID_3434&PID_D030&MI_00\9&29822973&0&0000
USB Input Device                      USB\VID_3434&PID_D030&MI_02\8&FE5BE91&0&0002
USB Input Device                      USB\VID_3434&PID_D030&MI_01\8&FE5BE91&0&0001
USB Input Device                      USB\VID_3434&PID_D030&MI_00\8&FE5BE91&0&0000
Logitech USB Input Device             USB\VID_046D&PID_C548&MI_00\8&320AB231&0&0000
HID-compliant vendor-defined device   HID\VID_3434&PID_D030&MI_03\9&100E2B47&0&0000
HID Keyboard Device                   HID\VID_046D&PID_C548&MI_00\9&2FB06E86&0&0000
HID Keyboard Device                   HID\VID_3434&PID_D030&MI_02&COL04\9&321F0F7&0&0003
HID-compliant system controller       HID\VID_3434&PID_D030&MI_02&COL03\9&321F0F7&0&0002
USB Composite Device                  USB\VID_046D&PID_094C\2551APR4XS18
HID-compliant consumer control device HID\VID_3434&PID_D030&MI_02&COL02\9&321F0F7&0&0001

Your output confirmed both receivers.
Device	USB ID	Receiver
Keychron M3	3434:D030	2.4 GHz 1K
Logitech MX Keys S	046D:C548	Logi Bolt

I've built a small Windows battery monitoring utility specifically for your hardware.

BatteryTray.cs
Features

    Two battery percentage icons in your system tray.
    Automatic refresh every five minutes.
    Low-battery notifications below 15%.
    Right-click to refresh or exit.
    No internet connectivity, external packages or registry changes.
    Fully inspectable C# source code.

How to run it

Download the source file, open PowerShell in your Downloads folder and compile it locally using Microsoft's built-in C# compiler.

& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryTray.cs

First, check whether both batteries are detected.

.\BatteryTray.exe /check

If both percentages appear, launch the tray utility.

.\BatteryTray.exe

Testing: I've successfully compiled the source and tested the battery parsing logic. I haven't been able to test communication with your physical receivers.

Send me the result of /check so we can confirm both devices are reporting correctly.
that worked does that stay open anyway to put it on the task bar as a small icon and small keyboard

Yes, the original stays running in the background until you exit it or restart Windows. The /check command only runs once.

I've made you an updated version.

BatteryIcons.cs
New features

    🖱️ Small mouse icon.
    ⌨️ Small keyboard icon.
    Battery level bar underneath each icon.
    Hover to see the exact battery percentage.
    Green battery bar turning red below 15%.
    Optional automatic startup with Windows.
    Prevents duplicate instances.

Installation

Exit the previous version, download the new file and run:

& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryIcons.cs

.\BatteryIcons.exe

Keep both icons permanently visible

    Click the ^ arrow beside your Windows clock.
    Drag both icons onto the taskbar beside the clock.
    Right-click either icon and tick Start when I sign in.

Windows supports dragging hidden tray icons into the permanently visible area.

I've retained the working battery detection code and successfully compiled the updated version. The new icons still need visual verification on your machine.
Make me a read me for github

README.md

GitHub-ready documentation covering:

    Features and supported hardware
    Compilation and installation
    System tray controls
    Automatic startup
    Troubleshooting
    Privacy and device access
    Uninstallation
    Protocol acknowledgements

Place it alongside BatteryIcons.cs in your repository root.
anything on this exe that could lead to a vulenrability or maliciousness, with the dll it imports ect?

I've reviewed the source code from a security perspective. I identified one meaningful security hardening opportunity around DLL search order. I found no intentionally malicious functionality.

I reviewed the source code, as I don't have your locally compiled executable.
1. DLL imports

The application imports four native Windows libraries.
DLL	Purpose	Assessment
hid.dll	Communicates with HID receivers	Legitimate
cfgmgr32.dll	Enumerates connected devices	Legitimate
kernel32.dll	Opens device handles and manages I/O	Legitimate
user32.dll	Releases graphical icon resources	Legitimate

All four are standard Windows components. There are no third-party DLL dependencies.
2. Potential security findings
Finding	Assessment
Potential DLL search order hijacking	Low, conditional
Executable replacement in writable directories	Low, conditional
Registry-based startup persistence	Informational
Unsigned executable	Informational
HID device read/write access	Expected functionality
Network communication	None identified
Credential access	None identified
Keystroke logging	None identified
Process injection	None identified
Privilege escalation	None identified
Remote code execution functionality	None identified
Obfuscation or encrypted payloads	None identified
DLL search order hijacking

The original application uses declarations such as:

[DllImport("hid.dll")]

This relies on the runtime's DLL resolution behaviour. Depending on Windows loader protections, previously loaded modules and directory permissions, an unintended DLL could potentially be loaded.

Microsoft explicitly documents this class of vulnerability. Exploitability has not been established for this application.

I've addressed this by adding:

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

This restricts the native library search for the application's P/Invoke declarations to the Windows system directory.
Registry persistence

The application optionally creates a startup entry under:
HKCU\Software\Microsoft\Windows\CurrentVersion\Run

Value:
BatteryIcons.MXKeysS.M3

This is legitimate functionality, although it is also a persistence mechanism commonly monitored by EDR products.

It requires manual activation through the system tray menu.
HID device access

The application opens device handles with:

0xC0000000

Equivalent to:

GENERIC_READ | GENERIC_WRITE

Write access is used to submit battery status queries. The application restricts communication to the specified receiver interfaces and does not capture keyboard input or mouse movements.
3. Hardened version

I've created a revised version with the DLL search restrictions applied, retaining the existing battery detection functionality.

BatteryIconsHardened.cs

Compile it using:

& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryIconsHardened.cs

It compiled successfully and passed the existing parsing tests. Windows runtime verification remains outstanding.
4. Verify the running executable yourself

You can inspect the loaded modules using PowerShell:

Get-Process BatteryIcons* |
    Select-Object -ExpandProperty Modules |
    Select-Object ModuleName, FileName |
    Format-Table -AutoSize

Check network connections:

Get-Process BatteryIcons* | ForEach-Object {
    Get-NetTCPConnection -OwningProcess $_.Id -ErrorAction SilentlyContinue
}

Check the executable signature:

Get-AuthenticodeSignature .\BatteryIcons.exe

This should return NotSigned, which is expected for a locally compiled executable without a code-signing certificate.
My recommendation

I'd be comfortable running the hardened version on my personal machine under a standard user account.

Before publishing it on GitHub, I would:

    Use the hardened source code.
    Avoid running it directly from Downloads.
    Avoid requesting administrator privileges.
    Publish the source alongside any compiled releases.
    Publish SHA-256 checksums for release binaries.
    Document the registry entry and native API usage.

The overall attack surface is small. There is no networking, external configuration parsing, automatic updating, plugin loading or third-party package dependency in the application code.



    
  
// Windows 10/11, .NET Framework 4.5+. No network or additional packages. Optional current-user startup entry via menu.
// Compile from Windows PowerShell in this folder:
// & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryIconsHardened.cs
// Run .\BatteryIconsHardened.exe or .\BatteryIconsHardened.exe /check for a one-off result.
// Protocol reference: github.com/gonjitti/wireless-device-battery-monitor
// src/drivers/keychron.cpp (legacy 1K status) and logitech.cpp (HID++ 2.0).
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Threading.Tasks;
using System.Text;

// Restrict native library searches for this assembly to the Windows system directory.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

class BatteryTray {
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid id);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_List_SizeW(out uint count, ref Guid id, string device, uint flags);
    [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
    static extern int CM_Get_Device_Interface_ListW(ref Guid id, string device, [Out] char[] list, uint count, uint flags);
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
    static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr sa, uint mode, uint flags, IntPtr template);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle file, IntPtr request);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, [Out] ushort[] caps);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] data, int length);
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] static extern bool HidD_GetFeature(SafeFileHandle h, [In,Out] byte[] data, int length);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);

    static string[] Paths() {
        Guid id; uint n;
        HidD_GetHidGuid(out id);
        if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0) throw new IOException();
        char[] list=new char[n];
        if(CM_Get_Device_Interface_ListW(ref id,null,list,n,0)!=0) throw new IOException();
        return new string(list).ToLowerInvariant().Split('\0');
    }
    static ushort[] Caps(SafeFileHandle h) {
        IntPtr p; ushort[] c=new ushort[32];
        if(HidD_GetPreparsedData(h,out p)) {
            try { if(HidP_GetCaps(p,c)==0x110000) return c; }
            finally { HidD_FreePreparsedData(p); }
        }
        throw new IOException();
    }
    internal static int MouseLevel(byte[] b) {
        if(b.Length<13 || b[0]!=0x51 || b[1]!=6 || b[2]!=1 || b[4]!=0x34 || b[5]!=0x34 ||
           (b[6]!=0x32 && b[6]!=0x33) || b[7]!=0xd0 || b[11]>100) return -1;
        return b[11];
    }
    static int Mouse(SafeFileHandle h, int size) {
        // Queue a status query only. No DPI, bindings or firmware commands.
        byte[] q=new byte[size]; q[0]=0x51; q[1]=6;
        if(!HidD_SetFeature(h,q,size)) return -1;
        for(int i=0;i<5;i++) {
            System.Threading.Thread.Sleep(40);
            byte[] b=new byte[size]; b[0]=0x51;
            if(HidD_GetFeature(h,b,size) && MouseLevel(b)>=0) return MouseLevel(b);
        }
        return -1;
    }

    // HID++ long reports, software ID 13. One outstanding request per handle.
    static byte[] Ask(FileStream f, byte slot, byte feature, int fn, int a, int b) {
        byte[] q=new byte[20]; q[0]=0x11; q[1]=slot; q[2]=feature;
        q[3]=(byte)(fn*16+13); q[4]=(byte)a; q[5]=(byte)b;
        Task send=f.WriteAsync(q,0,20);
        if(!send.Wait(750)) { CancelIoEx(f.SafeFileHandle,IntPtr.Zero); throw new IOException(); }
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while(clock.ElapsedMilliseconds<750) {
            byte[] r=new byte[20];
            Task<int> read=f.ReadAsync(r,0,20);
            if(!read.Wait(Math.Max(1,750-(int)clock.ElapsedMilliseconds))) {

