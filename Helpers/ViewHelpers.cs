using System.Net;
using System.Text;
using Microsoft.AspNetCore.Html;

namespace PetCare.Helpers;

public record EmptyStateModel(string Icon, string Title, string Text, string? Url = null, string? ActionText = null);

/// <summary>Turns the simple article format (## headings, "- " bullets, blank-line paragraphs) into safe HTML.
/// Everything is HTML-encoded first, so administrators cannot inject scripts.</summary>
public static class ArticleRenderer
{
    public static IHtmlContent ToHtml(string content)
    {
        var sb = new StringBuilder();
        var blocks = content.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in blocks)
        {
            var block = raw.Trim();
            if (block.StartsWith("## "))
            {
                sb.Append("<h3>").Append(WebUtility.HtmlEncode(block[3..].Trim())).Append("</h3>");
            }
            else if (block.Split('\n').All(l => l.TrimStart().StartsWith("- ")))
            {
                sb.Append("<ul>");
                foreach (var line in block.Split('\n'))
                    sb.Append("<li>").Append(WebUtility.HtmlEncode(line.TrimStart()[2..].Trim())).Append("</li>");
                sb.Append("</ul>");
            }
            else
            {
                sb.Append("<p>").Append(WebUtility.HtmlEncode(block).Replace("\n", "<br />")).Append("</p>");
            }
        }
        return new HtmlString(sb.ToString());
    }
}
