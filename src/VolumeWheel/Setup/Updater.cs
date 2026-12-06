using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace VolumeWheel.Setup
{
    [DataContract]
    internal sealed class GitHubRelease
    {
        [DataMember(Name = "tag_name")] public string TagName { get; set; }
        [DataMember(Name = "html_url")] public string HtmlUrl { get; set; }
        [DataMember(Name = "assets")] public List<GitHubAsset> Assets { get; set; }

        public Version Version => Updater.ParseVersion(TagName);

        public GitHubAsset FindAsset(string name) =>
            (Assets ?? new List<GitHubAsset>()).FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    [DataContract]
    internal sealed class GitHubAsset
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "browser_download_url")] public string DownloadUrl { get; set; }
    }

    /// <summary>
    /// Updates from the GitHub releases of the project. The release must contain:
    /// <c>VolumeWheel.exe</c> (stable name, also used by install.ps1) and <c>SHA256SUMS.txt</c>.
    /// </summary>
    internal static class Updater
    {
        public const string ExeAssetName = "VolumeWheel.exe";
        public const string ChecksumAssetName = "SHA256SUMS.txt";
        const string UpdateFilePrefix = "VolumeWheel-update-";

        static string LatestReleaseApiUrl =>
            "https://api.github.com/repos/" + AppInfo.RepositoryOwner + "/" + AppInfo.RepositoryName + "/releases/latest";

        public static GitHubRelease GetLatestRelease()
        {
            using (WebClient client = CreateClient())
            {
                client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                return ParseRelease(client.DownloadString(LatestReleaseApiUrl));
            }
        }

        public static GitHubRelease ParseRelease(string json)
        {
            var serializer = new DataContractJsonSerializer(typeof(GitHubRelease));
            using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return (GitHubRelease)serializer.ReadObject(stream);
        }

        /// <summary>Parses "v1.2.3" or "1.2.3". Returns null if the text is not a version.</summary>
        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            Version v;
            if (!Version.TryParse(text.Trim().TrimStart('v', 'V'), out v)) return null;
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }

        public static bool IsNewer(Version candidate, Version current) =>
            candidate != null && current != null && candidate.CompareTo(current) > 0;

        /// <summary>Downloads the release exe to the temp folder, checks it, and returns its path.</summary>
        public static string Download(GitHubRelease release)
        {
            GitHubAsset exe = release.FindAsset(ExeAssetName)
                ?? throw new InvalidOperationException(ExeAssetName + " is missing from release " + release.TagName + ".");

            string path = Path.Combine(Path.GetTempPath(), UpdateFilePrefix + release.Version.ToString(3) + ".exe");
            using (WebClient client = CreateClient())
            {
                client.DownloadFile(exe.DownloadUrl, path);

                GitHubAsset sums = release.FindAsset(ChecksumAssetName);
                if (sums != null)
                {
                    string expected = FindChecksum(client.DownloadString(sums.DownloadUrl), ExeAssetName);
                    string actual = Sha256(path);
                    if (expected != null && !string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
                    {
                        TryDelete(path);
                        throw new InvalidDataException("Checksum mismatch for " + ExeAssetName + ".");
                    }
                }
            }
            return path;
        }

        /// <summary>Finds the hash of <paramref name="fileName"/> in a "hash  name" checksum list.</summary>
        public static string FindChecksum(string checksums, string fileName)
        {
            foreach (string line in (checksums ?? "").Split('\n'))
            {
                string[] parts = line.Trim().Split(new[] { ' ', '\t', '*' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && string.Equals(parts[1], fileName, StringComparison.OrdinalIgnoreCase))
                    return parts[0];
            }
            return null;
        }

        /// <summary>Deletes downloaded updates left in the temp folder.</summary>
        public static void CleanupDownloads()
        {
            try
            {
                foreach (string file in Directory.GetFiles(Path.GetTempPath(), UpdateFilePrefix + "*.exe"))
                    TryDelete(file);
            }
            catch { }
        }

        static WebClient CreateClient()
        {
            var client = new WebClient();
            client.Headers[HttpRequestHeader.UserAgent] = AppInfo.Name + "/" + AppInfo.VersionText;
            return client;
        }

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static void TryDelete(string path)
        {
            try { File.Delete(path); } catch { }
        }
    }
}
