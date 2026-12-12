// Copyright (c) Weihan Li. All rights reserved.
// Licensed under the Apache license version 2.0 http://www.apache.org/licenses/LICENSE-2.0

#:project ./src/WeihanLi.Core/WeihanLi.Core.csproj

using System;
using System.Collections.Generic;
using WeihanLi.Common.Helpers;

var solutionPath = "./WeihanLi.Common.slnx";
string[] srcProjects = [
    "./src/WeihanLi.Core/WeihanLi.Core.csproj",
    "./src/WeihanLi.Common/WeihanLi.Common.csproj",
    "./src/WeihanLi.Common.Logging.Serilog/WeihanLi.Common.Logging.Serilog.csproj",
    "./src/WeihanLi.Extensions.Hosting/WeihanLi.Extensions.Hosting.csproj",
];
string[] testProjects = [ "./test/WeihanLi.Common.Test/WeihanLi.Common.Test.csproj" ];

await DotNetPackageBuildProcess
    .Create(options =>
    {
        options.SolutionPath = solutionPath;
        options.SrcProjects = srcProjects;
        options.TestProjects = testProjects;

        options.WithTaskExecution("test", async cancellationToken =>
        {
            var isGitHubActions = string.Equals(
                Environment.GetEnvironmentVariable("GITHUB_ACTIONS"),
                "true",
                StringComparison.OrdinalIgnoreCase);
            var collectCoverage = isGitHubActions && string.Equals(
                Environment.GetEnvironmentVariable("COLLECT_COVERAGE"),
                "true",
                StringComparison.OrdinalIgnoreCase);

            var testArguments = new List<string>();
            if (isGitHubActions)
            {
                testArguments.Add("--report-gh");
                testArguments.Add("--report-gh-step-summary");
                testArguments.Add("on");
                testArguments.Add("--report-gh-step-summary-sections");
                testArguments.Add("all");
            }

            if (collectCoverage)
            {
                testArguments.Add("--coverage");
                testArguments.Add("--coverage-output-format");
                testArguments.Add("cobertura");
                testArguments.Add("--coverage-output");
                testArguments.Add("coverage.cobertura.xml");
            }

            foreach (var project in testProjects)
            {
                var arguments = $"run --project \"{project}\"";
                if (testArguments.Count > 0)
                {
                    arguments += " -- " + string.Join(' ', testArguments);
                }

                var exitCode = await CommandExecutor.ExecuteCommandAndOutputAsync(
                    "dotnet",
                    arguments,
                    cancellationToken: cancellationToken);
                if (exitCode != 0)
                {
                    throw new InvalidOperationException(
                        $"Test project '{project}' failed with exit code {exitCode}.");
                }
            }
        });
    })
    .ExecuteAsync(args);
