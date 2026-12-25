namespace PCOptimizer.Core.Interfaces
{
    public enum LogLevel
    {
        Info,
        Warning,
        Error
    }

    public interface IAppLogger
    {
        string LogDirectory { get; }
        void Log(LogLevel level, string category, string message);
        void Info(string category, string message);
        void Warning(string category, string message);
        void Error(string category, string message, System.Exception exception);
    }
}
