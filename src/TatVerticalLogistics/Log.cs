using BepInEx.Logging;

namespace TatVerticalLogistics
{
    internal static class Log
    {
        private static ManualLogSource source;
        internal static bool Verbose;

        internal static void Init(ManualLogSource logger) => source = logger;

        internal static void Info(object message) => source?.LogInfo(message);
        internal static void Warning(object message) => source?.LogWarning(message);
        internal static void Error(object message) => source?.LogError(message);

        internal static void Debug(object message)
        {
            if (Verbose) source?.LogInfo(message);
        }
    }
}
