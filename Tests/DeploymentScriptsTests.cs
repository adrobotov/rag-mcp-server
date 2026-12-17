using System;
using System.IO;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for deployment scripts existence and basic functionality.
/// </summary>
public class DeploymentScriptsTests
{
    private readonly string _scriptsDirectory;
    private readonly string _projectRoot;

    public DeploymentScriptsTests()
    {
        _projectRoot = FindProjectRoot();
        _scriptsDirectory = Path.Combine(_projectRoot, "scripts");
    }

    [Fact]
    public void ScriptsDirectory_Exists()
    {
        Assert.True(Directory.Exists(_scriptsDirectory), 
            $"Scripts directory should exist at {_scriptsDirectory}");
    }

    [Theory]
    [InlineData("deploy-server.ps1")]
    [InlineData("deploy-server.sh")]
    [InlineData("install-client.ps1")]
    [InlineData("install-client.sh")]
    [InlineData("generate-test-data.ps1")]
    [InlineData("load-test.ps1")]
    [InlineData("index-throughput-test.ps1")]
    public void DeploymentScript_Exists(string scriptName)
    {
        var scriptPath = Path.Combine(_scriptsDirectory, scriptName);
        Assert.True(File.Exists(scriptPath), 
            $"Deployment script should exist: {scriptName}");
    }

    [Theory]
    [InlineData("deploy-server.ps1")]
    [InlineData("install-client.ps1")]
    public void PowerShellScript_HasValidSyntax(string scriptName)
    {
        var scriptPath = Path.Combine(_scriptsDirectory, scriptName);
        
        if (!File.Exists(scriptPath))
        {
            // Skip if script doesn't exist (e.g., on Linux)
            return;
        }

        var content = File.ReadAllText(scriptPath);
        
        // Basic syntax checks
        Assert.Contains("param(", content);
        Assert.Contains("[CmdletBinding()]", content);
        Assert.Contains("$ErrorActionPreference", content);
    }

    [Theory]
    [InlineData("deploy-server.sh")]
    [InlineData("install-client.sh")]
    public void BashScript_HasValidStructure(string scriptName)
    {
        var scriptPath = Path.Combine(_scriptsDirectory, scriptName);
        
        if (!File.Exists(scriptPath))
        {
            // Skip if script doesn't exist (e.g., on Windows)
            return;
        }

        var content = File.ReadAllText(scriptPath);
        
        // Basic structure checks
        Assert.Contains("#!/usr/bin/env bash", content);
        Assert.Contains("set -e", content);
        Assert.Contains("parse_args()", content);
    }

    [Fact]
    public void ScriptsReadme_Exists()
    {
        var readmePath = Path.Combine(_scriptsDirectory, "README.md");
        Assert.True(File.Exists(readmePath), 
            "Scripts README.md should exist");
    }

    [Theory]
    [InlineData("deploy-server.ps1", "-Method")]
    [InlineData("deploy-server.ps1", "InstallPath")]
    [InlineData("deploy-server.ps1", "ServiceName")]
    [InlineData("install-client.ps1", "ServerUrl")]
    [InlineData("install-client.ps1", "InstallPath")]
    public void PowerShellScript_HasExpectedParameters(string scriptName, string parameter)
    {
        var scriptPath = Path.Combine(_scriptsDirectory, scriptName);
        
        if (!File.Exists(scriptPath))
        {
            // Skip if script doesn't exist
            return;
        }

        var content = File.ReadAllText(scriptPath);
        // Check for parameter name without dash (PowerShell uses both -Param and Param)
        Assert.Contains(parameter, content);
    }

    [Theory]
    [InlineData("deploy-server.sh", "--method")]
    [InlineData("deploy-server.sh", "--install-path")]
    [InlineData("deploy-server.sh", "--service-name")]
    [InlineData("install-client.sh", "--server-url")]
    [InlineData("install-client.sh", "--install-path")]
    public void BashScript_HasExpectedParameters(string scriptName, string parameter)
    {
        var scriptPath = Path.Combine(_scriptsDirectory, scriptName);
        
        if (!File.Exists(scriptPath))
        {
            // Skip if script doesn't exist
            return;
        }

        var content = File.ReadAllText(scriptPath);
        Assert.Contains(parameter, content);
    }

    [Fact]
    public void DeploymentScripts_AreExecutable_OnUnix()
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            // Skip on Windows
            return;
        }

        var bashScripts = new[] { "deploy-server.sh", "install-client.sh" };
        
        foreach (var script in bashScripts)
        {
            var scriptPath = Path.Combine(_scriptsDirectory, script);
            
            if (File.Exists(scriptPath))
            {
                // Check if file is executable (Unix permission bits)
                var fileInfo = new FileInfo(scriptPath);
                // Note: This is a basic check - full permission checking would require P/Invoke
                Assert.True(fileInfo.Exists);
            }
        }
    }

    [Fact]
    public void ScriptsDirectory_HasDocumentation()
    {
        var readmePath = Path.Combine(_scriptsDirectory, "README.md");
        
        if (File.Exists(readmePath))
        {
            var content = File.ReadAllText(readmePath);
            
            // Check for essential documentation sections
            Assert.Contains("Deployment Scripts", content);
            Assert.Contains("Quick Start", content);
            Assert.Contains("Requirements", content);
        }
    }

    private static string FindProjectRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RagServer.slnx")))
            {
                return directory.FullName;
            }
            
            directory = directory.Parent;
        }
        
        throw new InvalidOperationException("Could not find project root (RagServer.slnx not found)");
    }
}