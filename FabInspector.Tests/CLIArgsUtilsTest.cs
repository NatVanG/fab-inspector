using FabInspector.ClientLibrary.Utils;
using System.Diagnostics;

#pragma warning disable CS8602 
namespace FabInspector.Tests
{
    public class CLIArgsUtilsTest
    {
        [TestCase("-version")]
        [TestCase("-VERSION")]
        public async Task VersionOption_PrintsOnlyCliVersionAndExitsSuccessfully(string option)
        {
            var result = await RunCliAsync(option);
            var cliVersion = typeof(FabInspectorTools).Assembly.GetName().Version!.ToString(3);

            Assert.That(result.ExitCode, Is.Zero, result.Error);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Output, Is.EqualTo($"v{cliVersion}{Environment.NewLine}"));
        }

        [TestCase("-help")]
        [TestCase("--help")]
        [TestCase("/?")]
        [TestCase("-h")]
        [TestCase("-H")]
        [TestCase("-help", "-not-an-option")]
        [TestCase("-not-an-option", "--help")]
        [TestCase("-fabricitem", "missing.Report", "-rules", "missing.json", "-h")]
        [TestCase("-fabricworkspace", "not-a-guid", "/?")]
        [TestCase("serve", "--help")]
        public async Task HelpOption_ExitsSuccessfullyWithoutStartingInspectionOrServer(params string[] args)
        {
            var result = await RunCliAsync(args);

            Assert.That(result.ExitCode, Is.Zero, result.Error);
            Assert.That(result.Error, Is.Empty);
            Assert.That(result.Output, Does.StartWith("Fab Inspector CLI"));
            Assert.That(result.Output, Does.Contain("USAGE:"));
            Assert.That(result.Output, Does.Not.Contain("Attach debugger"));
        }

        [Test]
        public async Task HelpUsage_ShowsBothRulesOptionsForLocalAndWorkspaceModes()
        {
            var result = await RunCliAsync("-help");
            var usage = result.Output.Split("EXAMPLES:", 2, StringSplitOptions.None)[0];

            Assert.That(result.ExitCode, Is.Zero, result.Error);
            foreach (var rulesOption in new[] { "-rules", "-rulescatalog" })
            {
                Assert.That(usage, Does.Contain(
                    $"fab-inspector -fabricitem <path> {rulesOption} <path-or-url> [options]"));
                Assert.That(usage, Does.Contain(
                    $"fab-inspector -fabricworkspace <workspace-id> [-fabricitem <item-id>]{Environment.NewLine}" +
                    $"    {rulesOption} <path-or-url> -authmethod <method> [options]"));
            }
        }

        [Test]
        public async Task HelpOutput_FitsReadableLineWidthsWithoutTerminalEscapes()
        {
            var result = await RunCliAsync("-help");

            Assert.That(result.ExitCode, Is.Zero, result.Error);
            Assert.That(result.Output.Contains('\u001b'), Is.False);
            foreach (var line in result.Output.Split('\n'))
            {
                var maxWidth = line.StartsWith("  fab-inspector ", StringComparison.Ordinal) ? 110 : 100;
                Assert.That(line.TrimEnd('\r').Length, Is.LessThanOrEqualTo(maxWidth), line);
            }
        }

        private static async Task<(int ExitCode, string Output, string Error)> RunCliAsync(params string[] args)
        {
            var cliAssembly = typeof(FabInspectorTools).Assembly;
            var testAssemblyPath = typeof(CLIArgsUtilsTest).Assembly.Location;
            var startInfo = new ProcessStartInfo("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("exec");
            startInfo.ArgumentList.Add("--runtimeconfig");
            startInfo.ArgumentList.Add(Path.ChangeExtension(testAssemblyPath, ".runtimeconfig.json"));
            startInfo.ArgumentList.Add("--depsfile");
            startInfo.ArgumentList.Add(Path.ChangeExtension(testAssemblyPath, ".deps.json"));
            startInfo.ArgumentList.Add(cliAssembly.Location);
            foreach (var arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start the CLI.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                process.StandardInput.Close();
                var output = process.StandardOutput.ReadToEndAsync();
                var error = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync(timeout.Token);

                return (process.ExitCode, await output, await error);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }
            }
        }

