namespace QrGenerator.Core;

/// <summary>
/// One input of a contact and its place in the vCard. <see cref="All"/> holds the fields in the order of the form,
/// like in the contacts app of a phone. The form, the vCard and the share link are all built from this list.
/// </summary>
/// <param name="Id">The name of the value in a shared link. It must not change, otherwise older links lose the value.</param>
/// <param name="Group">The heading above the field when all fields are shown.</param>
/// <param name="Property">The vCard property, with its type if it has one, for example "TEL;TYPE=CELL".</param>
/// <param name="Part">The position in a property with several parts like N or ADR, counted from 0.</param>
/// <param name="IsBasic">Shown on the form without "more fields".</param>
public sealed record ContactField(
    string Id,
    string Label,
    string Group,
    string Property,
    int Part = 0,
    ContactInput Input = ContactInput.Text,
    bool IsBasic = false)
{
    private const string NameGroup = "Name";
    private const string PhoneGroup = "Phone";
    private const string WorkGroup = "Work";
    private const string EmailGroup = "Email";
    private const string WorkAddressGroup = "Work address";
    private const string HomeAddressGroup = "Home address";
    private const string WebGroup = "Web";
    private const string MoreGroup = "More";

    // The parts of N are: last name; first name; middle names; prefix; suffix.
    public static readonly ContactField Prefix = new("prefix", "Title", NameGroup, "N", Part: 3);
    public static readonly ContactField FirstName = new("firstName", "First name", NameGroup, "N", Part: 1, IsBasic: true);
    public static readonly ContactField MiddleName = new("middleName", "Middle name", NameGroup, "N", Part: 2);
    public static readonly ContactField LastName = new("lastName", "Last name", NameGroup, "N", Part: 0, IsBasic: true);
    public static readonly ContactField Suffix = new("suffix", "Suffix", NameGroup, "N", Part: 4);
    public static readonly ContactField Nickname = new("nickname", "Nickname", NameGroup, "NICKNAME");

    // vCard 3.0 has no phonetic name. These properties come from Apple, and many Android apps read them as well.
    public static readonly ContactField PhoneticFirstName = new("phoneticFirstName", "Phonetic first name", NameGroup, "X-PHONETIC-FIRST-NAME");
    public static readonly ContactField PhoneticLastName = new("phoneticLastName", "Phonetic last name", NameGroup, "X-PHONETIC-LAST-NAME");

    public static readonly ContactField Mobile = new("mobile", "Mobile", PhoneGroup, "TEL;TYPE=CELL", Input: ContactInput.Phone, IsBasic: true);
    public static readonly ContactField WorkPhone = new("workPhone", "Work phone", PhoneGroup, "TEL;TYPE=WORK", Input: ContactInput.Phone);
    public static readonly ContactField HomePhone = new("homePhone", "Home phone", PhoneGroup, "TEL;TYPE=HOME", Input: ContactInput.Phone);
    public static readonly ContactField Fax = new("fax", "Fax", PhoneGroup, "TEL;TYPE=WORK,FAX", Input: ContactInput.Phone);

    // The parts of ORG are: organization; department.
    public static readonly ContactField Organization = new("organization", "Organization", WorkGroup, "ORG", Part: 0, IsBasic: true);
    public static readonly ContactField Department = new("department", "Department", WorkGroup, "ORG", Part: 1);
    public static readonly ContactField JobTitle = new("jobTitle", "Job title", WorkGroup, "TITLE", IsBasic: true);
    public static readonly ContactField Role = new("role", "Role", WorkGroup, "ROLE");

    public static readonly ContactField WorkEmail = new("workEmail", "Work email", EmailGroup, "EMAIL;TYPE=INTERNET,WORK", Input: ContactInput.Email, IsBasic: true);
    public static readonly ContactField HomeEmail = new("homeEmail", "Private email", EmailGroup, "EMAIL;TYPE=INTERNET,HOME", Input: ContactInput.Email);

    // The parts of ADR are: post office box; extended address; street; city; region; postal code; country.
    public static readonly ContactField WorkStreet = new("workStreet", "Street", WorkAddressGroup, "ADR;TYPE=WORK", Part: 2, IsBasic: true);
    public static readonly ContactField WorkPostalCode = new("workPostalCode", "Postal code", WorkAddressGroup, "ADR;TYPE=WORK", Part: 5, IsBasic: true);
    public static readonly ContactField WorkCity = new("workCity", "City", WorkAddressGroup, "ADR;TYPE=WORK", Part: 3, IsBasic: true);
    public static readonly ContactField WorkRegion = new("workRegion", "State", WorkAddressGroup, "ADR;TYPE=WORK", Part: 4);
    public static readonly ContactField WorkCountry = new("workCountry", "Country", WorkAddressGroup, "ADR;TYPE=WORK", Part: 6, IsBasic: true);

    public static readonly ContactField HomeStreet = new("homeStreet", "Street", HomeAddressGroup, "ADR;TYPE=HOME", Part: 2);
    public static readonly ContactField HomePostalCode = new("homePostalCode", "Postal code", HomeAddressGroup, "ADR;TYPE=HOME", Part: 5);
    public static readonly ContactField HomeCity = new("homeCity", "City", HomeAddressGroup, "ADR;TYPE=HOME", Part: 3);
    public static readonly ContactField HomeRegion = new("homeRegion", "State", HomeAddressGroup, "ADR;TYPE=HOME", Part: 4);
    public static readonly ContactField HomeCountry = new("homeCountry", "Country", HomeAddressGroup, "ADR;TYPE=HOME", Part: 6);

    public static readonly ContactField Website = new("website", "Website", WebGroup, "URL", Input: ContactInput.Web, IsBasic: true);

    public static readonly ContactField Birthday = new("birthday", "Birthday", MoreGroup, "BDAY", Input: ContactInput.Date);
    public static readonly ContactField Note = new("note", "Note", MoreGroup, "NOTE", Input: ContactInput.MultiLine);

    public static readonly IReadOnlyList<ContactField> All =
    [
        Prefix, FirstName, MiddleName, LastName, Suffix, Nickname, PhoneticFirstName, PhoneticLastName,
        Mobile, WorkPhone, HomePhone, Fax,
        Organization, Department, JobTitle, Role,
        WorkEmail, HomeEmail,
        WorkStreet, WorkPostalCode, WorkCity, WorkRegion, WorkCountry,
        HomeStreet, HomePostalCode, HomeCity, HomeRegion, HomeCountry,
        Website,
        Birthday, Note,
    ];
}

/// <summary>
/// The kind of input field, so phones show the matching keyboard.
/// </summary>
public enum ContactInput
{
    Text,
    Phone,
    Email,
    Web,
    Date,
    MultiLine,
}
