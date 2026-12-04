#tool nuget:?package=NuGet.CommandLine&version=6.12.1
#addin nuget:?package=Cake.FileHelpers&version=6.1.3

//////////////////////////////////////////////////////////////////////
// ARGUMENTS
//////////////////////////////////////////////////////////////////////

var solutionName   = "./QueryAnalyzer.sln";
var target = Argument("target", "Default");
var artifactFolder = "./Artifacts/";
Information("Output folder is: " + artifactFolder);

var desktopClientApp = "Editor";
var desktopClientSetup = desktopClientApp + ".Setup";
var desktopClient  = "SQLCEQueryAnalyzer";

var innoSetup = "../Dependencies/InnoSetup/ISCC.exe";


//////////////////////////////////////////////////////////////////////
// PREPARATION
//////////////////////////////////////////////////////////////////////

// Define directories.
var buildDir = Directory(artifactFolder);

//////////////////////////////////////////////////////////////////////
// TASKS
//////////////////////////////////////////////////////////////////////

Task("Clean")
    .Does(() =>
{
    CleanDirectory(buildDir);
    CleanDirectories("./Artifacts/**");
    CleanDirectories("./Binaries/**");
    CleanDirectories("./**/obj/**");
    CleanDirectories("./**/bin/**");
});

Task("Restore-NuGet-Packages")
    .IsDependentOn("Clean")
    .Does(() => 
{
    NuGetRestore(solutionName);
    // DotNetRestore(solutionName);
});

Task("Build-Release")
    .IsDependentOn("Restore-NuGet-Packages")
    .Does(() => 
{
    var projects = new[]
    {
        "./SqlCeDatabase/SqlCeDatabase.csproj",
        "./SqlCeDatabase31/SqlCeDatabase31.csproj",
        "./SqlCeDatabase35/SqlCeDatabase35.csproj",
        "./SqlCeDatabase40/SqlCeDatabase40.csproj",
        "./Editor/Editor.csproj"
    };
    var solutionDirectory = MakeAbsolute(Directory("./")).FullPath + "\\";

    foreach (var platform in new[] { "x64", "x86" })
    {
        foreach (var project in projects)
        {
            MSBuild(project, settings =>
                settings.SetConfiguration("Release")
                        .SetPlatformTarget(platform)
                        .WithProperty("SolutionDir", solutionDirectory)
                        .WithProperty("DeployOnBuild", "true")
                        .WithTarget("Build")
                        .SetMaxCpuCount(0));
        }
    }

    CopyFiles(
        GetFiles("../Dependencies/SQLCEv3.5-x64/**/*.dll"), 
        "./Binaries/Release/x64/SqlCe35");

    CopyFiles(
        GetFiles("../Dependencies/SQLCEv3.5-x86/**/*.dll"),
        "./Binaries/Release/x86/SqlCe35");
});

