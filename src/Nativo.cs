// Chamadas ao Windows: DPI, topo, tela cheia.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

namespace Tokimetro
{
    static class Nativo
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public static void AtivarDpi()
        {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (Exception) { }
        }

        public static float Escala(IntPtr h)
        {
            try { uint d = GetDpiForWindow(h); return d == 0 ? 1f : d / 96f; }
            catch (Exception) { return 1f; }
        }

        [StructLayout(LayoutKind.Sequential)] struct Retangulo { public int Esq, Topo, Dir, Base; }
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Retangulo r);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder n, int max);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        public static void Topo(IntPtr h, bool ligar)
        {
            // Sem mover, sem redimensionar, sem ativar.
            try { SetWindowPos(h, new IntPtr(ligar ? -1 : -2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
            catch (Exception) { }
        }

        // A janela ativa cobre o monitor inteiro (jogo, vídeo, apresentação)?
        public static bool TelaCheia(Rectangle monitor)
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero || h == GetShellWindow()) return false;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == (uint)Process.GetCurrentProcess().Id) return false;
                StringBuilder n = new StringBuilder(64);
                GetClassName(h, n, n.Capacity);
                string c = n.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow")
                    return false;
                Retangulo r;
                if (!GetWindowRect(h, out r)) return false;
                if (r.Esq > monitor.Left || r.Topo > monitor.Top || r.Dir < monitor.Right || r.Base < monitor.Bottom)
                    return false;
                // Maximizada com barra de título não conta (barra de tarefas oculta).
                return (GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000;
            }
            catch (Exception) { return false; }
        }

        public static void Descartar(IntPtr icone)
        {
            try { DestroyIcon(icone); } catch (Exception) { }
        }
    }
}
