namespace TargetCS_Gaming.org.Services;

/// <summary>
/// Builds the batch file that swaps in a new executable after the running app has exited.
/// Paths are stored in quoted "set" variables and are rejected if they could break the script.
/// </summary>
public static class UpdateScriptBuilder
{
    public static string Build(int processId, string newExe, string currentExe, string logFile)
    {
        if (processId <= 0)
            throw new ArgumentOutOfRangeException(nameof(processId));

        ValidatePath(newExe, nameof(newExe));
        ValidatePath(currentExe, nameof(currentExe));
        ValidatePath(logFile, nameof(logFile));

        var lines = new[]
        {
            "@echo off",
            "chcp 65001 >nul",
            "setlocal",
            $"set \"TARGET_PID={processId}\"",
            $"set \"NEW_EXE={newExe}\"",
            $"set \"CURRENT_EXE={currentExe}\"",
            $"set \"LOG_FILE={logFile}\"",
            "set \"TRIES=0\"",
            "",
            ":waitexit",
            "tasklist /fi \"PID eq %TARGET_PID%\" 2>nul | find \"%TARGET_PID%\" >nul",
            "if errorlevel 1 goto replace",
            "set /a TRIES+=1",
            "if %TRIES% GEQ 60 goto waitfailed",
            "ping -n 2 127.0.0.1 >nul",
            "goto waitexit",
            "",
            ":replace",
            "set \"TRIES=0\"",
            ":copyloop",
            "copy /y \"%NEW_EXE%\" \"%CURRENT_EXE%\" >nul 2>&1",
            "if not errorlevel 1 goto launch",
            "set /a TRIES+=1",
            "if %TRIES% GEQ 20 goto copyfailed",
            "ping -n 2 127.0.0.1 >nul",
            "goto copyloop",
            "",
            ":launch",
            "echo %DATE% %TIME% update installed, starting app>>\"%LOG_FILE%\"",
            "start \"\" \"%CURRENT_EXE%\"",
            "del /f /q \"%NEW_EXE%\" >nul 2>&1",
            "exit /b 0",
            "",
            ":copyfailed",
            "echo %DATE% %TIME% could not replace the app, starting the current version>>\"%LOG_FILE%\"",
            "start \"\" \"%CURRENT_EXE%\"",
            "exit /b 1",
            "",
            ":waitfailed",
            "echo %DATE% %TIME% the old app did not close, update aborted>>\"%LOG_FILE%\"",
            "exit /b 1",
        };

        return string.Join("\r\n", lines) + "\r\n";
    }

    private static void ValidatePath(string path, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path is empty.", parameterName);

        if (path.IndexOfAny(new[] { '"', '%', '!', '\r', '\n' }) >= 0)
            throw new ArgumentException($"Path contains characters that are not allowed in an update script: {path}", parameterName);
    }
}
