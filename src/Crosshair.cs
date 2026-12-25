using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal static class Program
{
    private const string ClassName = "CrosshairOverlayWnd";
    private const string MutexName = @"Local\CrosshairOverlaySingleInstance";
    private const string ConfigFileName = "config.ini";
    private const string AppTitle = "Crosshair 准星";

    private const int WS_POPUP = unchecked((int)0x80000000);
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private const int SW_HIDE = 0;
    private const int SW_SHOWNOACTIVATE = 4;

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private const int WM_DESTROY = 0x0002;
    private const int WM_HOTKEY = 0x0312;
    private const int WM_DISPLAYCHANGE = 0x007E;
    private const int WM_NULL = 0x0000;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_RBUTTONUP = 0x0205;

    private const int TRAY_MSG = 0x8000 + 1;

    private const int IDM_TOGGLE = 101;
    private const int IDM_RELOAD = 102;
    private const int IDM_EDIT = 103;
    private const int IDM_EXIT = 104;
    private const int IDM_TOP = 105;

    private const uint MOD_CONTROL = 0x0002;
    private const int VK_O = 0x4F;
    private const int HOTKEY_TOGGLE = 1;

    private const uint ULW_ALPHA = 0x00000002;
    private const uint MONITOR_DEFAULTTOPRIMARY = 1;

    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;
    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;
    private const uint NIM_SETVERSION = 0x00000004;

    private const uint IMAGE_ICON = 1;
    private const uint LR_DEFAULTSIZE = 0x00000040;
    private const uint LR_SHARED = 0x00008000;

    private const uint MF_STRING = 0x00000000;
    private const uint TPM_RETURNCMD = 0x0100;
    private const uint TPM_RIGHTBUTTON = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
        public POINT(int x, int y) { X = x; Y = y; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE
    {
        public int CX;
        public int CY;
        public SIZE(int cx, int cy) { CX = cx; CY = cy; }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BLENDFUNCTION
    {
        public byte BlendOp;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WNDCLASSEX
    {
        public int cbSize;
        public uint style;
        public IntPtr lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public IntPtr hInstance;
        public IntPtr hIcon;
        public IntPtr hCursor;
        public IntPtr hbrBackground;
        public string lpszMenuName;
        public string lpszClassName;
        public IntPtr hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string lpModuleName);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern ushort RegisterClassEx(ref WNDCLASSEX lpwcx);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateWindowEx(int dwExStyle, string lpClassName, string lpWindowName, int dwStyle, int x, int y, int nWidth, int nHeight, IntPtr hWndParent, IntPtr hMenu, IntPtr hInstance, IntPtr lpParam);
    [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, uint dwFlags);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);
    [DllImport("user32.dll")] private static extern bool GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
    [DllImport("user32.dll")] private static extern bool TranslateMessage(ref MSG lpMsg);
    [DllImport("user32.dll")] private static extern IntPtr DispatchMessage(ref MSG lpMsg);
    [DllImport("user32.dll")] private static extern bool PostQuitMessage(int nExitCode);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, int vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, int uIDNewItem, string lpNewItem);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(IntPtr hMenu);
    [DllImport("user32.dll")] private static extern int TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImage(IntPtr hinst, IntPtr lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr ShellExecute(IntPtr hwnd, string lpOperation, string lpFile, string lpParameters, string lpDirectory, int nShowCmd);

    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER pbmi, uint usage, out IntPtr ppvBits, IntPtr hSection, uint offset);

    private sealed class Settings
    {
        public int Arm = 30;
        public int Gap = 4;
        public int Thickness = 1;
        public int Red = 0;
        public int Green = 0;
        public int Blue = 0;
        public int Alpha = 255;
    }

    private static Settings _cfg;
    private static IntPtr _hwnd = IntPtr.Zero;
    private static IntPtr _trayIcon = IntPtr.Zero;
    private static WndProcDelegate _wndProcKeepAlive;
    private static int _winSize;
    private static string _configPath;

    private static int Main()
    {
        bool createdNew;
        using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
        {
            if (!createdNew)
            {
                return 0;
            }

            try { SetProcessDPIAware(); }
            catch { }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _configPath = Path.Combine(baseDir, ConfigFileName);
            _cfg = LoadSettings(_configPath);

            _winSize = ComputeWindowSize();

            IntPtr hInstance = GetModuleHandle(null);
            _wndProcKeepAlive = new WndProcDelegate(WndProc);

            WNDCLASSEX wc = new WNDCLASSEX();
            wc.cbSize = Marshal.SizeOf(typeof(WNDCLASSEX));
            wc.style = 0;
            wc.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcKeepAlive);
            wc.hInstance = hInstance;
            wc.hCursor = IntPtr.Zero;
            wc.hbrBackground = IntPtr.Zero;
            wc.lpszClassName = ClassName;

            if (RegisterClassEx(ref wc) == 0)
            {
                return 1;
            }

            RECT monitor = GetPrimaryMonitorRect();
            int cx = (monitor.Left + monitor.Right) / 2;
            int cy = (monitor.Top + monitor.Bottom) / 2;
            int x = cx - _winSize / 2;
            int y = cy - _winSize / 2;

            int exStyle = WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;

            _hwnd = CreateWindowEx(exStyle, ClassName, "Crosshair", WS_POPUP, x, y, _winSize, _winSize, IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
            if (_hwnd == IntPtr.Zero)
            {
                return 1;
            }

            DrawCrosshair(x, y);
            ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
            SetWindowPos(_hwnd, HWND_TOPMOST, x, y, _winSize, _winSize, SWP_NOACTIVATE | SWP_SHOWWINDOW);

            AddTrayIcon();
            RegisterHotKey(_hwnd, HOTKEY_TOGGLE, MOD_CONTROL, VK_O);

            MSG msg;
            while (GetMessage(out msg, IntPtr.Zero, 0, 0))
            {
                TranslateMessage(ref msg);
                DispatchMessage(ref msg);
            }
        }

        return 0;
    }

    private static void AddTrayIcon()
    {
        _trayIcon = LoadImage(GetModuleHandle(null), new IntPtr(1), IMAGE_ICON, 0, 0, LR_DEFAULTSIZE | LR_SHARED);
        if (_trayIcon == IntPtr.Zero)
        {
            _trayIcon = LoadImage(IntPtr.Zero, new IntPtr(32512), IMAGE_ICON, 0, 0, LR_DEFAULTSIZE | LR_SHARED);
        }

        NOTIFYICONDATA nid = new NOTIFYICONDATA();
        nid.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
        nid.hWnd = _hwnd;
        nid.uID = 1;
        nid.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
        nid.uCallbackMessage = TRAY_MSG;
        nid.hIcon = _trayIcon;
        nid.szTip = "Crosshair 准星（左键开关 / 右键菜单）";
        Shell_NotifyIcon(NIM_ADD, ref nid);

        nid.uVersion = 4;
        Shell_NotifyIcon(NIM_SETVERSION, ref nid);
    }

    private static void RemoveTrayIcon()
    {
        NOTIFYICONDATA nid = new NOTIFYICONDATA();
        nid.cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA));
        nid.hWnd = _hwnd;
        nid.uID = 1;
        Shell_NotifyIcon(NIM_DELETE, ref nid);
    }

    private static void ShowTrayMenu()
    {
        POINT pt;
        GetCursorPos(out pt);

        IntPtr hMenu = CreatePopupMenu();
        if (hMenu == IntPtr.Zero)
        {
            return;
        }

        string toggleText = IsWindowVisible(_hwnd) ? "隐藏准星" : "显示准星";
        AppendMenu(hMenu, MF_STRING, IDM_TOGGLE, toggleText);
        AppendMenu(hMenu, MF_STRING, IDM_TOP, "重新置顶");
        AppendMenu(hMenu, MF_STRING, IDM_RELOAD, "重新加载配置");
        AppendMenu(hMenu, MF_STRING, IDM_EDIT, "编辑配置文件");
        AppendMenu(hMenu, MF_STRING, IDM_EXIT, "退出");

        SetForegroundWindow(_hwnd);
        int cmd = TrackPopupMenu(hMenu, TPM_RETURNCMD | TPM_RIGHTBUTTON, pt.X, pt.Y, 0, _hwnd, IntPtr.Zero);
        DestroyMenu(hMenu);
        PostMessage(_hwnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);

        switch (cmd)
        {
            case IDM_TOGGLE:
                ToggleVisible();
                break;
            case IDM_TOP:
                SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                break;
            case IDM_RELOAD:
                ReloadConfig();
                break;
            case IDM_EDIT:
                ShellExecute(_hwnd, "open", _configPath, null, null, 1);
                break;
            case IDM_EXIT:
                DestroyWindow(_hwnd);
                break;
        }
    }

    private static void ToggleVisible()
    {
        if (IsWindowVisible(_hwnd))
        {
            ShowWindow(_hwnd, SW_HIDE);
        }
        else
        {
            ShowWindow(_hwnd, SW_SHOWNOACTIVATE);
            SetWindowPos(_hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }
    }

    private static int ComputeWindowSize()
    {
        return _cfg.Arm * 2 + _cfg.Gap * 2 + _cfg.Thickness + 2;
    }

    private static void ReloadConfig()
    {
        _cfg = LoadSettings(_configPath);
        _winSize = ComputeWindowSize();

        RECT monitor = GetPrimaryMonitorRect();
        int cx = (monitor.Left + monitor.Right) / 2;
        int cy = (monitor.Top + monitor.Bottom) / 2;
        int x = cx - _winSize / 2;
        int y = cy - _winSize / 2;

        SetWindowPos(_hwnd, HWND_TOPMOST, x, y, _winSize, _winSize, SWP_NOACTIVATE);
        DrawCrosshair(x, y);
    }

    private static IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case TRAY_MSG:
            {
                int mouseMsg = lParam.ToInt32() & 0xFFFF;
                if (mouseMsg == WM_LBUTTONUP || mouseMsg == WM_LBUTTONDBLCLK)
                {
                    ToggleVisible();
                }
                else if (mouseMsg == WM_RBUTTONUP)
                {
                    ShowTrayMenu();
                }
                return IntPtr.Zero;
            }

            case WM_HOTKEY:
                if (wParam.ToInt32() == HOTKEY_TOGGLE)
                {
                    ToggleVisible();
                }
                return IntPtr.Zero;

            case WM_DISPLAYCHANGE:
            {
                RECT monitor = GetPrimaryMonitorRect();
                int cx = (monitor.Left + monitor.Right) / 2;
                int cy = (monitor.Top + monitor.Bottom) / 2;
                int x = cx - _winSize / 2;
                int y = cy - _winSize / 2;
                SetWindowPos(hWnd, HWND_TOPMOST, x, y, _winSize, _winSize, SWP_NOACTIVATE);
                DrawCrosshair(x, y);
                return IntPtr.Zero;
            }

            case WM_DESTROY:
                RemoveTrayIcon();
                UnregisterHotKey(hWnd, HOTKEY_TOGGLE);
                PostQuitMessage(0);
                return IntPtr.Zero;
        }

        return DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private static RECT GetPrimaryMonitorRect()
    {
        RECT rect = new RECT();
        rect.Right = 1920;
        rect.Bottom = 1080;

        POINT origin = new POINT(0, 0);
        IntPtr hMon = MonitorFromPoint(origin, MONITOR_DEFAULTTOPRIMARY);
        if (hMon != IntPtr.Zero)
        {
            MONITORINFO mi = new MONITORINFO();
            mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (GetMonitorInfo(hMon, ref mi))
            {
                return mi.rcMonitor;
            }
        }
        return rect;
    }

    private static void DrawCrosshair(int x, int y)
    {
        int s = _winSize;
        int bytes = s * s * 4;
        byte[] buffer = new byte[bytes];

        int c = s / 2;
        int arm = _cfg.Arm;
        int gap = _cfg.Gap;
        int thick = _cfg.Thickness;
        byte a = (byte)_cfg.Alpha;
        byte r = (byte)_cfg.Red;
        byte g = (byte)_cfg.Green;
        byte b = (byte)_cfg.Blue;

        int half = (thick - 1) / 2;
        int startLeft = c - gap - arm;
        int endRight = c + gap + arm;

        for (int t = -half; t < thick - half; t++)
        {
            int row = c + t;
            if (row >= 0 && row < s)
            {
                for (int px = startLeft; px <= endRight; px++)
                {
                    if (px < 0 || px >= s) continue;
                    if (px >= c - gap && px <= c + gap - 1) continue;
                    SetPixel(buffer, s, px, row, b, g, r, a);
                }
            }

            int col = c + t;
            if (col >= 0 && col < s)
            {
                for (int py = startLeft; py <= endRight; py++)
                {
                    if (py < 0 || py >= s) continue;
                    if (py >= c - gap && py <= c + gap - 1) continue;
                    SetPixel(buffer, s, col, py, b, g, r, a);
                }
            }
        }

        BITMAPINFOHEADER bi = new BITMAPINFOHEADER();
        bi.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
        bi.biWidth = s;
        bi.biHeight = -s;
        bi.biPlanes = 1;
        bi.biBitCount = 32;
        bi.biCompression = 0;

        IntPtr hdcScreen = GetDC(IntPtr.Zero);
        IntPtr hdcMem = CreateCompatibleDC(hdcScreen);
        IntPtr bits;
        IntPtr hBmp = CreateDIBSection(hdcMem, ref bi, 0, out bits, IntPtr.Zero, 0);

        if (hBmp == IntPtr.Zero)
        {
            DeleteDC(hdcMem);
            ReleaseDC(IntPtr.Zero, hdcScreen);
            return;
        }

        IntPtr hOld = SelectObject(hdcMem, hBmp);
        Marshal.Copy(buffer, 0, bits, bytes);

        POINT ptDst = new POINT(x, y);
        POINT ptSrc = new POINT(0, 0);
        SIZE size = new SIZE(s, s);
        BLENDFUNCTION blend = new BLENDFUNCTION();
        blend.BlendOp = 0;
        blend.BlendFlags = 0;
        blend.SourceConstantAlpha = 255;
        blend.AlphaFormat = 1;

        UpdateLayeredWindow(_hwnd, hdcScreen, ref ptDst, ref size, hdcMem, ref ptSrc, 0, ref blend, ULW_ALPHA);

        SelectObject(hdcMem, hOld);
        DeleteObject(hBmp);
        DeleteDC(hdcMem);
        ReleaseDC(IntPtr.Zero, hdcScreen);
    }

    private static void SetPixel(byte[] buffer, int stride, int px, int py, byte b, byte g, byte r, byte a)
    {
        int idx = (py * stride + px) * 4;
        buffer[idx] = b;
        buffer[idx + 1] = g;
        buffer[idx + 2] = r;
        buffer[idx + 3] = a;
    }

    private static Settings LoadSettings(string path)
    {
        Settings cfg = new Settings();
        try
        {
            if (!File.Exists(path))
            {
                File.WriteAllText(path, DefaultConfigText, new UTF8Encoding(false));
                return cfg;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("[")) continue;

                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();

                switch (key)
                {
                    case "arm": cfg.Arm = Clamp(ParseInt(val, cfg.Arm), 2, 400); break;
                    case "gap": cfg.Gap = Clamp(ParseInt(val, cfg.Gap), 0, 100); break;
                    case "thickness": cfg.Thickness = Clamp(ParseInt(val, cfg.Thickness), 1, 10); break;
                    case "red": cfg.Red = Clamp(ParseInt(val, cfg.Red), 0, 255); break;
                    case "green": cfg.Green = Clamp(ParseInt(val, cfg.Green), 0, 255); break;
                    case "blue": cfg.Blue = Clamp(ParseInt(val, cfg.Blue), 0, 255); break;
                    case "alpha": cfg.Alpha = Clamp(ParseInt(val, cfg.Alpha), 0, 255); break;
                }
            }
        }
        catch
        {
            return new Settings();
        }
        return cfg;
    }

    private static int ParseInt(string text, int fallback)
    {
        int value;
        if (int.TryParse(text, out value))
        {
            return value;
        }
        return fallback;
    }

    private static int Clamp(int value, int min, int max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }

    private const string DefaultConfigText =
        "; Crosshair 配置文件（UTF-8）\r\n" +
        "; 修改后可在托盘菜单选择“重新加载配置”，无需重启\r\n" +
        "; arm：单臂长度（像素，默认 30）\r\n" +
        "; gap：中心留空半径（像素，0 = 实心）\r\n" +
        "; thickness：线宽（像素，1~2 为纤细）\r\n" +
        "; red/green/blue：颜色（0,0,0 = 黑色）\r\n" +
        "; alpha：不透明度（0~255）\r\n" +
        "\r\n" +
        "arm=30\r\n" +
        "gap=4\r\n" +
        "thickness=1\r\n" +
        "red=0\r\n" +
        "green=0\r\n" +
        "blue=0\r\n" +
        "alpha=255\r\n";
}
