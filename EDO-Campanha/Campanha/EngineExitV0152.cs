using System.Diagnostics;

// Observação de saída, sem matar ou fechar processos.
internal static class EngineExitV0152 {
    internal static void Record(string edo,Process process,string mode,long elapsed,string trace) {
        try {
            if(!process.HasExited)return;
            int code=process.ExitCode;
            string step=trace.Split('\n').Select(x=>x.Trim()).LastOrDefault(x=>x.StartsWith("step=",StringComparison.Ordinal))??"step=ausente";
            File.AppendAllText(Path.Combine(edo,"campanha-processos.log"),
                $"{DateTime.Now:O} | {mode} | PID={process.Id} | exit={code} (0x{unchecked((uint)code):X8}) | ms={elapsed} | {step} | whitelist={DuelPreferences.EditorConfirmed(trace)}{Environment.NewLine}");
        }catch { /* diagnóstico nunca deve interromper a sessão */ }
    }
}
