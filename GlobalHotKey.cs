using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace QuickClock;

public sealed class GlobalHotkey : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;

    private const int WM_KEYDOWN = 0x0100;
    private const int WM_KEYUP = 0x0101;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int WM_SYSKEYUP = 0x0105;

    private const int VK_ESCAPE = 0x1B;
    private const int VK_BACKTICK = 0xC0;

    private bool escPressed;
    private bool backtickPressed;
    private bool suppressBacktick;

    private IntPtr hookId;

    public event Action? Triggered;

    private delegate IntPtr HookProc(
        int nCode, IntPtr wParam, IntPtr lParam
    );

    private readonly HookProc hookCallback;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(
        int idHook,
        HookProc lpfn,
        IntPtr hMod,
        uint dwThreadId
    );

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(
        IntPtr hhk
    );

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(
        IntPtr hhk,
        int nCode,
        IntPtr wParam,
        IntPtr lParam
    );

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetModuleHandle(
        string? lpModuleName
    );

    public GlobalHotkey()
    {
        hookCallback = KeyboardCallback;

        hookId = SetWindowsHookEx(
            WH_KEYBOARD_LL,
            hookCallback,
            GetModuleHandle(null),
            0
        );

        if (hookId == IntPtr.Zero)
            throw new Win32Exception(
                Marshal.GetLastWin32Error()
            );
    }

    private IntPtr KeyboardCallback(
        int nCode,
        IntPtr wParam,
        IntPtr lParam
    )
    {
        if (nCode >= 0)
        {
            int key = Marshal.ReadInt32(lParam);
            int message = wParam.ToInt32();

            bool keyDown =
                message == WM_KEYDOWN ||
                message == WM_SYSKEYDOWN;

            bool keyUp =
                message == WM_KEYUP ||
                message == WM_SYSKEYUP;

            if (key == VK_ESCAPE)
            {
                if (keyDown)
                    escPressed = true;

                if (keyUp)
                    escPressed = false;
            }

            if (key == VK_BACKTICK)
            {
                if (keyDown && !backtickPressed)
                {
                    backtickPressed = true;
                    suppressBacktick = escPressed;

                    if (suppressBacktick)
                        Triggered?.Invoke();
                }

                if (suppressBacktick)
                {
                    if (keyUp)
                    {
                        backtickPressed = false;
                        suppressBacktick = false;
                    }

                    return (IntPtr)1;
                }

                if (keyUp)
                    backtickPressed = false;
            }
        }

        return CallNextHookEx(
            hookId, nCode, wParam, lParam
        );
    }

    public void Dispose()
    {
        if (hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(hookId);
            hookId = IntPtr.Zero;
        }
    }
}