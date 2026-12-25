namespace Noxy.NET.Deploy.Steps;

// What the steps of one PC build hand on to each other: where the compiler is and what the project says it is.
public class PcBuild
{
    public const string PublishFolderName = "pc-publish";
    public const string OutputFolderName = "pc-installer";

    public string Compiler { get; set; } = string.Empty;
    public string Framework { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;

    public static string PublishFolder(DeployContext context) => Path.Combine(context.Scratch, PublishFolderName);
    public static string OutputFolder(DeployContext context) => Path.Combine(context.Scratch, OutputFolderName);
    public static string SetupFile(DeployContext context) => Path.Combine(OutputFolder(context), context.App.SetupName!);
}
