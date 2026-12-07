using System.Text;

namespace QrGenerator.Core;

/// <summary>
/// A contact as a vCard in version 3.0. A phone that scans the code offers to save the contact.
/// The fields are described in <see cref="ContactField"/>.
/// </summary>
public sealed class ContactCard
{
    private static readonly string[] ReservedProperties = ["BEGIN", "END", "VERSION"];

    private readonly Dictionary<ContactField, string> values = [];

    public string this[ContactField field]
    {
        get => values.GetValueOrDefault(field, "");
        set => values[field] = value;
    }

    /// <summary>
    /// vCard lines for everything without a field, for example "X-SOCIALPROFILE;TYPE=linkedin:https://…".
    /// They are written into the vCard as they are, one per line.
    /// </summary>
    public string AdditionalLines { get; set; } = "";

    public bool IsEmpty => ContactField.All.All(contactField => IsBlank(this[contactField])) && IsBlank(AdditionalLines);

    /// <summary>
    /// False if an additional line has no name and value, or would end the vCard early.
    /// </summary>
    public bool IsValid => AdditionalLineList.All(IsValidAdditionalLine);

    /// <summary>
    /// The filled fields that the form only shows with "more fields", the additional lines counted as one.
    /// </summary>
    public int FilledMoreFieldCount =>
        ContactField.All.Count(contactField => !contactField.IsBasic && !IsBlank(this[contactField])) + (IsBlank(AdditionalLines) ? 0 : 1);

    /// <summary>
    /// The name that a phone shows for the contact. A vCard 3.0 always needs one,
    /// so the organization is used if no name is given.
    /// </summary>
    public string DisplayName
    {
        get
        {
            ContactField[] nameParts =
                [ContactField.Prefix, ContactField.FirstName, ContactField.MiddleName, ContactField.LastName, ContactField.Suffix];
            string fullName = string.Join(" ", nameParts.Select(part => this[part].Trim()).Where(part => part.Length > 0));

            return fullName.Length > 0 ? fullName : this[ContactField.Organization].Trim();
        }
    }

    private IEnumerable<string> AdditionalLineList =>
        AdditionalLines.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0);

    public string ToPayload()
    {
        var lines = new List<string>
        {
            "BEGIN:VCARD",
            "VERSION:3.0",
            $"FN:{Escape(DisplayName)}",
        };

        foreach (IGrouping<string, ContactField> property in ContactField.All.GroupBy(field => field.Property))
        {
            string value = PropertyValue(property);

            // vCard 3.0 requires N, also if the contact only has an organization.
            if (value.Length > 0 || property.Key == "N")
            {
                lines.Add($"{property.Key}:{value}");
            }
        }

        lines.AddRange(AdditionalLineList);
        lines.Add("END:VCARD");

        // vCard requires CRLF as the line break.
        return string.Join("\r\n", lines);
    }

    /// <summary>
    /// The parts of a property, separated by ";", for example "Mustermann;Erika" for N.
    /// Empty parts at the end are left out, as RFC 2426 allows.
    /// </summary>
    private string PropertyValue(IEnumerable<ContactField> fields)
    {
        var parts = new string[fields.Max(field => field.Part) + 1];
        Array.Fill(parts, "");

        foreach (ContactField field in fields)
        {
            parts[field.Part] = Escape(this[field]);
        }

        int usedPartCount = Array.FindLastIndex(parts, part => part.Length > 0) + 1;
        return string.Join(";", parts.Take(usedPartCount));
    }

    private static bool IsValidAdditionalLine(string line)
    {
        int separatorIndex = line.IndexOf(':');

        if (separatorIndex <= 0)
        {
            return false;
        }

        string name = line[..separatorIndex].Split(';')[0].Trim();
        return !ReservedProperties.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsBlank(string value) => string.IsNullOrWhiteSpace(value);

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
