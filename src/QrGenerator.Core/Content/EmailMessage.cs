using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// An email with address, subject and text. A phone that scans the code opens a new email in the mail app.
/// </summary>
public sealed class EmailMessage
{
    public string Address { get; set; } = "";

    public string Subject { get; set; } = "";

    public string Body { get; set; } = "";

    public bool IsEmpty => string.IsNullOrWhiteSpace(Address);

    /// <summary>
    /// A mailto link, for example mailto:name@example.com?subject=Hello%20there.
    /// Subject and text are escaped, because they may contain characters like &amp; or ?.
    /// </summary>
    public string ToPayload()
    {
        var payload = new StringBuilder("mailto:").Append(EscapeAddress(Address.Trim()));
        var parameters = new List<string>();

        if (!string.IsNullOrWhiteSpace(Subject))
        {
            parameters.Add("subject=" + Uri.EscapeDataString(Subject.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(Body))
        {
            parameters.Add("body=" + Uri.EscapeDataString(Body.Trim()));
        }

        if (parameters.Count > 0)
        {
            payload.Append('?').Append(string.Join("&", parameters));
        }

        return payload.ToString();
    }

    /// <summary>
    /// Characters like ?, &amp; or # in the address would end the address or start a parameter of the link,
    /// so they are escaped. The @ is kept, because it separates the name from the domain.
    /// </summary>
    private static string EscapeAddress(string address)
    {
        return Uri.EscapeDataString(address).Replace("%40", "@");
    }
}
