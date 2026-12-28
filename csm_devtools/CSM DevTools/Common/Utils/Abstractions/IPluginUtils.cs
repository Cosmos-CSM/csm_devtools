namespace CSM_DevTools.Common.Utils.Abstractions;

/// <summary>
///     Represents a plugin utilities provider.
/// </summary>
/// <remarks>
///     Plugins are assembly files loaded at runtime to 
///     discover or determinate accepted behaviors.
/// </remarks>
public interface IPluginUtils {

    /// <summary>
    ///     Gets the types from given <paramref name="path"/> plugin.
    /// </summary>
    /// <param name="path">
    ///     Path where the DLL file is to be loaded.
    /// </param>
    /// <param name="filterPredicate">
    ///     Predicate action to filter results.
    /// </param>
    /// <returns>
    ///     Matching types from plugin.
    /// </returns>
    /// <remarks>
    ///     This function will load the plugin in a temporal context, after the types discovery is finished the resoure will be freed. 
    /// </remarks>
    Type[] GetTypes(string path, Func<Type, bool>? filterPredicate = null);
}
