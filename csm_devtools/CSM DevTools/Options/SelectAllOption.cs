using System.CommandLine;

namespace CSM_DevTools.Options;


/// <summary>
///     Represents a command option to indicate to use all available options.
/// </summary>
public class SelectAllOption : Option<bool?> {
    public SelectAllOption()
        : base(
            "--select-all",
     [
                "-sA",
                "-sa",
                "-select-a",
                "s-all"
                ]
            ) {

        Description = "Indicates to seelect all available options for optional choices";
    }
}