        [Test]
        [NonParallelizable]
        public void SecretEnvironmentInputs_AllowExplicitArgumentOverride()
        {
            var oldToken = Environment.GetEnvironmentVariable("FABRIC_FEDERATED_TOKEN");
            var oldPassword = Environment.GetEnvironmentVariable("FABRIC_CERTIFICATE_PASSWORD");
            try
            {
                Environment.SetEnvironmentVariable("FABRIC_FEDERATED_TOKEN", "environment-token");
                Environment.SetEnvironmentVariable("FABRIC_CERTIFICATE_PASSWORD", "environment-password");
                var federated = ArgsUtils.ParseArgs("-fabricitem item -rules rules.json -authmethod federatedtoken -tenantid tenant -clientid client".Split(' '));
                var explicitFederated = ArgsUtils.ParseArgs("-fabricitem item -rules rules.json -authmethod federatedtoken -tenantid tenant -clientid client -federatedtoken explicit-token".Split(' '));
                var certificate = ArgsUtils.ParseArgs("-fabricitem item -rules rules.json -authmethod certificate -tenantid tenant -clientid client -certificatepath cert.pfx".Split(' '));
                var explicitCertificate = ArgsUtils.ParseArgs("-fabricitem item -rules rules.json -authmethod certificate -tenantid tenant -clientid client -certificatepath cert.pfx -certificatepassword explicit-password".Split(' '));
                Assert.That(federated.FederatedToken, Is.EqualTo("environment-token"));
                Assert.That(explicitFederated.FederatedToken, Is.EqualTo("explicit-token"));
                Assert.That(certificate.CertificatePassword, Is.EqualTo("environment-password"));
                Assert.That(explicitCertificate.CertificatePassword, Is.EqualTo("explicit-password"));
            }
            finally
            {
                Environment.SetEnvironmentVariable("FABRIC_FEDERATED_TOKEN", oldToken);
                Environment.SetEnvironmentVariable("FABRIC_CERTIFICATE_PASSWORD", oldPassword);
            }
        }

        //[Test]
        //public void TestCLIArgsUtilsSuccess()
        //{
        //    string[] args = "-pbix pbixPath -rules rulesPath -verbose true".Split(" ");
        //    var parsedArgs = ArgsUtils.ParseArgs(args);

        //    Assert.True(parsedArgs.PBIFilePath.Equals("pbixPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        //}

        //[Test]
        //public void TestCLIArgsUtilsSwappedParamsSuccess()
        //{
        //    string[] args = "-rules rulesPath -pbix pbixPath -verbose true".Split(" ");
        //    var parsedArgs = ArgsUtils.ParseArgs(args);

