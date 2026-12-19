// Windows 10/11, .NET Framework 4.5+. No network or additional packages. Optional current-user startup entry via menu.
// Compile from Windows PowerShell in this folder:
// & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe BatteryIconsLocal.cs
// Run .\BatteryIconsLocal.exe or .\BatteryIconsLocal.exe /check for a one-off result.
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
using System.Security.AccessControl;
using System.Security.Principal;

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

    [StructLayout(LayoutKind.Sequential)]
    struct Attributes {
        public uint Size;
        public ushort Vendor, Product, Version;
    }
    [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)]
    static extern bool HidD_GetAttributes(SafeFileHandle file, ref Attributes attributes);

    internal static bool InterfaceMatches(string path,bool mouse) {
        if(String.IsNullOrEmpty(path) || path.Length>1024) return false;
        string prefix=mouse ? @"\\?\hid#vid_3434&pid_d030&mi_01&col01#"
                            : @"\\?\hid#vid_046d&pid_c548&mi_02&col";
        if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) return false;
        if(mouse) return true;
        string suffix=path.Substring(prefix.Length);
        return suffix.StartsWith("01#",StringComparison.Ordinal) || suffix.StartsWith("02#",StringComparison.Ordinal);
    }
    static string[] Paths() {
        Guid id; uint n;
        HidD_GetHidGuid(out id);
        if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0) throw new IOException();
        if(n<2 || n>1048576) throw new IOException();
        char[] list=new char[n];
        if(CM_Get_Device_Interface_ListW(ref id,null,list,n,0)!=0) throw new IOException();
        return new string(list).Split('\0');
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
        if(b==null || b.Length<13 || b[0]!=0x51 || b[1]!=6 || b[2]!=1 || b[4]!=0x34 || b[5]!=0x34 ||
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
        if(!send.Wait(750)) {
            CancelIoEx(f.SafeFileHandle,IntPtr.Zero);
            throw new TimeoutException();
        }
        var clock=System.Diagnostics.Stopwatch.StartNew();
        while(clock.ElapsedMilliseconds<750) {
            byte[] r=new byte[20];
            Task<int> read=f.ReadAsync(r,0,20);
            if(!read.Wait(Math.Max(1,750-(int)clock.ElapsedMilliseconds))) {
                CancelIoEx(f.SafeFileHandle,IntPtr.Zero);
                // Do not reuse the handle until the cancelled request completes.
                try { if(!read.Wait(250)) throw new TimeoutException(); }
                catch(AggregateException ex) {
                    ex.Handle(e=>e is OperationCanceledException || e is IOException);
                }
                return null;
            }
            if(read.Result!=20 || r[0]!=17 || r[1]!=slot) continue;
            if(r[2]==feature && r[3]==q[3]) return r;
            if((r[2]==255 || r[2]==143) && r[3]==feature && r[4]==q[3]) return null;
        }
        return null;
    }
    static byte Index(FileStream f,byte slot,int id) {
        byte[] r=Ask(f,slot,0,0,id>>8,id&255);
        return r==null || r[4]>=0x80 ? (byte)0 : r[4];
    }
    internal static bool Matches(string name) {
        if(String.IsNullOrEmpty(name) || name.Length>96) return false;
        string model=name.TrimEnd((char)0).Replace(" ","").Replace("-","").ToUpperInvariant();
        if(model.StartsWith("LOGITECH",StringComparison.Ordinal)) model=model.Substring(8);
        else if(model.StartsWith("LOGI",StringComparison.Ordinal)) model=model.Substring(4);
        return model=="MXKEYSS" || model=="MXKEYSSPLUS" || model=="MXKEYSS+";
    }
    static int Keyboard(FileStream f) {
        for(byte slot=1;slot<=6;slot++) {
            byte id=Index(f,slot,5);
            if(id==0) continue;
            byte[] r=Ask(f,slot,id,0,0,0);
            if(r==null || r[4]==0 || r[4]>96) continue;
            int length=r[4]; string name="";
            for(int offset=0;offset<length;offset+=16) {
                r=Ask(f,slot,id,1,offset,0);
                if(r==null) break;
                name+=Encoding.ASCII.GetString(r,4,Math.Min(16,length-offset));
            }
            if(name.Length!=length || !Matches(name)) continue;
            foreach(int code in new int[]{0x1004,0x1000}) {
                byte battery=Index(f,slot,code);
                if(battery==0) continue;
                r=Ask(f,slot,battery,code==0x1004?1:0,0,0);
                if(r!=null && r[4]>0 && r[4]<=100) return r[4];
            }
        }
        return -1;
    }
    static int Query(bool mouse) {
        foreach(string path in Paths()) {
            if(!InterfaceMatches(path,mouse)) continue;
            using(var h=CreateFileW(path,0xc0000000,3,IntPtr.Zero,3,mouse?0u:0x40000000u,IntPtr.Zero)) {
                if(h.IsInvalid) continue;
                var id=new Attributes { Size=(uint)Marshal.SizeOf(typeof(Attributes)) };
                if(!HidD_GetAttributes(h,ref id)) continue;
                if(mouse ? (id.Vendor!=0x3434 || id.Product!=0xd030)
                         : (id.Vendor!=0x046d || id.Product!=0xc548)) continue;
                ushort[] c=Caps(h); // usage, usage page, input, output, feature lengths
                if(mouse && c[1]==0x8c && c[4]>=16 && c[4]<=1024) return Mouse(h,c[4]);
                if(!mouse && c[2]==20 && c[3]==20 &&
                    ((c[1]==0xff00 && c[0]==2) || (c[1]==0xff43 && c[0]==0x202))) {
                    using(var f=new FileStream(h,FileAccess.ReadWrite,1,true)) return Keyboard(f);
                }
            }
        }
        return -1;
    }
    static int Poll(bool mouse) {
        try { return Query(mouse); }
        catch(UnauthorizedAccessException) { return -2; }
        catch(TimeoutException) { return -3; }
        catch(IOException) { return -4; }
        catch(OperationCanceledException) { return -3; }
        catch(AggregateException ex) {
            ex.Handle(e=>e is IOException || e is OperationCanceledException);
            return -4;
        }
    }
    static string Value(int n) {
        switch(n) {
            case -2: return "Access denied";
            case -3: return "Timed out";
            case -4: return "Device I/O failed";
            case -5: return "Checking";
            case -6: return "Unexpected device error";
            default: return n<0 ? "Unavailable" : n+"%";
        }
    }
    // Only one outstanding worker per device. A delayed driver cannot queue more workers.
    // A timeout bounds the wait for a result, not the lifetime of a kernel request.
    internal sealed class Reader {
        Task<int> pending;
        readonly Func<int> query;
        readonly int limit;
        internal Reader(Func<int> query,int limit) { this.query=query; this.limit=limit; }
        internal async Task<int> Read() {
            if(pending!=null && !pending.IsCompleted) return -3;
            pending=Task.Run(query);
            var job=pending;
            if(await Task.WhenAny(job,Task.Delay(limit))!=job) return -3;
            if(job.IsFaulted) {
                var cause=job.Exception.GetBaseException();
                System.Diagnostics.Debug.WriteLine(cause.GetType().Name);
                return -6;
            }
            return job.IsCanceled ? -3 : job.Result;
        }
    }
    static readonly Reader[] readers={new Reader(()=>Poll(false),12000),new Reader(()=>Poll(true),3000)};
    static Icon Draw(int n,bool mouse) {
        using(var bmp=new Bitmap(32,32))
        using(var g=Graphics.FromImage(bmp))
        using(var ink=new SolidBrush(Color.FromArgb(28,34,42)))
        using(var face=new SolidBrush(Color.White)) {
            g.Clear(Color.Transparent);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if(mouse) {
                g.FillEllipse(ink,5,0,22,26);
                g.FillEllipse(face,7,2,18,22);
                g.FillRectangle(ink,15,1,2,11);
                g.FillRectangle(ink,6,11,20,2);
                g.FillRectangle(ink,14,4,4,5);
            } else {
                g.FillRectangle(ink,0,4,32,20);
                g.FillRectangle(face,2,6,28,16);
                for(int x=4;x<28;x+=5) {
                    g.FillRectangle(ink,x,8,3,3);
                    g.FillRectangle(ink,x,13,3,3);
                }
                g.FillRectangle(ink,8,18,16,2);
            }
            // Battery strip below the device. Grey when no reading is available.
            g.FillRectangle(ink,2,26,28,6);
            g.FillRectangle(Brushes.Gray,4,27,24,4);
            if(n>=0) g.FillRectangle(n<15?Brushes.OrangeRed:Brushes.MediumSpringGreen,
                                      4,27,Math.Max(2,(24*n+50)/100),4);
            IntPtr handle=bmp.GetHicon();
            try { using(var icon=Icon.FromHandle(handle)) return (Icon)icon.Clone(); }
            finally { DestroyIcon(handle); }
        }
    }
    static NotifyIcon[] icons=new NotifyIcon[2];
    static string[] names={"MX Keys S","Keychron M3"};
    static bool[] low=new bool[2];
    static bool closing;
    static readonly bool[] busy=new bool[2];
    static void Show(int i,int n) {
        var item=icons[i]; var old=item.Icon;
        item.Text=names[i]+" - "+Value(n);
        item.Icon=Draw(n,i==1); item.Visible=true;
        if(old!=null) old.Dispose();
        if(n<0) return;
        if(n<15 && !low[i]) item.ShowBalloonTip(5000,names[i],"Battery at "+Value(n),ToolTipIcon.Warning);
        low[i]=n<15;
    }
    static async void RefreshOne(int i) {
        if(busy[i] || closing) return;
        busy[i]=true;
        try {
            int n=await readers[i].Read();
            if(!closing) Show(i,n);
        } finally { busy[i]=false; }
    }
    static void Refresh(object sender,EventArgs e) {
        RefreshOne(0);
        RefreshOne(1);
    }
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string StartupName="BatteryIcons.MXKeysS.M3";
    static void StartupOption(ContextMenuStrip menu) {
        var option=new ToolStripMenuItem("Start when I sign in");
        menu.Items.Add(option);
        string command="\""+Application.ExecutablePath+"\"";
        try {
            var hive=Microsoft.Win32.Registry.CurrentUser;
            using(var key=hive.OpenSubKey(RunKey)) {
                object current=key==null ? null : key.GetValue(StartupName,null,Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                option.Checked=command.Equals(current);
                if(current!=null && !option.Checked) {
                    option.Text="Startup entry belongs to another copy";
                    option.Enabled=false;
                }
            }
        } catch(System.Security.SecurityException) { option.Enabled=false; }
          catch(UnauthorizedAccessException) { option.Enabled=false; }
          catch(IOException) { option.Enabled=false; }
        option.Click+=delegate {
            try {
                using(var key=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) {
                    object current=key.GetValue(StartupName,null,Microsoft.Win32.RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if(option.Checked ? !command.Equals(current) : current!=null) {
                        MessageBox.Show("Startup entry changed. Restart the app to review it."); return;
                    }
                    if(option.Checked) key.DeleteValue(StartupName,false);
                    else key.SetValue(StartupName,command,Microsoft.Win32.RegistryValueKind.String);
                    option.Checked=!option.Checked;
                }
            } catch(System.Security.SecurityException) { MessageBox.Show("Startup change denied."); }
              catch(UnauthorizedAccessException) { MessageBox.Show("Startup change denied."); }
              catch(IOException) { MessageBox.Show("Unable to update startup."); }
        };
    }
    [STAThread] static void Main(string[] args) {
        bool check=args.Length==1 && args[0]=="/check";
        if(args.Length!=0 && !check) {
            MessageBox.Show("Only /check is supported. Run without arguments for tray mode."); return;
        }
        using(var identity=WindowsIdentity.GetCurrent()) {
            if(new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) {
                MessageBox.Show("Run BatteryIcons without administrator privileges."); return;
            }
            if(check) {
                var values=Task.WhenAll(readers[0].Read(),readers[1].Read()).GetAwaiter().GetResult();
                MessageBox.Show(names[0]+": "+Value(values[0])+"\r\n"+names[1]+": "+Value(values[1]),"Battery check");
                return;
            }
            var sid=identity.User;
            var acl=new MutexSecurity();
            acl.SetAccessRuleProtection(true,false);
            acl.AddAccessRule(new MutexAccessRule(sid,MutexRights.FullControl,AccessControlType.Allow));
            bool first;
            System.Threading.Mutex gate;
            try {
                gate=new System.Threading.Mutex(false,@"Local\BatteryIcons.Local."+sid.Value,out first,acl);
            } catch(UnauthorizedAccessException) { MessageBox.Show("Cannot open the session lock."); return; }
              catch(System.Threading.WaitHandleCannotBeOpenedException) { MessageBox.Show("Session lock unavailable."); return; }
            using(gate) {
                if(!first) { MessageBox.Show("BatteryIcons is already running."); return; }
                RunTray();
            }
        }
    }
    static void RunTray() {
        Application.EnableVisualStyles();
        using(var menu=new ContextMenuStrip())
        using(var timer=new Timer()) {
            menu.Items.Add("Refresh now",null,Refresh);
            StartupOption(menu);
            menu.Items.Add("Exit",null,delegate { closing=true; Application.ExitThread(); });
            for(int i=0;i<2;i++) {
                icons[i]=new NotifyIcon(); icons[i].ContextMenuStrip=menu;
                icons[i].DoubleClick+=Refresh; Show(i,-5);
            }
            timer.Interval=300000; timer.Tick+=Refresh; timer.Start();
            Application.Idle+=First;
            Application.Run();
            foreach(var item in icons) { var img=item.Icon; item.Dispose(); img.Dispose(); }
        }
    }
    static void First(object sender,EventArgs e) {
        Application.Idle-=First; Refresh(sender,e);
    }
}
