using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace FreeDisplay
{
    // The repository's "latest" release is the Mac ZIP. Select Windows tags
    // numerically, independent of publication order and randomized build IDs.
    [DataContract]
    internal sealed class WindowsRelease
    {
        const string Prefix = "windows-v";
        const string Repository = "teezyyoxo/FreeDisplay";
        const int MaxZip = 16 * 1024 * 1024;
        static readonly Regex Versions = new Regex(
            @"\A(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})\.(0|[1-9][0-9]{0,8})(?:-preview\.([1-9][0-9]{0,8}))?\z");
        [DataMember(Name="tag_name")] internal string Tag { get; set; }
        [DataMember(Name="draft")] internal bool Draft { get; set; }
        [DataMember(Name="prerelease")] internal bool Preview { get; set; }
        [DataMember(Name="assets")] internal Asset[] Assets { get; set; }

        [DataContract]
        internal sealed class Asset
        {
            [DataMember(Name="name")] internal string Name { get; set; }
            [DataMember(Name="size")] internal long Size { get; set; }
            [DataMember(Name="state")] internal string State { get; set; }
            [DataMember(Name="digest")] internal string Digest { get; set; }
        }

        internal string VersionText { get { return Tag.Substring(Prefix.Length); } }
        internal string ZipName { get { return "FreeDisplay-Windows-" + VersionText + "-x64.zip"; } }

        internal static string NotesUrl(string version)
        {
            // Local -dev builds have no published tag. Never use the Mac "latest" URL.
            const string releases = "https://github.com/" + Repository + "/releases";
            return Versions.IsMatch(version) ? releases + "/tag/" + Prefix + version : releases;
        }

        static Version Parse(string text)
        {
            var match = Versions.Match(text);
            if (!match.Success) return null;
            var parts = match.Groups;
            return new Version(int.Parse(parts[1].Value), int.Parse(parts[2].Value), int.Parse(parts[3].Value),
                parts[4].Success ? int.Parse(parts[4].Value) : int.MaxValue);
        }

        internal static WindowsRelease Select(byte[] json, string current)
        {
            // A local test build can update to the published build of its own version.
            bool local = current.EndsWith("-dev", StringComparison.Ordinal);
            var installed = Parse(local ? current.Substring(0, current.Length - 4) : current);
            if (installed == null) throw new InvalidDataException("Unsupported installed version.");
            WindowsRelease best = null;
            var highest = installed;
            using (var stream = new MemoryStream(json))
            {
                var serializer = new DataContractJsonSerializer(typeof(WindowsRelease[]));
                var releases = (WindowsRelease[])serializer.ReadObject(stream);
                if (releases == null) throw new InvalidDataException();
                foreach (var release in releases)
                {
                    if (release == null || release.Draft || release.Tag == null ||
                        !release.Tag.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                    var version = Parse(release.VersionText);
                    if (version == null || release.Preview != (version.Revision != int.MaxValue) ||
                        (release.Preview && installed.Revision == int.MaxValue)) continue;
                    if (version > highest || (local && best == null && version == installed))
                    {
                        best = release;
                        highest = version;
                    }
                }
            }
            if (best != null)
            {
                best.RequireAsset(best.ZipName, MaxZip);
                best.RequireAsset(best.ZipName + ".sha256", 1024);
            }
            return best;
        }

        Asset RequireAsset(string name, int limit)
        {
            var candidates = (Assets ?? new Asset[0]).Where(a => a != null && a.Name == name).ToArray();
            if (candidates.Length != 1 || candidates[0].Size <= 0 || candidates[0].Size > limit ||
                candidates[0].State != "uploaded" || !Regex.IsMatch(candidates[0].Digest ?? "", @"\Asha256:[0-9a-f]{64}\z"))
                throw new InvalidDataException("Incomplete release.");
            return candidates[0];
        }

        internal static WindowsRelease Check(CancellationToken token)
        {
            var json = Get("https://api.github.com/repos/" + Repository + "/releases?per_page=100",
                4 * 1024 * 1024, token);
            return Select(json, BuildInfo.Version);
        }

        internal byte[] Download(CancellationToken token)
        {
            // Construct both URLs from the trusted repository and parsed tag.
            string url = "https://github.com/" + Repository + "/releases/download/" + Tag + "/" + ZipName;
            var sum = Get(url + ".sha256", 1024, token);
            var zip = Get(url, MaxZip, token);
            return Verify(zip, sum);
        }

        static string Digest(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        internal byte[] Verify(byte[] zip, byte[] checksum)
        {
            var package = RequireAsset(ZipName, MaxZip);
            var sidecar = RequireAsset(ZipName + ".sha256", 1024);
            string hash = Digest(zip);
            if (zip.Length != package.Size || checksum.Length != sidecar.Size ||
                package.Digest != "sha256:" + hash || sidecar.Digest != "sha256:" + Digest(checksum) ||
                Encoding.ASCII.GetString(checksum).TrimEnd('\r','\n') != hash + "  " + ZipName)
                throw new InvalidDataException("Checksum mismatch.");

            using (var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read))
            {
                // No path from the archive is ever used as a file name.
                string[] expected = { "FreeDisplay.exe", "LICENSE.txt", "README.md" };
                if (archive.Entries.Count != expected.Length ||
                    expected.Any(name => archive.Entries.Count(e => e.FullName == name) != 1))
                    throw new InvalidDataException("Unexpected archive.");
                var entry = archive.GetEntry("FreeDisplay.exe");
                if (entry.Length <= 0 || entry.Length > MaxZip) throw new InvalidDataException();
                using (var input = entry.Open()) return Read(input, (int)entry.Length, CancellationToken.None);
            }
        }

        internal static bool Allowed(Uri uri)
        {
            return uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
                (uri.Host == "api.github.com" || uri.Host == "github.com" ||
                 uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com" ||
                 uri.Host == "github-releases.githubusercontent.com");
        }

        static byte[] Get(string url, int limit, CancellationToken token)
        {
            // Framework csc.exe otherwise defaults to TLS 1.0.
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var uri = new Uri(url);
            for (int i = 0; i < 5; i++)
            {
                token.ThrowIfCancellationRequested();
                if (!Allowed(uri)) throw new InvalidDataException("Unexpected redirect.");
                var request = (HttpWebRequest)WebRequest.Create(uri);
                request.AllowAutoRedirect = false;
                request.UserAgent = "FreeDisplay-Windows/" + BuildInfo.Version;
                request.Timeout = request.ReadWriteTimeout = 15000;
                using (token.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse())
                {
                    int status = (int)response.StatusCode;
                    string target = response.Headers["Location"];
                    if (status >= 300 && status < 400 && target != null)
                    {
                        uri = new Uri(uri, target);
                        continue;
                    }
                    if (status != 200 || response.ContentLength > limit) throw new InvalidDataException();
                    using (var input = response.GetResponseStream()) return Read(input, limit, token);
                }
            }
            throw new InvalidDataException("Too many redirects.");
        }

        static byte[] Read(Stream input, int limit, CancellationToken token)
        {
            using (var output = new MemoryStream())
            {
                var buffer = new byte[8192];
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) != 0)
                {
                    token.ThrowIfCancellationRequested();
                    if (output.Length + count > limit) throw new InvalidDataException("Download too large.");
                    output.Write(buffer, 0, count);
                }
                return output.ToArray();
            }
        }
    }
}
