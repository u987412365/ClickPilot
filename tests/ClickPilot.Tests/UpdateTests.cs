using ClickPilot.Services;

namespace ClickPilot.Tests;

public sealed class UpdateTests
{
    private const string Json = """
        {"tag_name":"v0.10.0","draft":false,"prerelease":false,"body":"개선",
        "assets":[{"name":"ClickPilot.exe","state":"uploaded","size":3,
        "browser_download_url":"https://github.com/u987412365/ClickPilot/releases/download/v0.10.0/ClickPilot.exe",
        "digest":"sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"}]}
        """;

    [Fact]
    public void NumericVersionAndOfficialRedirect()
    {
        Assert.True(ReleaseClient.Parse(Json).Version > new Version(0, 9, 9));
        Assert.True(ReleaseClient.TrustedRedirect(new Uri("https://release-assets.githubusercontent.com/asset")));
        Assert.False(ReleaseClient.TrustedRedirect(new Uri("https://release-assets.githubusercontent.com.example.org/asset")));
        Assert.False(ReleaseClient.TrustedRedirect(new Uri("http://release-assets.githubusercontent.com/asset")));
    }

    [Theory]
    [InlineData("draft\":false", "draft\":true")]
    [InlineData("prerelease\":false", "prerelease\":true")]
    [InlineData("v0.10.0", "v0.10.0-beta")]
    [InlineData("u987412365", "untrusted")]
    [InlineData("ClickPilot.exe", "Other.exe")]
    [InlineData("sha256:", "sha1:")]
    public void UntrustedReleasesRejected(string from, string to) =>
        Assert.Throws<InvalidDataException>(() => ReleaseClient.Parse(Json.Replace(from, to)));

    [Theory]
    [InlineData("abc", true)]
    [InlineData("ab", false)]
    [InlineData("abd", false)]
    [InlineData("abcd", false)]
    public async Task DownloadChecksSizeAndHash(string data, bool valid)
    {
        using var input = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(data));
        using var output = new MemoryStream();
        var copy = ReleaseClient.CopyVerifiedAsync(input, output, ReleaseClient.Parse(Json), new Progress<int>(), default);
        if (valid) { await copy; Assert.Equal(input.ToArray(), output.ToArray()); }
        else await Assert.ThrowsAsync<InvalidDataException>(() => copy);
    }

    [Fact]
    public void OnlySiblingClickPilotMayBeReplaced()
    {
        var id = Guid.NewGuid();
        string helper = $"한글 폴더/ClickPilot.update-{id:N}.exe";
        Assert.True(UpdateInstaller.ValidPair(helper, "한글 폴더/ClickPilot.exe", id));
        Assert.False(UpdateInstaller.ValidPair(helper, "다른 폴더/ClickPilot.exe", id));
        Assert.False(UpdateInstaller.ValidPair(helper, "한글 폴더/Other.exe", id));
        Assert.False(UpdateInstaller.ValidPair(helper, "한글 폴더/ClickPilot.exe", Guid.NewGuid()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReplacementRequiresReadySignal(bool ready)
    {
        var dir = Directory.CreateTempSubdirectory("한글 경로 ");
        try
        {
            var target = Path.Combine(dir.FullName, "ClickPilot.exe");
            var copy = target + ".new";
            var backup = target + ".bak";
            File.WriteAllText(target, "old");
            File.WriteAllText(copy, "new");
            void Apply() => UpdateInstaller.Replace(target, copy, backup, () => ready);
            if (ready) Apply();
            else Assert.Throws<IOException>(Apply);
            Assert.Equal(ready ? "new" : "old", File.ReadAllText(target));
            Assert.False(File.Exists(backup));
            Assert.False(File.Exists(copy));
        }
        finally { dir.Delete(true); }
    }
}
