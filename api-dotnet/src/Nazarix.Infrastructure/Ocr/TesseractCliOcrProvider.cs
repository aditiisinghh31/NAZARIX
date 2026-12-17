using System.Diagnostics;
using Nazarix.Application.Abstractions;

namespace Nazarix.Infrastructure.Ocr;

public sealed class TesseractCliOcrProvider : IOcrProvider
{
    private static readonly Lazy<bool> TesseractInstalled = new(CheckTesseractInstalled);

    public async Task<OcrExtractionResult> ExtractTextAsync(
        byte[] imageBytes,
        string detectedFormat,
        CancellationToken cancellationToken = default)
    {
        if (!TesseractInstalled.Value)
        {
            return new OcrExtractionResult(
                Available: false,
                ExtractedText: string.Empty,
                EngineNote: "Tesseract CLI is not installed on this host. Install tesseract (or run inside Docker) to enable automated English/Hindi OCR.");
        }

        var ext = detectedFormat.ToUpperInvariant() switch
        {
            "PNG" => ".png",
            "JPEG" => ".jpg",
            "WEBP" => ".webp",
            _ => ".img"
        };

        var tempFile = Path.Combine(Path.GetTempPath(), $"nazarix-ocr-{Guid.NewGuid():N}{ext}");
        try
        {
            await File.WriteAllBytesAsync(tempFile, imageBytes, cancellationToken);

            var (ok, text) = await RunTesseractAsync(tempFile, "eng+hin", cancellationToken);
            if (!ok)
            {
                (ok, text) = await RunTesseractAsync(tempFile, "eng", cancellationToken);
            }

            if (!ok)
            {
                return new OcrExtractionResult(
                    Available: false,
                    ExtractedText: string.Empty,
                    EngineNote: "Tesseract OCR execution failed or timed out on this image.");
            }

            return new OcrExtractionResult(
                Available: true,
                ExtractedText: text.Trim(),
                EngineNote: "Self-hosted Tesseract OCR executed locally on uploaded screenshot.");
        }
        finally
        {
            try
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
            catch
            {
                // Ignore temp cleanup errors.
            }
        }
    }

    private static async Task<(bool Ok, string Output)> RunTesseractAsync(
        string imagePath,
        string languages,
        CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "tesseract",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        process.StartInfo.ArgumentList.Add(imagePath);
        process.StartInfo.ArgumentList.Add("stdout");
        process.StartInfo.ArgumentList.Add("-l");
        process.StartInfo.ArgumentList.Add(languages);
        process.StartInfo.ArgumentList.Add("--psm");
        process.StartInfo.ArgumentList.Add("6");

        try
        {
            if (!process.Start())
                return (false, string.Empty);

            var stdoutTask = process.StandardOutput.ReadToEndAsync(timeoutCts.Token);
            var stderrTask = process.StandardError.ReadToEndAsync(timeoutCts.Token);
            await process.WaitForExitAsync(timeoutCts.Token);

            var output = await stdoutTask;
            _ = await stderrTask;
            return (process.ExitCode == 0, output);
        }
        catch
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Ignore kill errors.
            }
            return (false, string.Empty);
        }
    }

    private static bool CheckTesseractInstalled()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo
            {
                FileName = "tesseract",
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (p is null)
                return false;
            p.WaitForExit(3000);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
