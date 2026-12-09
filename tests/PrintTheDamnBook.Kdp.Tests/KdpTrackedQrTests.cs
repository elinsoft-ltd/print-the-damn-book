using PrintTheDamnBook.Core.Kdp;
using PrintTheDamnBook.Kdp.Cover;
using SkiaSharp;
using UglyToad.PdfPig;
using ZXing;
using ZXing.Common;

namespace PrintTheDamnBook.Kdp.Tests;

/// <summary>Slice 52: both QR codes carry the go.elinsoft campaign link of the book being built, and the report names the link and the printed month.</summary>
public class KdpTrackedQrTests
{
    private const string Expected = "https://go.elinsoft.co.uk/books/paperback-freddyandthetest-en-2612?q=1";

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void The_tracked_link_makes_a_png_that_decodes_back_to_the_link()
    {
        var png = KdpQrCode.Png(Expected);

        Assert.NotEmpty(png);
        Assert.Equal(Expected, Decode(png));
    }

    [Fact]
    public void The_dino_page_address_text_is_the_elinsoft_one()
    {
        Assert.Equal("elinsoft.co.uk/dino", KdpCoverWording.DinoShortAddress);
    }

    [Fact]
    public void The_export_puts_the_build_months_link_in_both_qr_codes_and_names_it_with_the_month_in_the_report()
    {
        var folder = SyntheticBook.NewFolder();
        try
        {
            var dino = SyntheticBook.WriteDino(Path.Combine(folder, "t.dino"), 3);
            var request = new KdpExportRequest(dino, "en", Path.Combine(folder, "out"), Clock: new FixedClock(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero)));

            var result = KdpExporter.Export(request);

            var report = File.ReadAllText(result.ReportPath);
            Assert.Contains($"QR code link (back cover and last page): {Expected}", report, StringComparison.Ordinal);
            Assert.Contains("No date line is printed (the book has no credits); the © line uses the build year, 2026.", report, StringComparison.Ordinal);
            using var pdf = PdfDocument.Open(File.ReadAllBytes(result.PdfPath));
            var qr = Assert.Single(pdf.GetPage(pdf.NumberOfPages).GetImages());
            Assert.True(qr.TryGetPng(out var png));
            Assert.Equal(Expected, Decode(png));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_report_says_no_date_is_printed_when_there_is_no_month()
    {
        var interior = KdpInterior.Build(SyntheticBook.Input(3));

        var without = KdpCheckReport.Build("T", "en", interior, qrUrl: Expected, month: new DateOnly(2026, 12, 1), hasCredits: false);
        var with = KdpCheckReport.Build("T", "en", interior, qrUrl: Expected, month: new DateOnly(2026, 12, 1));

        Assert.Contains("No date line is printed (the book has no credits); the © line uses the build year, 2026.", without, StringComparison.Ordinal);
        Assert.DoesNotContain("Printed month", without, StringComparison.Ordinal);
        Assert.Contains("Printed month and © year: 2026-12", with, StringComparison.Ordinal);
        Assert.DoesNotContain("No date line is printed", with, StringComparison.Ordinal);
    }

    private static string? Decode(byte[] png)
    {
        using var bitmap = SKBitmap.Decode(png);
        using var rgba = bitmap.Copy(SKColorType.Rgba8888);
        var source = new RGBLuminanceSource(rgba.Bytes, rgba.Width, rgba.Height, RGBLuminanceSource.BitmapFormat.RGBA32);
        var reader = new BarcodeReaderGeneric { Options = new DecodingOptions { TryHarder = true, PossibleFormats = [BarcodeFormat.QR_CODE] } };
        return reader.Decode(source)?.Text;
    }
}
