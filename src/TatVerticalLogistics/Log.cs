using BepInEx.Logging;

namespace TatVerticalLogistics
{
    internal static class Log
    {
        private static ManualLogSource source;
        public static bool Verbose;

        public static void Init(ManualLogSource logger) => source = logger;
        public static void Info(object message) => source?.LogInfo(message);
        public static void Message(object message) => source?.LogMessage(message);
        public static void Debug(object message)
        {
            if (Verbose) source?.LogDebug(message);
        }
        public static void Warning(object message) => source?.LogWarning(message);
        public static void Error(object message) => source?.LogError(message);
    }
}