Task("CleanUp-Release")
    .IsDependentOn("Build-Release")
    .Does(() => 
{
    var folders = new[] { "./Binaries/Release/x64", "./Binaries/Release/x86" };
    foreach (var folder in folders)
    {
        DeleteFiles(folder + "/sqlceca*.dll");
        DeleteFiles(folder + "/sqlceco*.dll");
        DeleteFiles(folder + "/sqlceer*.dll");
        DeleteFiles(folder + "/sqlceme*.dll");
        DeleteFiles(folder + "/sqlceqp*.dll");
        DeleteFiles(folder + "/sqlcese*.dll");
        DeleteFiles(folder + "/sqlceole*.dll");
        DeleteFiles(folder + "/**/*.pdb");
        DeleteFiles(folder + "/**/*.xml");
        DeleteDirectory(folder + "/amd64", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/x86", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/de", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/es", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/fr", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/hu", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/it", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/ro", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/ru", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/sv", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/pt-BR", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/cs-CZ", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/ja-JP", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/nl-BE", new DeleteDirectorySettings { Recursive = true, Force = true });
        DeleteDirectory(folder + "/zh-Hans", new DeleteDirectorySettings { Recursive = true, Force = true });
    }
});

Task("Compress-Artifacts")
    .IsDependentOn("CleanUp-Release")
    .Does(() =>
{
     var platforms = new[] { "x64", "x86" };
    foreach (var platform in platforms)
    {   
        var outputFile = artifactFolder + desktopClient + "-Binaries-" + platform + ".zip";
        Zip($"./Binaries/Release/{platform}", outputFile);
    }
});

Task("Setup-Client-Package")
    .IsDependentOn("Build-Release")
    .Does(() => 
{    
     var platforms = new[] { "x64", "x86" };
    foreach (var platform in platforms)
    {
        var setupFile = "./Setup" + "-" + platform + ".iss";
        var outputFile = artifactFolder + "SQLCEQueryAnalyzer-Setup" + "-" + platform + ".exe";
        var exitCodeWithArgument = StartProcess(innoSetup, setupFile);
        Information("Exit code: {0}", exitCodeWithArgument);
        MoveFile("./Artifacts/SQLCEQueryAnalyzer-Setup" + "-" + platform + ".exe", outputFile);
    }
});

Task("MSIX-Client-Package")
    .IsDependentOn("CleanUp-Release")
    .Does(() =>
{
    var platforms = new[] { "x64", "x86" };
    var manifestPath = "./PackageProject/Package.appxmanifest";
    var originalManifest = System.IO.File.ReadAllBytes(manifestPath);
    var manifest = System.Text.Encoding.UTF8.GetString(originalManifest);
    var architecture = "ProcessorArchitecture=\"x64\"";

    if (!manifest.Contains(architecture))
    {
        throw new Exception("Could not find the package architecture in " + manifestPath);
    }

    try
    {
        foreach (var platform in platforms)
        {
            CleanDirectory("./PackageProject/AppPackages");
            var platformManifest = manifest.Replace(architecture, "ProcessorArchitecture=\"" + platform + "\"");
            System.IO.File.WriteAllBytes(manifestPath, System.Text.Encoding.UTF8.GetBytes(platformManifest));

            MSBuild("./PackageProject/PackageProject.wapproj", settings =>
                settings.SetConfiguration("Release")
                        .WithProperty("Platform", platform)
                        .WithProperty("SolutionDir", MakeAbsolute(Directory("./")).FullPath + "\\")
                        .WithProperty("TargetPlatformVersion", "10.0.26100.0")
                        .WithProperty("TargetPlatformMinVersion", "10.0.17763.0")
                        .WithProperty("UapAppxPackageBuildMode", "SideloadOnly")
                        .WithProperty("AppxPackageSigningEnabled", "false")
                        .WithProperty("AppxBundle", "Never")
                        .WithProperty("GenerateAppxPackageOnBuild", "true")
                        .SetMaxCpuCount(0));

            FilePath msixPackage = null;
            var packageCount = 0;
            foreach (var package in GetFiles("./PackageProject/AppPackages/**/*.msix"))
            {
                msixPackage = package;
                packageCount++;
            }

            if (packageCount != 1)
            {
                throw new Exception("Expected exactly one MSIX package for " + platform + ", found " + packageCount);
            }

            var artifact = artifactFolder + desktopClient + "-MSIX-" + platform + ".msix";
            CopyFile(msixPackage, artifact);

            var arguments = new ProcessArgumentBuilder()
                .Append("-NoProfile")
                .Append("-NonInteractive")
                .Append("-File")
                .AppendQuoted(MakeAbsolute(File("./Sign-MsixPackages.ps1")).FullPath)
                .Append("-ManifestPath")
                .AppendQuoted(MakeAbsolute(File(manifestPath)).FullPath)
                .Append("-PackagePath")
                .AppendQuoted(MakeAbsolute(File(artifact)).FullPath);
            var exitCode = StartProcess("powershell.exe", new ProcessSettings
            {
                Arguments = arguments,
                EnvironmentVariables = new Dictionary<string, string>
                {
                    { "PSModulePath", System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "Modules") }
                }
            });
            if (exitCode != 0)
            {
                throw new Exception("MSIX signing failed for " + platform + " with exit code " + exitCode);
            }
        }
    }
    finally
    {
        System.IO.File.WriteAllBytes(manifestPath, originalManifest);
    }
});

//////////////////////////////////////////////////////////////////////
// TASK TARGETS
//////////////////////////////////////////////////////////////////////

Task("Default")
    .IsDependentOn("Setup-Client-Package")
    .IsDependentOn("MSIX-Client-Package")
    .IsDependentOn("Compress-Artifacts");

//////////////////////////////////////////////////////////////////////
// EXECUTION
//////////////////////////////////////////////////////////////////////

RunTarget(target);
