using System.Xml.Linq;
using Noxy.NET.Test.MediaPlayer.Fixtures;

namespace Noxy.NET.Test.IdleGame;

// The app's file is called IdleGame, not its root namespace: component scripts are found by the root namespace, which the assembly must then say.
public class ProjectFileTest
{
    [Fact]
    public void TheApp_DeclaresItsRootNamespace()
    {
        XDocument project = XDocument.Load(Path.Combine(StyleFileFixture.RepositoryRoot(), "Noxy.NET.IdleGame", "Noxy.NET.IdleGame.WindowsApp", "Noxy.NET.IdleGame.WindowsApp.csproj"));

        Assert.Contains(project.Descendants("AssemblyAttribute"), attribute => (string?)attribute.Element("_Parameter1") == "RootNamespace" && (string?)attribute.Element("_Parameter2") == "$(RootNamespace)");
    }
}
