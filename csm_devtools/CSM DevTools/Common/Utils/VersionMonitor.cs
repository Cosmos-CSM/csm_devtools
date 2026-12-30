using System.Reflection;
using System.Text.Json.Serialization;

using CSharp_Extension.Common.Utils.Abstractions.Interfaces;
using CSharp_Extension.Errors;

using CSM_DevTools.Common.Utils.Abstractions;

using NuGet.Versioning;

using Spectre.Console;

namespace CSM_DevTools.Common.Utils;

public sealed record GitHubRelease(
    [property: JsonPropertyName("tag_name")] string TagName
);

/// <inheritdoc cref="IVersionMonitor"/>
public class VersionMonitor
    : IVersionMonitor {

    /// <summary>
    ///     System utilities.
    /// </summary>
    readonly ISystemUtils _systemUtils;

    /// <summary>
    ///     Creates a new instance.
    /// </summary>
    /// <param name="systemUtils">
    ///     System utilities
    /// </param>
    public VersionMonitor(
            ISystemUtils systemUtils
        ) {

        _systemUtils = systemUtils;

        // If the monitor detects there's no configured value, sets by default one.
        string? orgReleasesUrl = _systemUtils.GetVar(Constants.EnvironmentVariables.ToolReleaseUrl, out string? _);
        if (string.IsNullOrWhiteSpace(orgReleasesUrl)) {
            _systemUtils.SetVar(Constants.EnvironmentVariables.ToolReleaseUrl, "https://api.github.com/repos/Cosmos-CSM/csm_devtools/releases/latest", EnvironmentVariableTarget.User);
        }
    }

    /// <inheritdoc/>
    public async Task EnforceToolVersion(CancellationToken? cancellationToken = null) {
        Task<string> currVerTask = GetRuntimeVersion(cancellationToken);
        Task<string> releaseVerTask = GetReleaseVersion(cancellationToken);

        await Task.WhenAll([currVerTask, releaseVerTask]);

        string currVer = currVerTask.Result;
        string releaseVer = releaseVerTask.Result;

        if (NuGetVersion.Parse(releaseVer) <= NuGetVersion.Parse(currVer))
            return;

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine($"[bold yellow]Update available:[/] [red]{currVer}[/] → [chartreuse1]{releaseVer}[/]");
        AnsiConsole.MarkupLine("[dim]Run: dotnet tool update -g CSM.DevTools[/]");
    }

    /// <inheritdoc/>
    public async Task<string> GetReleaseVersion(CancellationToken? cancellationToken = null) {
        string toolReleaseEnvVarKey = Constants.EnvironmentVariables.ToolReleaseUrl;

        string orgReleasesUrl = _systemUtils.GetVar(toolReleaseEnvVarKey, out string? target)
            ?? throw new SystemError(
                    "Environment variable not found",
                    data: new Dictionary<string, object?> {
                        { nameof(toolReleaseEnvVarKey), toolReleaseEnvVarKey }
                    }
                );

        using HttpRequestMessage request = new(HttpMethod.Get, orgReleasesUrl);
        using HttpClient client = new();

        request.Headers.UserAgent.ParseAdd("CSM-DevTools");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");

        cancellationToken ??= default;
        using var response = await client.SendAsync(request, (CancellationToken)cancellationToken);

        response.EnsureSuccessStatusCode();

        GitHubRelease release = await response.Content.ReadFromJsonAsync<GitHubRelease>(cancellationToken: (CancellationToken)cancellationToken)
            ?? throw new InvalidOperationException("GitHub release information not found.");

        return release.TagName.TrimStart('v');
    }

    /// <<inheritdoc/>
    public Task<string> GetRuntimeVersion(CancellationToken? cancellationToken = null) {
        Assembly assembly = Assembly.GetEntryAssembly()
           ?? throw new InvalidOperationException("Unable to determine entry assembly.");

        string version = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
            ?? throw new InvalidOperationException("Assembly version not found.");

        // Remove optional build metadata, e.g. +commitHash.
        return Task.FromResult(version.Split('+')[0]);
    }
}
