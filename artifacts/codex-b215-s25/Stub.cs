using System;
using System.IO;
using System.Text;

internal static class Stub
{
    private static int Main(string[] args)
    {
        int exitCode = Array.IndexOf(args, "--fail-now") >= 0 ? 23 : 0;
        var output = new StringBuilder();
        output.AppendLine("exe=" + typeof(Stub).Assembly.Location);
        output.AppendLine("cwd=" + Environment.CurrentDirectory);
        foreach (string arg in args)
            output.AppendLine("arg=" + arg);
        output.AppendLine("return=" + exitCode);
        string trace = Environment.GetEnvironmentVariable("KAMION_B215_TRACE");
        // Also report from the detached process, which can have no redirected handles.
        if (!string.IsNullOrEmpty(trace))
        {
            File.WriteAllText(trace + ".tmp", output.ToString(), new UTF8Encoding(false));
            File.Move(trace + ".tmp", trace);
        }
        Write(Console.OpenStandardOutput(), output.ToString());
        if (exitCode != 0)
            Write(Console.OpenStandardError(), "B-215: synthetic error before Boot\r\n");
        return exitCode;
    }

    private static void Write(Stream stream, string message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush();
    }
}
