// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Reflection;
using CP.BuildTools;
using Nuke.Common;
using Nuke.Common.Git;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using Serilog;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

sealed partial class Build : NukeBuild
{
    public static int Main() => Execute<Build>(x => x.Test);

    [GitRepository] GitRepository Repository { get; set; }
    [Solution(GenerateProjects = true)] Solution Solution { get; set; }
    [Parameter][Secret] string NuGetApiKey { get; set; }
    [Parameter("Configuration to build - Default is 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    // MinVer writes the package version followed by optional Git metadata.
    static string PackageVersion => typeof(Build).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? throw new InvalidOperationException("MinVer did not generate an informational version.");

    static AbsolutePath PackagesDirectory => RootDirectory / "output";

    Target Print => _ => _
        .Executes(() => Log.Information("Building {Configuration} with MinVer {Version}", Configuration, PackageVersion));

    Target Clean => _ => _
        .Before(Restore)
        .Executes(() =>
        {
            if (IsLocalBuild)
            {
                return;
            }

            PackagesDirectory.CreateOrCleanDirectory();
        });

    Target Restore => _ => _
        .DependsOn(Clean)
        .Executes(() => DotNetRestore(s => s.SetProjectFile(Solution)));

    Target Compile => _ => _
        .DependsOn(Restore, Print)
        .Executes(() => DotNetBuild(s => s
                .SetProjectFile(Solution)
                .SetConfiguration(Configuration.ToString())
                .SetNoRestore(true)));

    Target Test => _ => _
        .DependsOn(Compile)
        .Executes(() => DotNet($"test --solution \"{Solution.Path}\" --configuration {Configuration} --no-build --coverage --coverage-output-format cobertura"));

    Target Pack => _ => _
        .DependsOn(Test)
        .Produces(PackagesDirectory / "*.nupkg")
        .Executes(() => DotNetPack(settings => settings
            .SetProject(Solution.Path)
            .SetConfiguration(Configuration.ToString())
            .SetNoBuild(true)
            .SetOutputDirectory(PackagesDirectory)));

    Target Deploy => _ => _
        .DependsOn(Pack)
        .Requires(() => NuGetApiKey)
        .Executes(() =>
        {
            if (Repository.IsOnMainOrMasterBranch())
            {
                // NuGet handles matching symbol packages alongside the primary packages.
                var packages = PackagesDirectory.GlobFiles($"*.{PackageVersion}.nupkg");
                DotNetNuGetPush(settings => settings
                    .SetSource(this.PublicNuGetSource())
                    .SetSkipDuplicate(true)
                    .SetApiKey(NuGetApiKey)
                    .CombineWith(packages, (s, v) => s.SetTargetPath(v)),
                    degreeOfParallelism: 5, completeOnFailure: true);
            }
        });
}
