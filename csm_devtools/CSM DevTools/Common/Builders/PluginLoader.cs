using System.Reflection;
using System.Runtime.Loader;

namespace CSM_DevTools.Common.Builders;

public sealed class PluginLoader : AssemblyLoadContext {

    private readonly AssemblyDependencyResolver _resolver;

    public PluginLoader(string pluginPath)
        : base(isCollectible: true) {
        _resolver = new AssemblyDependencyResolver(pluginPath);
    }

    protected override Assembly? Load(AssemblyName assemblyName) {
        string? assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);

        return assemblyPath is null
            ? null
            : LoadFromAssemblyPath(assemblyPath);
    }
}