using UglyToad.PdfPig;

namespace ShamsTech.Services;

public class InverterManualService
{
    private readonly IWebHostEnvironment _environment;

    public InverterManualService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public string? GetManualText(string brand, string model)
    {
        var manualPath = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "InverterManuals",
            brand,
            $"{model}.pdf"
        );

        if (!File.Exists(manualPath))
            return null;

        using var document = PdfDocument.Open(manualPath);

        var pages = new List<string>();

        foreach (var page in document.GetPages())
        {
            pages.Add($"[Page {page.Number}]\n{page.Text}");
        }

        return string.Join("\n\n", pages);
    }


    public string? FindManualByErrorCode(string? brand, string? errorCode)
    {
        if (string.IsNullOrWhiteSpace(brand) ||
            string.IsNullOrWhiteSpace(errorCode))
            return null;

        // Supported manufacturers
        if (!brand.Trim().Equals(
            "KOSTAL", StringComparison.OrdinalIgnoreCase))
            return null;

        var folder = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "InverterManuals",
            "KOSTAL"
        );

        if (!Directory.Exists(folder))
            return null;

        foreach (var file in Directory.GetFiles(folder, "*.pdf"))
        {
            using var document = PdfDocument.Open(file);

            foreach (var page in document.GetPages())
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(
                    page.Text,
                    $@"(?<!\d){System.Text.RegularExpressions.Regex.Escape(errorCode.Trim())}(?!\d)"))
                {
                    return $"File: {Path.GetFileName(file)}\n" +
                           $"Page: {page.Number}\n\n" +
                           page.Text;
                }
            }
        }

        return null;
    }
    public string ImageStatus { get; set; } = "Uncertain";
}