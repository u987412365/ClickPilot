using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ClickPilot.Services;

internal sealed record ReleaseInfo(Version Version, string Notes, Uri Download, long Size, string Hash);

internal static class ReleaseClient
{
    private const string Repository = "u987412365/ClickPilot";
    private const string Latest = "https://api.github.com/repos/" + Repository + "/releases/latest";
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = 2_000_000
    };
    public static Version Current { get; } = typeof(ReleaseClient).Assembly.GetName().Version!;

    static ReleaseClient() => Client.DefaultRequestHeaders.UserAgent.ParseAdd($"ClickPilot/{Current.ToString(3)}");

    internal static ReleaseInfo Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        string tag = root.GetProperty("tag_name").GetString() ?? "";
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
            !Regex.IsMatch(tag, @"\Av(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)\z") ||
            !Version.TryParse(tag[1..], out var version))
            throw new InvalidDataException("정식 릴리스 버전을 확인할 수 없습니다.");
        var assets = root.GetProperty("assets");
        string expected = $"https://github.com/{Repository}/releases/download/{tag}/ClickPilot.exe";
        if (assets.GetArrayLength() != 1 || assets[0].GetProperty("name").GetString() != "ClickPilot.exe" ||
            assets[0].GetProperty("state").GetString() != "uploaded" ||
            assets[0].GetProperty("browser_download_url").GetString() != expected)
            throw new InvalidDataException("공식 실행 파일의 출처를 확인할 수 없습니다.");
        string digest = assets[0].GetProperty("digest").GetString() ?? "";
        long size = assets[0].GetProperty("size").GetInt64();
        if (size is <= 0 or > 536870912 || !Regex.IsMatch(digest, @"\Asha256:[0-9a-fA-F]{64}\z"))
            throw new InvalidDataException("파일 크기 또는 SHA-256 정보가 올바르지 않습니다.");
        return new(version, root.GetProperty("body").GetString() ?? "", new Uri(expected), size, digest[7..]);
    }

    public static async Task<ReleaseInfo> LatestAsync(CancellationToken token)
    {
        using var response = await Client.GetAsync(Latest, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
    }

    internal static bool TrustedRedirect(Uri? uri) => uri is { IsAbsoluteUri: true, Scheme: "https", IsDefaultPort: true } &&
        uri.UserInfo.Length == 0 && uri.Host == "release-assets.githubusercontent.com";

    public static async Task DownloadAsync(ReleaseInfo release, string path, IProgress<int> progress, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromMinutes(10));
        token = deadline.Token;
        using var first = await Client.GetAsync(release.Download, HttpCompletionOption.ResponseHeadersRead, token);
        var redirect = first.Headers.Location;
        if (first.StatusCode != HttpStatusCode.OK &&
            ((int)first.StatusCode is < 300 or >= 400 || !TrustedRedirect(redirect)))
            throw new InvalidDataException("다운로드 주소를 검증하지 못했습니다.");
        using var redirected = first.StatusCode == HttpStatusCode.OK ? null :
            await Client.GetAsync(redirect, HttpCompletionOption.ResponseHeadersRead, token);
        var response = redirected ?? first;
        if (response.StatusCode != HttpStatusCode.OK) throw new IOException("다운로드 실패");
        await using var input = await response.Content.ReadAsStreamAsync(token);
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        await CopyVerifiedAsync(input, output, release, progress, token);
        output.Flush(true);
    }

    internal static async Task CopyVerifiedAsync(Stream input, Stream output, ReleaseInfo release,
        IProgress<int> progress, CancellationToken token)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long total = 0;
        int last = -1;
        int count;
        while ((count = await input.ReadAsync(buffer, token)) > 0)
        {
            total += count;
            if (total > release.Size) throw new InvalidDataException("파일 크기가 일치하지 않습니다.");
            hash.AppendData(buffer, 0, count);
            await output.WriteAsync(buffer.AsMemory(0, count), token);
            int percent = (int)(total * 100 / release.Size);
            if (last != percent) progress.Report(last = percent);
        }
        if (total != release.Size || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(release.Hash)))
            throw new InvalidDataException("다운로드 무결성 검증에 실패했습니다.");
    }
}
