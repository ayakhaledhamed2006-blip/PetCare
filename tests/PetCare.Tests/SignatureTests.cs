using System.Reflection;
using PetCare.Services;
using Xunit;

namespace PetCare.Tests;

/// <summary>
/// Basis path tests for LocalFileStorage.SignatureMatches (Phase 3, section 3.6).
/// One test for each independent path, P01 to P24.
/// </summary>
public class SignatureTests
{
    // The function is private, so the test calls it by name.
    private static bool SignatureMatches(string ext, byte[] header)
    {
        var method = typeof(LocalFileStorage).GetMethod("SignatureMatches", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);
        return (bool)method!.Invoke(null, new object[] { ext, header })!;
    }

    // The correct first 12 bytes of each file type.
    private static byte[] ValidHeader(string ext) => ext switch
    {
        ".jpg" => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 },
        ".png" => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 },
        ".gif" => new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0, 0, 0, 0, 0, 0 },
        ".pdf" => new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0, 0, 0, 0 },
        ".webp" => new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 },
        _ => new byte[12]
    };

    // wrongByte is the position (from 1) of the byte to change. 0 means no byte is changed.
    [Theory]
    [InlineData("P01", ".jpg", 1, false)]
    [InlineData("P02", ".jpg", 2, false)]
    [InlineData("P03", ".jpg", 0, true)]
    [InlineData("P04", ".png", 1, false)]
    [InlineData("P05", ".png", 2, false)]
    [InlineData("P06", ".png", 3, false)]
    [InlineData("P07", ".png", 0, true)]
    [InlineData("P08", ".gif", 1, false)]
    [InlineData("P09", ".gif", 2, false)]
    [InlineData("P10", ".gif", 3, false)]
    [InlineData("P11", ".gif", 0, true)]
    [InlineData("P12", ".pdf", 1, false)]
    [InlineData("P13", ".pdf", 2, false)]
    [InlineData("P14", ".pdf", 3, false)]
    [InlineData("P15", ".pdf", 0, true)]
    [InlineData("P16", ".webp", 1, false)]
    [InlineData("P17", ".webp", 2, false)]
    [InlineData("P18", ".webp", 3, false)]
    [InlineData("P19", ".webp", 4, false)]
    [InlineData("P20", ".webp", 9, false)]
    [InlineData("P21", ".webp", 10, false)]
    [InlineData("P22", ".webp", 11, false)]
    [InlineData("P23", ".webp", 0, true)]
    [InlineData("P24", ".exe", 0, false)]
    public void SignatureMatches_BasisPath(string path, string ext, int wrongByte, bool expected)
    {
        var header = ValidHeader(ext);
        if (wrongByte > 0) header[wrongByte - 1] ^= 0xFF;

        var actual = SignatureMatches(ext, header);

        Assert.True(expected == actual, $"{path}: expected {expected}, actual {actual}");
    }
}
