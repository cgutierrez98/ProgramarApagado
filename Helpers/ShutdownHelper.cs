using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ProgramarApagado.Models;

namespace ProgramarApagado.Helpers
{
    /// <summary>
    /// Ejecuta acciones de energía del sistema (apagar, reiniciar, suspender, hibernar, bloquear)
    /// mediante Win32 P/Invoke con respaldo en shutdown.exe para apagado y reinicio.
    /// </summary>
    internal static class ShutdownHelper
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool LockWorkStation();

        [DllImport("powrprof.dll", SetLastError = true)]
        private static extern bool SetSuspendState(bool hibernate, bool forceCritical, bool disableWakeEvent);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool LookupPrivilegeValue(
            string? lpSystemName, string lpName, out long lpLuid);

        [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(
            IntPtr htok, bool disall, ref TokPriv1Luid st, int len,
            IntPtr prev, IntPtr relen);

        [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool OpenProcessToken(
            IntPtr h, uint acc, out IntPtr phtok);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const uint EWX_SHUTDOWN = 0x00000001;
        private const uint EWX_REBOOT = 0x00000002;
        private const uint EWX_POWEROFF = 0x00000008;
        private const uint EWX_FORCEIFHUNG = 0x00000010;
        private const uint EWX_FORCE = 0x00000004;

        private const uint TOKEN_ADJUST_PRIVILEGES = 0x00000020;
        private const uint TOKEN_QUERY = 0x00000008;
        private const int SE_PRIVILEGE_ENABLED = 0x00000002;
        private const int ERROR_NOT_ALL_ASSIGNED = 1300;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct TokPriv1Luid
        {
            public int count;
            public long luid;
            public int attr;
        }

        public static void Execute(PowerAction action, bool forceClose = false)
        {
            switch (action)
            {
                case PowerAction.Shutdown:
                    Shutdown(forceClose);
                    break;
                case PowerAction.Restart:
                    Restart(forceClose);
                    break;
                case PowerAction.Sleep:
                    Sleep(forceClose);
                    break;
                case PowerAction.Hibernate:
                    Hibernate(forceClose);
                    break;
                case PowerAction.Lock:
                    Lock();
                    break;
            }
        }

        public static void Shutdown(bool forceClose = false)
        {
            uint flags = EWX_POWEROFF | EWX_SHUTDOWN | (forceClose ? EWX_FORCE : EWX_FORCEIFHUNG);
            if (!TryExitWindowsEx(flags))
            {
                TryShutdownExe(forceClose ? "/s /f /t 0" : "/s /t 0");
            }
        }

        public static void Restart(bool forceClose = false)
        {
            uint flags = EWX_REBOOT | (forceClose ? EWX_FORCE : EWX_FORCEIFHUNG);
            if (!TryExitWindowsEx(flags))
            {
                TryShutdownExe(forceClose ? "/r /f /t 0" : "/r /t 0");
            }
        }

        public static void Sleep(bool forceClose = false)
        {
            try
            {
                EnableShutdownPrivilege();
                SetSuspendState(hibernate: false, forceCritical: forceClose, disableWakeEvent: false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Sleep error: {ex}");
            }
        }

        public static void Hibernate(bool forceClose = false)
        {
            try
            {
                EnableShutdownPrivilege();
                if (!SetSuspendState(hibernate: true, forceCritical: forceClose, disableWakeEvent: false))
                {
                    TryShutdownExe("/h");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Hibernate error: {ex}");
            }
        }

        public static void Lock()
        {
            try
            {
                LockWorkStation();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Lock error: {ex}");
            }
        }

        private static void TryShutdownExe(string arguments)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TryShutdownExe error: {ex}");
            }
        }

        private static bool TryExitWindowsEx(uint flags)
        {
            try
            {
                EnableShutdownPrivilege();
                return ExitWindowsEx(flags, 0);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"TryExitWindowsEx error: {ex}");
                return false;
            }
        }

        private static bool EnableShutdownPrivilege()
        {
            var tok = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(
                        Process.GetCurrentProcess().Handle,
                        TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out tok))
                {
                    return false;
                }

                var lk = new TokPriv1Luid
                {
                    count = 1,
                    luid = 0,
                    attr = SE_PRIVILEGE_ENABLED
                };

                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out lk.luid))
                {
                    return false;
                }

                var ok = AdjustTokenPrivileges(
                    tok, false, ref lk, Marshal.SizeOf(lk),
                    IntPtr.Zero, IntPtr.Zero);

                return ok && Marshal.GetLastWin32Error() != ERROR_NOT_ALL_ASSIGNED;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (tok != IntPtr.Zero)
                {
                    CloseHandle(tok);
                }
            }
        }
    }
}
