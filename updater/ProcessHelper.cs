using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace updater
{
    public sealed record ProcessOutput(string Text, bool IsError);

    public sealed record ProcessResult(int ExitCode, IReadOnlyList<ProcessOutput> Output);

    internal static class ProcessHelper
    {
        public static ProcessResult Run(string fileName, string arguments, bool assertSuccess = true)
        {
            var startInfo = new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            var output = new List<ProcessOutput>();
            var sync = new object();

            using var process = new Process { StartInfo = startInfo };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                    lock (sync) output.Add(new ProcessOutput(e.Data, false));
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                    lock (sync) output.Add(new ProcessOutput(e.Data, true));
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            process.WaitForExit();

            if (assertSuccess && process.ExitCode != 0)
                throw new InvalidOperationException(
                    $"'{fileName} {arguments}' exited with code {process.ExitCode}."
                );

            return new ProcessResult(process.ExitCode, output);
        }
    }
}
