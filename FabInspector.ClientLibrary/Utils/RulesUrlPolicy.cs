using System.Configuration;
using System.Globalization;
using Ric.Core.Exceptions;

namespace FabInspector.ClientLibrary.Utils
{
    internal sealed class RulesUrlPolicy
    {
        private const string KeyPrefix = "RulesUrlPolicy.";
        private const string ModeKey = KeyPrefix + "Mode";
        private const string AllowedPrefixKey = KeyPrefix + "AllowedPrefix.";
        private static readonly Lazy<RulesUrlPolicy> DefaultPolicy = new(
            () => Load(Path.Combine(AppContext.BaseDirectory, "App.config")));
        private readonly Uri[] _allowedPrefixes;

        internal static RulesUrlPolicy Default => DefaultPolicy.Value;

        internal RulesUrlPolicy(IEnumerable<string> allowedPrefixes)
        {
            _allowedPrefixes = allowedPrefixes.Select(value =>
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                    || uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host)
                    || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query)
                    || !string.IsNullOrEmpty(uri.Fragment)
                    || !uri.AbsolutePath.EndsWith("/", StringComparison.Ordinal)
                    || HasAmbiguousPath(uri))
                {
                    throw new InspectionException(
                        "Rules URL policy prefixes must be absolute HTTPS directory URLs ending in '/', without credentials, queries, fragments, or ambiguous path encodings.");
                }

                return uri;
            }).ToArray();
        }

        internal static RulesUrlPolicy Load(string configPath)
        {
            try
            {
                try
                {
                    File.GetAttributes(configPath);
                }
                catch (FileNotFoundException)
                {
                    return new RulesUrlPolicy([]);
                }
                catch (DirectoryNotFoundException)
                {
                    return new RulesUrlPolicy([]);
                }

                var configuration = ConfigurationManager.OpenMappedExeConfiguration(
                    new ExeConfigurationFileMap { ExeConfigFilename = configPath },
                    ConfigurationUserLevel.None);
                var settings = configuration.AppSettings.Settings;
                var keys = settings.AllKeys.Where(key => key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase)).ToArray();
                if (keys.Length == 0)
                    return new RulesUrlPolicy([]);

                if (!string.Equals(settings[ModeKey]?.Value, "Allowlist", StringComparison.OrdinalIgnoreCase))
                    throw new InspectionException("Rules URL policy requires RulesUrlPolicy.Mode=Allowlist.");

                var prefixes = new List<string>();
                foreach (var key in keys)
                {
                    if (key.Equals(ModeKey, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!key.StartsWith(AllowedPrefixKey, StringComparison.OrdinalIgnoreCase)
                        || !int.TryParse(key.AsSpan(AllowedPrefixKey.Length), NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    {
                        throw new InspectionException("Unknown rules URL policy setting. Use RulesUrlPolicy.Mode and RulesUrlPolicy.AllowedPrefix.N, where N is a non-negative integer.");
                    }

                    prefixes.Add(settings[key].Value);
                }

                return new RulesUrlPolicy(prefixes);
            }
            catch (Exception ex) when (ex is ConfigurationErrorsException or IOException or UnauthorizedAccessException)
            {
                throw new InspectionException($"Could not load rules URL policy from '{configPath}'. Check the XML configuration and file permissions.", ex);
            }
        }

        internal void Validate(Uri uri)
        {
            if (uri.Scheme == Uri.UriSchemeHttps && !HasAmbiguousPath(uri)
                && _allowedPrefixes.Any(prefix =>
                    prefix.IdnHost.Equals(uri.IdnHost, StringComparison.OrdinalIgnoreCase)
                    && prefix.Port == uri.Port
                    && uri.AbsolutePath.StartsWith(prefix.AbsolutePath, StringComparison.Ordinal)))
            {
                return;
            }

            throw new InspectionException(
                $"Rules URL '{PublicRulesFileDownloader.DisplayPath(uri.AbsoluteUri)}' is not allowed. Configure RulesUrlPolicy.Mode=Allowlist and RulesUrlPolicy.AllowedPrefix.N in App.config beside the application.");
        }

        private static bool HasAmbiguousPath(Uri uri)
        {
            // Reject separators and repeated decoding whose interpretation can differ at the origin.
            return uri.OriginalString.Contains('\\')
                || uri.AbsolutePath.Contains("%2f", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.Contains("%5c", StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.Contains("%25", StringComparison.OrdinalIgnoreCase);
        }
    }
}