        //    Assert.True(parsedArgs.PBIFilePath.Equals("pbixPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        //}

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemVerbose()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemOverwriteOutputTrue()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -output outputPath -formats HTML -overwriteoutput true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.HTMLOutput && parsedArgs.OverwriteOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemOverwriteOutputFalse()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -output outputPath -formats HTML -overwriteoutput false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.HTMLOutput && !parsedArgs.OverwriteOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemOverwriteOutputFalse2()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -output outputPath -formats HTML".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.HTMLOutput && !parsedArgs.OverwriteOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemOverwriteOutputTrueCaseInvariant()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -output outputPath -formats Html -OverwriteOutput true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.HTMLOutput && parsedArgs.OverwriteOutput);
        }


        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemOptionVerboseParallel()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -verbose true -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("fabricitempath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_TagsOption()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -tags governance,performance".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.Tags, Is.EqualTo("governance,performance"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_TagsOptionMissingIsNull()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.Tags, Is.Null);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_PBIPOption()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_PBIPOption2()
        {
            string[] args = "-pbipreport pbipPath -rules rulesPath -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_VerboseOptionMissing()
        {
            string[] args = "-pbipreport pbipPath -rules rulesPath".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && !parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_VerboseOptionFalse()
        {
            string[] args = "-pbipreport pbipPath -rules rulesPath -verbose false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && !parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_VerboseOptionUnparseable()
        {
            string[] args = "-pbipreport pbipPath -rules rulesPath -verbose XYZ".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && !parsedArgs.Verbose);
        }

        //[Test]
        //public void TestCLIArgsUtilsSuccess_FavourPBIPReportOption()
        //{
        //    string[] args = "-pbix pbixPath -pbipreport pbipPath -rules rulesPath -verbose true".Split(" ");
        //    var parsedArgs = ArgsUtils.ParseArgs(args);

        //    Assert.True(parsedArgs.PBIFilePath.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase));
        //}

        [Test]
        public void TestCLIArgsUtilsRules()
        {
            string[] args = "-pbipreport path -rules rulesPath".Split(" ");
            Args? parsedArgs = null;

            parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase));
        }
        
        [Test]
        public void TestCLIArgsUtilsFormats()
        {
            string[] args = "-pbipreport path -rules rulepath -formats CONSOLE,HTML,PNG,JSON".Split(" ");
            Args? parsedArgs = null;

            parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.CONSOLEOutput && parsedArgs.HTMLOutput && parsedArgs.PNGOutput && parsedArgs.JSONOutput);
        }

        [Test]
        public void TestCLIArgsUtilsDefaults()
        {
            string[] args = "-pbipreport path -rules rulespath".Split(" ");
            Args? parsedArgs = null;

            parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.CONSOLEOutput
                && !parsedArgs.Verbose
                && !parsedArgs.Parallel
                && parsedArgs.DeleteOutputDirOnExit
                && !string.IsNullOrEmpty(parsedArgs.OutputDirPath)
                && !parsedArgs.HTMLOutput
                && !parsedArgs.JSONOutput
                && !parsedArgs.PNGOutput);
        }

        [Test]
        public void TestCLIArgsUtilsThrows()
        {
            string[] args = "-pbipreport pbipreportpath".Split(" ");
            Args? parsedArgs = null;

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsThrows1()
        {
            string[] args = "-pbip pbippath".Split(" ");
            Args? parsedArgs = null;

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsThrows2()
        {
            string[] args = "-rules rulesPath".Split(" ");
            Args? parsedArgs = null;

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsThrows3()
        {
            string[] args = "-other other".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsThrows4()
        {
            string[] args = "-rules -pbix pbixPath -other".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsThrows5()
        {
            string[] args = "-rules rulesPath -pbip pbipPath -other stuff".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
            () => parsedArgs = ArgsUtils.ParseArgs(args));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FormatsOption()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -formats CONSOLE,HTML,PNG,JSON -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.CONSOLEOutput && parsedArgs.HTMLOutput && parsedArgs.PNGOutput && parsedArgs.JSONOutput && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FormatsOptionMissing()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.CONSOLEOutput && !parsedArgs.HTMLOutput && !parsedArgs.PNGOutput && !parsedArgs.JSONOutput && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FormatsOptionUnparseable()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -formats XYZ -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.CONSOLEOutput && !parsedArgs.HTMLOutput && !parsedArgs.PNGOutput && !parsedArgs.JSONOutput && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_VerboseOption()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -verbose true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.Verbose);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_VerboseOptionFalse2()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -verbose false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Equals("pbipPath", StringComparison.OrdinalIgnoreCase) && parsedArgs.RulesFilePath.Equals("rulesPath", StringComparison.OrdinalIgnoreCase) && !parsedArgs.Verbose);
        }

        // Authentication Method Tests

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodLocalDefault()
        {
            string[] args = "-pbip pbipPath -rules rulesPath".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("local", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodLocalExplicit()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -authmethod local".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("local", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_AuthMethodDeviceCodeNowInvalid()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod devicecode -clientid test-client-id".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Invalid auth method"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodCertificate()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -clientid test-client-id -tenantid test-tenant-id -certificatepath /path/to/cert.pem".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.CertificatePath.Equals("/path/to/cert.pem", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodInteractive()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodClientSecret()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.TenantId.Equals("test-tenant-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientSecret.Equals("test-secret", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodCaseInsensitive()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod Certificate -clientid test-client-id -tenantid test-tenant-id -certificatepath /path/to/cert.pem".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_InvalidAuthMethod()
        {
            string[] args = "-pbip pbipPath -rules rulesPath -authmethod invalid".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));
            
            Assert.That(ex.Message.Contains("Invalid auth method"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_CertificateMissingClientId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -tenantid test-tenant-id -certificatepath /path/to/cert.pem".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));
            
            Assert.That(ex.Message.Contains("Client ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_InteractiveWithoutClientId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrEmpty(parsedArgs.ClientId));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_ClientSecretMissingTenantId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -clientid test-client-id -clientsecret test-secret".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));
            
            Assert.That(ex.Message.Contains("Tenant ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_ClientSecretMissingClientSecret()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));
            
            Assert.That(ex.Message.Contains("Client secret is required"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_ClientSecretMissingClientId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientsecret test-secret".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));
            
            Assert.That(ex.Message.Contains("Client ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_EnvironmentVariablesFallback()
        {
            // Set environment variables for the test
            Environment.SetEnvironmentVariable("FABRIC_TENANT_ID", "env-tenant-id");
            Environment.SetEnvironmentVariable("FABRIC_CLIENT_ID", "env-client-id");
            Environment.SetEnvironmentVariable("FABRIC_CLIENT_SECRET", "env-client-secret");

            try
            {
                string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret".Split(" ");
                var parsedArgs = ArgsUtils.ParseArgs(args);

                Assert.That(parsedArgs.TenantId.Equals("env-tenant-id", StringComparison.OrdinalIgnoreCase)
                    && parsedArgs.ClientId.Equals("env-client-id", StringComparison.OrdinalIgnoreCase)
                    && parsedArgs.ClientSecret.Equals("env-client-secret", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                // Clean up environment variables
                Environment.SetEnvironmentVariable("FABRIC_TENANT_ID", null);
                Environment.SetEnvironmentVariable("FABRIC_CLIENT_ID", null);
                Environment.SetEnvironmentVariable("FABRIC_CLIENT_SECRET", null);
            }
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ArgumentsOverrideEnvironmentVariables()
        {
            // Set environment variables for the test
            Environment.SetEnvironmentVariable("FABRIC_TENANT_ID", "env-tenant-id");
            Environment.SetEnvironmentVariable("FABRIC_CLIENT_ID", "env-client-id");
            Environment.SetEnvironmentVariable("FABRIC_CLIENT_SECRET", "env-client-secret");

            try
            {
                string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid arg-tenant-id -clientid arg-client-id -clientsecret arg-secret".Split(" ");
                var parsedArgs = ArgsUtils.ParseArgs(args);

                Assert.That(parsedArgs.TenantId.Equals("arg-tenant-id", StringComparison.OrdinalIgnoreCase)
                    && parsedArgs.ClientId.Equals("arg-client-id", StringComparison.OrdinalIgnoreCase)
                    && parsedArgs.ClientSecret.Equals("arg-secret", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                // Clean up environment variables
                Environment.SetEnvironmentVariable("FABRIC_TENANT_ID", null);
                Environment.SetEnvironmentVariable("FABRIC_CLIENT_ID", null);
                Environment.SetEnvironmentVariable("FABRIC_CLIENT_SECRET", null);
            }
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_InteractiveWithAllowedFormats_WasDeviceCode()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id -formats HTML,JSON,PNG,CONSOLE".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.HTMLOutput
                && parsedArgs.JSONOutput
                && parsedArgs.PNGOutput
                && parsedArgs.CONSOLEOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ClientSecretWithADOFormat()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret -formats ADO".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.ADOOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ClientSecretWithGitHubFormat()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret -formats GitHub".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.GITHUBOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_InteractiveWithAllowedFormats()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id -formats HTML,JSON,PNG,CONSOLE".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.HTMLOutput 
                && parsedArgs.JSONOutput 
                && parsedArgs.PNGOutput 
                && parsedArgs.CONSOLEOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricWorkspaceScoped_ManagedIdentity()
        {
            string workspaceId = Guid.NewGuid().ToString();
            string[] args = $"-fabricworkspace {workspaceId} -rules rulesPath -authmethod managedidentity".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricWorkspaceId == workspaceId 
                && parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrEmpty(parsedArgs.FabricItem));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemScoped_Interactive()
        {
            string workspaceId = Guid.NewGuid().ToString();
            string itemId = Guid.NewGuid().ToString();
            string[] args = $"-fabricworkspace {workspaceId} -fabricitem {itemId} -rules rulesPath -authmethod interactive -clientid testclientid".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricWorkspaceId == workspaceId 
                && parsedArgs.FabricItem == itemId
                && parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FabricItemScoped_ClientSecret()
        {
            string workspaceId = Guid.NewGuid().ToString();
            string itemId = Guid.NewGuid().ToString();
            string[] args = $"-fabricworkspace {workspaceId} -fabricitem {itemId} -rules rulesPath -authmethod clientsecret -clientid testclient -tenantid testtenant -clientsecret testsecret".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricWorkspaceId == workspaceId 
                && parsedArgs.FabricItem == itemId
                && parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("testclient")
                && parsedArgs.TenantId.Equals("testtenant")
                && parsedArgs.ClientSecret.Equals("testsecret"));
        }

        [Test]
        public void TestCLIArgsUtilsError_FabricWorkspace_LocalAuth()
        {
            string workspaceId = Guid.NewGuid().ToString();
            string[] args = $"-fabricworkspace {workspaceId} -rules rulesPath".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("Fabric workspace access requires authentication"));
        }

        [Test]
        public void TestCLIArgsUtilsError_FabricWorkspace_InvalidGuid()
        {
            string[] args = "-fabricworkspace not-a-guid -rules rulesPath -authmethod interactive -clientid testclientid".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("Invalid Fabric workspace ID") && ex.Message.Contains("Must be a valid GUID"));
        }

        [Test]
        public void TestCLIArgsUtilsError_FabricWorkspace_ItemNotGuid()
        {
            string workspaceId = Guid.NewGuid().ToString();
            string[] args = $"-fabricworkspace {workspaceId} -fabricitem C:\\path\\to\\folder -rules rulesPath -authmethod interactive -clientid testclientid".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("must be a valid GUID"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_LocalMode_BackwardsCompatibility()
        {
            // Ensure existing local mode behavior still works
            string[] args = "-fabricitem C:\\path\\to\\folder -rules rulesPath".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.FabricItem.Contains("C:\\path\\to\\folder") 
                && parsedArgs.AuthMethod.Equals("local")
                && string.IsNullOrEmpty(parsedArgs.FabricWorkspaceId));
        }

        // Parallel execution with remote auth is supported.

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithCertificateAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -tenantid test-tenant-id -clientid test-client-id -certificatepath /path/to/cert.pem -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithInteractiveAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithClientSecretAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithLocalAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("local", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithLocalAuthExplicit()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod local -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("local", StringComparison.OrdinalIgnoreCase) 
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_NoParallelWithCertificateAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -tenantid test-tenant-id -clientid test-client-id -certificatepath /path/to/cert.pem".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_NoParallelWithInteractiveAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_NoParallelWithClientSecretAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelFalseWithCertificateAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -tenantid test-tenant-id -clientid test-client-id -certificatepath /path/to/cert.pem -parallel false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelFalseWithInteractiveAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod interactive -clientid test-client-id -parallel false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("interactive", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelFalseWithClientSecretAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret -parallel false".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase) 
                && !parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsThrows_OneLakeRulesUrlWithLocalAuth()
        {
            string oneLakeRulesUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/rules.json";
            string[] args = $"-fabricitem fabricitempath -rules {oneLakeRulesUrl}".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("OneLake rules URL requires authentication"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_OneLakeRulesUrlWithManagedIdentityAuth()
        {
            string oneLakeRulesUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/rules.json";
            string[] args = $"-fabricitem fabricitempath -rules {oneLakeRulesUrl} -authmethod managedidentity".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.RulesFilePath.Equals(oneLakeRulesUrl, StringComparison.OrdinalIgnoreCase)
                && parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_OneLakeRulesUrlWithClientSecretAuth()
        {
            string oneLakeRulesUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/rules.json";
            string[] args = $"-fabricitem fabricitempath -rules {oneLakeRulesUrl} -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.RulesFilePath.Equals(oneLakeRulesUrl, StringComparison.OrdinalIgnoreCase)
                && parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_OneLakeOutputUrlWithLocalAuth()
        {
            string oneLakeOutputUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/output";
            string[] args = $"-fabricitem fabricitempath -rules rulesPath -output {oneLakeOutputUrl}".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("OneLake output URL requires authentication"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_OneLakeOutputUrlWithManagedIdentityAuth()
        {
            string oneLakeOutputUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/output";
            string[] args = $"-fabricitem fabricitempath -rules rulesPath -output {oneLakeOutputUrl} -authmethod managedidentity".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.OutputDirPath.Equals(oneLakeOutputUrl, StringComparison.OrdinalIgnoreCase)
                && parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_OneLakeOutputUrlWithClientSecretAuth()
        {
            string oneLakeOutputUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/output";
            string[] args = $"-fabricitem fabricitempath -rules rulesPath -output {oneLakeOutputUrl} -authmethod clientsecret -tenantid test-tenant-id -clientid test-client-id -clientsecret test-secret".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.OutputDirPath.Equals(oneLakeOutputUrl, StringComparison.OrdinalIgnoreCase)
                && parsedArgs.AuthMethod.Equals("clientsecret", StringComparison.OrdinalIgnoreCase));
        }

        // Certificate auth tests

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodCertificateWithPassword()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -clientid test-client-id -tenantid test-tenant-id -certificatepath /path/to/cert.p12 -certificatepassword secret123".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.CertificatePath.Equals("/path/to/cert.p12", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.CertificatePassword.Equals("secret123", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_CertificateMissingTenantId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -clientid test-client-id -certificatepath /path/to/cert.pem".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Tenant ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_CertificateMissingPath()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -clientid test-client-id -tenantid test-tenant-id".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Certificate path is required"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_CertificateWithADOFormat()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod certificate -tenantid test-tenant-id -clientid test-client-id -certificatepath /path/to/cert.pem -formats ADO".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("certificate", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ADOOutput);
        }

        // Federated token auth tests

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodFederatedToken()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -clientid test-client-id -tenantid test-tenant-id -federatedtoken mytoken123".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("federatedtoken", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.TenantId.Equals("test-tenant-id", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.FederatedToken.Equals("mytoken123", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_FederatedTokenMissingClientId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -tenantid test-tenant-id -federatedtoken mytoken123".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Client ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_FederatedTokenMissingTenantId()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -clientid test-client-id -federatedtoken mytoken123".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Tenant ID is required"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_FederatedTokenMissingToken()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -clientid test-client-id -tenantid test-tenant-id".Split(" ");
            Args? parsedArgs = null;

            ArgumentException ex = Assert.Throws<ArgumentException>(
                () => parsedArgs = ArgsUtils.ParseArgs(args));

            Assert.That(ex.Message.Contains("Federated token is required"));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_FederatedTokenWithGitHubFormat()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -tenantid test-tenant-id -clientid test-client-id -federatedtoken mytoken -formats GitHub".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("federatedtoken", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.GITHUBOutput);
        }

        // Managed identity auth tests

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodManagedIdentitySystemAssigned()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod managedidentity".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrEmpty(parsedArgs.ClientId));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_AuthMethodManagedIdentityUserAssigned()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod managedidentity -clientid test-client-id".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ClientId.Equals("test-client-id", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithManagedIdentityAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod managedidentity -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ParallelWithFederatedTokenAuth()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod federatedtoken -tenantid test-tenant-id -clientid test-client-id -federatedtoken mytoken -parallel true".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("federatedtoken", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.Parallel);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_ManagedIdentityWithADOFormat()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -authmethod managedidentity -formats ADO".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.AuthMethod.Equals("managedidentity", StringComparison.OrdinalIgnoreCase)
                && parsedArgs.ADOOutput);
        }

        [Test]
        public void TestCLIArgsUtilsSuccess_RulesCatalogOption()
        {
            string[] args = "-fabricitem fabricitempath -rulescatalog catalogPath.json".Split(" ");
            var parsedArgs = ArgsUtils.ParseArgs(args);

            Assert.That(parsedArgs.RulesCatalogPath.Equals("catalogPath.json", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrEmpty(parsedArgs.RulesFilePath));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_RulesAndRulesCatalogTogether()
        {
            string[] args = "-fabricitem fabricitempath -rules rulesPath -rulescatalog catalogPath.json".Split(" ");

            var ex = Assert.Throws<ArgumentNullException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("Exactly one of -rules or -rulescatalog must be defined"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_NoRulesOrRulesCatalog()
        {
            string[] args = "-fabricitem fabricitempath".Split(" ");

            var ex = Assert.Throws<ArgumentNullException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("Exactly one of -rules or -rulescatalog must be defined"));
        }

        [Test]
        public void TestCLIArgsUtilsThrows_OneLakeRulesCatalogWithLocalAuth()
        {
            string oneLakeCatalogUrl = "https://onelake.dfs.fabric.microsoft.com/MyWorkspace/MyLakehouse.Lakehouse/Files/rules-catalog.json";
            string[] args = $"-fabricitem fabricitempath -rulescatalog {oneLakeCatalogUrl}".Split(" ");

            var ex = Assert.Throws<ArgumentException>(() => ArgsUtils.ParseArgs(args));
            Assert.That(ex.Message.Contains("OneLake rules catalog URL requires authentication"));
        }

    }
}

#pragma warning restore CS8602