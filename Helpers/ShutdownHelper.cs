using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ProgramarApagado.Helpers
{
    /// <summary>
    /// Proporciona apagado directo del sistema sin mostrar la ventana/UI de Windows.
    /// Usa P/Invoke (ExitWindowsEx) con shutdown.exe como alternativa; no requiere permisos de administrador.
    /// </summary>
    internal static class ShutdownHelper
    {
        // ── P/Invoke: user32.dll ──────────────────────────────
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int ExitWindowsEx(int uFlags, int dwReason);

        // ── P/Invoke: kernel32.dll ────────────────────────────
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool LookupPrivilegeValue(
            string? lpSystemName, string lpName, out long lpLuid);

        [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool AdjustTokenPrivileges(
            IntPtr htok, bool disall, ref TokPriv1Luid st, int len,
            IntPtr prev, IntPtr relen);

        [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
        private static extern bool OpenProcessToken(
            IntPtr h, int acc, out IntPtr phtok);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private const int EWX_SHUTDOWN = 0x00000008;
        private const int TOKEN_ADJUST_PRIVILEGES = 0x00000020;
        private const int SE_PRIVILEGE_ENABLED = 0x00000002;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct TokPriv1Luid
        {
            public int count;
            public long luid;
            public int attr;
        }

        // ── Función pública principal ─────────────────────────
        /// <summary>
        /// Apaga el equipo de inmediato con ExitWindowsEx (sin UAC); si falla,
        /// recurre a shutdown.exe.
        /// </summary>
        public static void Shutdown()
        {
            // El usuario interactivo ya posee SeShutdownPrivilege (solo hay que activarlo),
            // por lo que no hace falta elevar ni usar PowerShell.
            if (!TryExitWindowsEx())
                TryShutdownExe();
        }

        private static void TryShutdownExe()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    Arguments = "/s /t 0",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                });
            }
            catch
            {
            }
        }

        // ── Apagado directo (sin UAC) ─────────────────────────
        private static bool TryExitWindowsEx()
        {
            var tok = IntPtr.Zero;
            try
            {
                if (!OpenProcessToken(
                        Process.GetCurrentProcess().Handle,
                        TOKEN_ADJUST_PRIVILEGES, out tok))
                {
                    return ExitWindowsEx(EWX_SHUTDOWN, 0) != 0;
                }

                var lk = new TokPriv1Luid();
                lk.count = 1;
                lk.luid = 0;
                lk.attr = SE_PRIVILEGE_ENABLED;

                if (!LookupPrivilegeValue(null, "SeShutdownPrivilege", out lk.luid))
                {
                    CloseHandle(tok);
                    return false;
                }

                var ok = AdjustTokenPrivileges(
                    tok, false, ref lk, Marshal.SizeOf(lk),
                    IntPtr.Zero, IntPtr.Zero);
                CloseHandle(tok);

                if (!ok) return false;
                return ExitWindowsEx(EWX_SHUTDOWN, 0) != 0;
            }
            catch
            {
                if (tok != IntPtr.Zero) CloseHandle(tok);
                return false;
            }
        }
    }
}
