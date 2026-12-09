using Noxy.NET.Shared.UI.Extensions;

namespace Noxy.NET.Test.Shared;

public class JSRuntimeExtensionsTest
{
    [Fact]
    public void BuildComponentPath_Local_IsTheFolderOfTheComponentBelowTheRootNamespace()
    {
        string path = JSRuntimeExtensions.BuildComponentPath("Noxy.NET.MediaPlayer.WindowsApp.Components.Layouts.CtrlKeyWatcher", "Noxy.NET.MediaPlayer.WindowsApp", "Noxy.NET.MediaPlayer.WindowsApp", local: true);

        Assert.Equal("./Components/Layouts/CtrlKeyWatcher.razor.js", path);
    }

    [Fact]
    public void BuildComponentPath_Library_IsUnderTheContentFolderOfTheAssembly()
    {
        string path = JSRuntimeExtensions.BuildComponentPath("Noxy.NET.Shared.UI.Components.Containers.TabSet", "Noxy.NET.Shared.UI", "Noxy.NET.Shared.UI", local: false);

        Assert.Equal("./_content/Noxy.NET.Shared.UI/Components/Containers/TabSet.razor.js", path);
    }

    // An app whose file is called something else than its namespace (NoxyPlayer.exe in the namespace Noxy.NET.MediaPlayer.WindowsApp): the path follows the root namespace, the folder of the assets follows the assembly.
    [Fact]
    public void BuildComponentPath_AssemblyNameThatIsNotTheRootNamespace_StillStripsTheRootNamespace()
    {
        string local = JSRuntimeExtensions.BuildComponentPath("Noxy.NET.MediaPlayer.WindowsApp.Components.Layouts.CtrlKeyWatcher", "NoxyPlayer", "Noxy.NET.MediaPlayer.WindowsApp", local: true);
        string library = JSRuntimeExtensions.BuildComponentPath("Noxy.NET.MediaPlayer.WindowsApp.Components.Layouts.CtrlKeyWatcher", "NoxyPlayer", "Noxy.NET.MediaPlayer.WindowsApp", local: false);

        Assert.Equal("./Components/Layouts/CtrlKeyWatcher.razor.js", local);
        Assert.Equal("./_content/NoxyPlayer/Components/Layouts/CtrlKeyWatcher.razor.js", library);
    }

    [Fact]
    public void BuildComponentPath_GenericComponent_DropsTheArityFromTheName()
    {
        string path = JSRuntimeExtensions.BuildComponentPath("Noxy.NET.Shared.UI.Components.Containers.SortableList`1", "Noxy.NET.Shared.UI", "Noxy.NET.Shared.UI", local: true);

        Assert.Equal("./Components/Containers/SortableList.razor.js", path);
    }
}
