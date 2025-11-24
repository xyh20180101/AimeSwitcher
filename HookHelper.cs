using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace AimeSwitcher;

public static class HookHelper
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public int vkCode;
        public int scanCode;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern bool GetMessage(out MSG msg, IntPtr hWnd, uint filterMin, uint filterMax);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage(ref MSG msg);

    [DllImport("user32.dll")]
    private static extern void PostQuitMessage(int code);

    struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public POINT pt;
    }

    struct POINT
    {
        public int X;
        public int Y;
    }

    private const uint KEYEVENTF_KEYUP = 0x0002;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private static LowLevelKeyboardProc _proc = HookCallback;
    private static IntPtr _hookID = IntPtr.Zero;
    private static Config _config = null;
    private static ConcurrentDictionary<int, bool> _pressStatus = [];
    private static ConcurrentDictionary<int, DateTime> _pressTime = [];

    private static IntPtr SetHook(LowLevelKeyboardProc proc)
    {
        var hMod = GetModuleHandle(null);
        return SetWindowsHookEx(WH_KEYBOARD_LL, proc, hMod, 0);
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var kb = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            int vkCode = kb.vkCode;

            if (wParam == (IntPtr)WM_KEYDOWN)
                HandleKeyDown(vkCode);
            else if (wParam == (IntPtr)WM_KEYUP)
                HandleKeyUp(vkCode);
        }

        return CallNextHookEx(_hookID, nCode, wParam, lParam);
    }

    private static void HandleKeyDown(int vkCode)
    {
        if (_config.Mappings.ContainsKey(vkCode) && (!_pressStatus.ContainsKey(vkCode) || !_pressStatus[vkCode]))
        {
            Console.WriteLine($"key down: {vkCode}");
            _pressStatus[vkCode] = true;
            _pressTime[vkCode] = DateTime.Now;
            _ = CheckLongPress(vkCode);
        }
    }

    private static void HandleKeyUp(int vkCode)
    {
        if (_config.Mappings.ContainsKey(vkCode))
        {
            Console.WriteLine($"key up: {vkCode}");
            _pressStatus[vkCode] = false;
        }
    }

    private static async Task CheckLongPress(int vkCode)
    {
        await Task.Delay(_config.LongPressDuration);

        if (!_pressStatus.TryGetValue(vkCode, out var stillPressed) || !stillPressed)
            return;

        if (_pressTime.TryGetValue(vkCode, out var start) &&
            (DateTime.Now - start).TotalMilliseconds >= _config.LongPressDuration)
        {
            Console.WriteLine($"long press: {vkCode}");
            try
            {
                if(LongPress is not null)
                    await LongPress.Invoke(vkCode);
            }
            catch (Exception e)
            {
                Console.WriteLine($"long press event exception: {e}");
            }
        }
    }

    public static event Func<int, Task>? LongPress;

    public static void SetHook(Config config)
    {
        _config = config;
        _hookID = SetHook(_proc);

        if (_hookID == IntPtr.Zero)
        {
            Console.WriteLine("set hook failed");
        }
    }

    public static void Unhook()
    {
        if (_hookID != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookID);
            PostQuitMessage(0);
        }
    }

    public static void SendKey(int vkCode, bool isKeyDown)
    {
        try
        {
            keybd_event((byte)vkCode, 0, isKeyDown ? 0 : KEYEVENTF_KEYUP, UIntPtr.Zero);
        }
        catch (Exception e)
        {
            Console.WriteLine($"send key exception: {e}");
        }
    }

    public static void Loop()
    {
        while (GetMessage(out var msg, IntPtr.Zero, 0, uint.MaxValue))
        {
            DispatchMessage(ref msg);
        }
    }
}
