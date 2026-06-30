using ManyConsole;
using NLog;
using PdfOcrApp.Cli.Commands;

LogManager.LoadConfiguration("NLog.config");
var logger = LogManager.GetCurrentClassLogger();

try
{
    var commands = ConsoleCommandDispatcher.FindCommandsInSameAssemblyAs(typeof(Program));
    return ConsoleCommandDispatcher.DispatchCommand(commands, args, Console.Out);
}
catch (Exception ex)
{
    logger.Fatal(ex, "Unhandled exception");
    return 1;
}
finally
{
    LogManager.Shutdown();
}
