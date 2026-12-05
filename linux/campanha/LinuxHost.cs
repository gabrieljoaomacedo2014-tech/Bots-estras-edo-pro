using System.Diagnostics;

// [linux] Copiado para o build por linux/adaptar_campanha.py; não existe na main.
//
// No Wine, Process.Start de um binário Linux (o EDOPro-campanha nativo) devolve null:
// não há handle, PID, HasExited nem ExitCode. A Campanha v0.1.5+ precisa disso para
// acompanhar o editor de decks e o Quick Duel. A "ponte" resolve: a própria Campanha.exe
// é iniciada com --linux-bridge (processo Windows de verdade), inicia o motor Linux por
// /bin/sh e só termina quando o motor termina, devolvendo o mesmo código de saída.
//
// O Wine também não enxerga processos Linux em Process.GetProcessesByName; o script
// 2_ABRIR_CAMPANHA.sh grava os nomes dos processos Linux em EDOCAMP_PROCS a cada segundo.
internal static class LinuxHost {
    const string BridgeFlag = "--linux-bridge";

    static bool IsNative(string exe) => !Path.GetExtension(exe).Equals(".exe", StringComparison.OrdinalIgnoreCase);

    // Caminho Windows do Wine (C:\users\..., Z:\home\...) para caminho Linux, pela função do próprio Wine.
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr wine_get_unix_file_name(string dos);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern IntPtr GetProcessHeap();
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool HeapFree(IntPtr heap, uint flags, IntPtr mem);
    static string Unix(string path) {
        var full = Path.GetFullPath(path);
        string dir = Path.GetDirectoryName(full) ?? full, name = Path.GetFileName(full);
        var ptr = wine_get_unix_file_name(dir);
        if (ptr == IntPtr.Zero) throw new Exception("Wine não converteu o caminho: " + dir);
        try { return System.Runtime.InteropServices.Marshal.PtrToStringUTF8(ptr)!.TrimEnd('/') + "/" + name; }
        finally { HeapFree(GetProcessHeap(), 0, ptr); }
    }

    // ProcessStartInfo para iniciar o motor; binários Linux passam pela ponte.
    // Os argumentos adicionados depois em ArgumentList seguem para o motor.
    internal static ProcessStartInfo Start(string exe, string workingDirectory) {
        if (!IsNative(exe)) return new ProcessStartInfo(exe) { WorkingDirectory = workingDirectory, UseShellExecute = false };
        var self = Environment.ProcessPath ?? throw new Exception("Caminho da Campanha desconhecido.");
        var psi = new ProcessStartInfo(self) { WorkingDirectory = workingDirectory, UseShellExecute = false, CreateNoWindow = true };
        psi.ArgumentList.Add(BridgeFlag);
        psi.ArgumentList.Add(exe);
        return psi;
    }

    // Executado no início do Main. Devolve true se este processo é uma ponte (já terminou).
    internal static bool RunBridge(string[] args) {
        if (args.Length < 2 || args[0] != BridgeFlag) return false;
        int code = 1;
        try { code = Bridge(args[1], args[2..]); }
        catch (Exception e) { try { File.AppendAllText("campanha-ponte-linux.log", $"{DateTime.Now:O} {e}{Environment.NewLine}"); } catch { } }
        Environment.Exit(code);
        return true;
    }

    static int Bridge(string exe, string[] engineArgs) {
        var tag = Path.Combine(Environment.CurrentDirectory, ".campanha-ponte-" + Guid.NewGuid().ToString("N"));
        string pidFile = tag + ".pid", codeFile = tag + ".code";
        try {
            var psi = new ProcessStartInfo("/bin/sh") { WorkingDirectory = Environment.CurrentDirectory, UseShellExecute = false };
            psi.ArgumentList.Add("-c");
            psi.ArgumentList.Add("t=$1; shift; echo $$ > \"$t.pid\"; \"$@\"; echo $? > \"$t.code\"");
            psi.ArgumentList.Add("ponte");
            psi.ArgumentList.Add(Unix(tag));
            psi.ArgumentList.Add(Unix(exe));
            foreach (var a in engineArgs) psi.ArgumentList.Add(a);
            Process.Start(psi)?.Dispose(); // binário Linux: o Wine devolve null, mas o processo inicia
            var clock = Stopwatch.StartNew();
            int pid = 0;
            while (pid == 0) {
                if (clock.Elapsed > TimeSpan.FromSeconds(20)) throw new Exception("O motor Linux não iniciou: " + exe);
                Thread.Sleep(100);
                if (File.Exists(pidFile)) int.TryParse(File.ReadAllText(pidFile).Trim(), out pid);
            }
            while (true) {
                if (File.Exists(codeFile) && int.TryParse(File.ReadAllText(codeFile).Trim(), out int code)) return code;
                if (!Alive(pid)) return File.Exists(codeFile) && int.TryParse(File.ReadAllText(codeFile).Trim(), out int late) ? late : 1;
                Thread.Sleep(250);
            }
        } finally {
            try { File.Delete(pidFile); } catch { }
            try { File.Delete(codeFile); } catch { }
        }
    }

    static bool Alive(int pid) {
        try {
            var stat = @"Z:\proc\" + pid + @"\stat";
            if (!File.Exists(stat)) return false;
            var s = File.ReadAllText(stat);
            int close = s.LastIndexOf(')');
            return close < 0 || close + 2 >= s.Length || s[close + 2] != 'Z';
        } catch { return false; }
    }

    // Igual a Process.GetProcessesByName, mas também vê processos Linux (lista EDOCAMP_PROCS).
    // Para um processo Linux devolve um Process que representa a ponte ou a própria Campanha,
    // só para que "está rodando?" dê a resposta certa.
    internal static Process[] ByName(string name) {
        var found = Process.GetProcessesByName(name);
        if (found.Length > 0 || !NativeRunning(name)) return found;
        return new[] { Process.GetCurrentProcess() };
    }

    static bool NativeRunning(string name) {
        try {
            if (Environment.GetEnvironmentVariable("EDOCAMP_PROCS") is not { Length: > 0 } path) return false;
            var fi = new FileInfo(path);
            if (!fi.Exists || DateTime.UtcNow - fi.LastWriteTimeUtc > TimeSpan.FromSeconds(5)) return false;
            return File.ReadLines(path).Any(l => l.Trim().Equals(name, StringComparison.OrdinalIgnoreCase));
        } catch { return false; }
    }
}
