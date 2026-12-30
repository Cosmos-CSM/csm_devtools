using System.Reflection;

using CSM_DevTools.Common.Builders;
using CSM_DevTools.Common.Utils.Abstractions;

namespace CSM_DevTools.Common.Utils;

/// <inheritdoc cref="IPluginUtils"/>
public class PluginUtils
    : IPluginUtils {


    /// <inheritdoc/>
    public Type[] GetTypes(string path, Func<Type, bool>? filterPredicate = null) {
        // We usee a temporal hosted plugin load context.
        PluginLoader asmLoadCtx = new(path);
        try {
            Assembly asm = asmLoadCtx.LoadFromAssemblyPath(path);
            IEnumerable<Type> types = asm.GetTypes();
            if (filterPredicate != null) {
                types = types.Where(filterPredicate);
            }

            return [.. types];
        } finally {
            asmLoadCtx.Unload();
        }
    }
}
