using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// A contact as a vCard in version 3.0. A phone that scans the code offers to save the contact.
/// </summary>
public sealed class ContactCard
{
    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

    public string Organization { get; set; } = "";

    public string JobTitle { get; set; } = "";

    public string Phone { get; set; } = "";

    public string Email { get; set; } = "";

    public string Website { get; set; } = "";

    public string Street { get; set; } = "";

    public string PostalCode { get; set; } = "";

    public string City { get; set; } = "";

    public string Country { get; set; } = "";

    public bool IsEmpty => AllFields.All(string.IsNullOrWhiteSpace);

    private IEnumerable<string> AllFields =>
    [
        FirstName, LastName, Organization, JobTitle, Phone, Email, Website, Street, PostalCode, City, Country,
    ];

    private bool HasAddress => !string.IsNullOrWhiteSpace(Street + PostalCode + City + Country);

    /// <summary>
    /// The name that a phone shows for the contact. A vCard 3.0 always needs one,
    /// so the organization is used if no name is given.
    /// </summary>
    public string DisplayName
    {
        get
        {
            string fullName = $"{FirstName.Trim()} {LastName.Trim()}".Trim();
            return fullName.Length > 0 ? fullName : Organization.Trim();
        }
    }

    public string ToPayload()
    {
        var lines = new List<string>
        {
            "BEGIN:VCARD",
            "VERSION:3.0",
            $"N:{Escape(LastName)};{Escape(FirstName)};;;",
            $"FN:{Escape(DisplayName)}",
        };

        AddLineIfGiven(lines, "ORG", Organization);
        AddLineIfGiven(lines, "TITLE", JobTitle);
        AddLineIfGiven(lines, "TEL", Phone);
        AddLineIfGiven(lines, "EMAIL", Email);
        AddLineIfGiven(lines, "URL", Website);

        if (HasAddress)
        {
            // The parts of ADR are: post office box; extended address; street; city; region; postal code; country.
            lines.Add($"ADR:;;{Escape(Street)};{Escape(City)};;{Escape(PostalCode)};{Escape(Country)}");
        }

        lines.Add("END:VCARD");

        // vCard requires CRLF as the line break.
        return string.Join("\r\n", lines);
    }

    private static void AddLineIfGiven(List<string> lines, string name, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            lines.Add($"{name}:{Escape(value)}");
        }
    }

    private static string Escape(string value)
    {
        var escaped = new StringBuilder();

        foreach (char character in value.Trim())
        {
            switch (character)
            {
                case '\\':
                case ',':
                case ';':
                    escaped.Append('\\').Append(character);
                    break;
                case '\n':
                    escaped.Append("\\n");
                    break;
                case '\r':
                    break;
                default:
                    escaped.Append(character);
                    break;
            }
        }

        return escaped.ToString();
    }
}
