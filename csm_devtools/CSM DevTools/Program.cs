
using System.CommandLine;
using System.IO.Abstractions;

using CSharp_Extension.Common.Utils;
using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors.Abstractions.Interfaces;

using CSM_DevTools.Commands;
using CSM_DevTools.Common.Utils;
using CSM_DevTools.Common.Utils.Abstractions;

using Microsoft.Extensions.DependencyInjection;

internal class Program {
    private async static Task<int> Main(string[] args) {

        // Dependency injection setup.
        ServiceCollection services = new();

        //Infra
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton<IVersionMonitor, VersionMonitor>();

        //Utils
        services.AddSingleton<ISystemUtils, SystemUtils>();
        services.AddSingleton<IPluginUtils, PluginUtils>();
        services.AddSingleton<IConsoleUtils, ConsoleUtils>();
        services.AddSingleton<IWorkspaceUtils, WorkspaceUtils>();
        services.AddSingleton<IDotnetCommandUtils, DotnetCommandUtils>();
        services.AddSingleton<IFileTemplatesUtils, FileTemplatesUtils>();

        //Commands
        services.AddTransient<DatabaseCommand>();
        services.AddTransient<SyncDatabaseCommand>();
        services.AddTransient<MigrateDatabaseCommand>();

        using ServiceProvider serviceProvider = services.BuildServiceProvider();

        IVersionMonitor? versionMonitor = serviceProvider.GetService<IVersionMonitor>();
        IConsoleUtils consoleUtils = serviceProvider.GetRequiredService<IConsoleUtils>();
        try {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (versionMonitor != null)
                await versionMonitor.EnforceToolVersion();


            RootCommand rootCommand = new("CSM CommandLine tools for processing automatization") {
                Subcommands = {
                    serviceProvider.GetRequiredService<DatabaseCommand>(),
                },
            };

            return rootCommand
                .Parse(args)
                .Invoke(
                    new InvocationConfiguration {
                        EnableDefaultExceptionHandler = false,
                    }
                );
        } catch (Exception x) when (x is IError error) {
            consoleUtils.Error(error);
            return -1;
        } catch (Exception x) when (x.InnerException is IError error) {
            consoleUtils.Error(error);
            return -1;
        } catch (Exception x) {
            consoleUtils.Error(x.Message);
            return -1;
        }
    }
}