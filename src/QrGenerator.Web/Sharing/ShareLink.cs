using System.Diagnostics;

namespace QrGenerator.Web.Sharing;

/// <summary>
/// A link that holds all inputs, for example …/#wifi?ssid=Home&amp;security=Wpa&amp;ecc=M.
/// Whoever opens it sees the same code.
/// </summary>
/// <remarks>
/// Everything after the # stays in the browser and never reaches a server. So the "?" can be used
/// inside it, and GitHub Pages serves the page for every such link.
/// Only the inputs of the selected kind of content are written into the link.
/// </remarks>
public static class ShareLink
{
    private static readonly Dictionary<string, ContentType> TypesById = new()
    {
        ["text"] = ContentType.Text,
        ["link"] = ContentType.Link,
        ["wifi"] = ContentType.Wifi,
        ["contact"] = ContentType.Contact,
        ["email"] = ContentType.Email,
        ["phone"] = ContentType.Phone,
        ["sms"] = ContentType.Sms,
        ["location"] = ContentType.Location,
    };

    /// <summary>
    /// The part after the #, for example "text?text=Hello&amp;ecc=M&amp;zone=4…".
    /// </summary>
    public static string CreateHash(QrContent content, QrSettings settings)
    {
        ShareValues values = content.Type switch
        {
            ContentType.Link => new ShareValues { ["address"] = content.Link.Address },
            ContentType.Wifi => WifiValues(content.Wifi),
            ContentType.Contact => ContactValues(content.Contact),
            ContentType.Email => EmailValues(content.Email),
            ContentType.Phone => new ShareValues { ["number"] = content.Phone.Number },
            ContentType.Sms => new ShareValues { ["number"] = content.Sms.Number, ["message"] = content.Sms.Message },
            ContentType.Location => new ShareValues { ["latitude"] = content.Location.Latitude, ["longitude"] = content.Location.Longitude },
            ContentType.Text => new ShareValues { ["text"] = content.Text },
            _ => throw new UnreachableException(),
        };

        SettingsValues.Write(values, settings);

        return TypeId(content.Type) + "?" + values.ToText();
    }

    /// <summary>
    /// Fills the content and the settings from a link. Returns false and changes nothing
    /// if the address holds no inputs or an unknown kind of content.
    /// </summary>
    public static bool TryLoad(string address, QrContent content, QrSettings settings)
    {
        int hashIndex = address.IndexOf('#');

        if (hashIndex < 0)
        {
            return false;
        }

        string[] parts = address[(hashIndex + 1)..].Split('?', 2);

        if (parts.Length < 2 || !TypesById.TryGetValue(parts[0], out ContentType type))
        {
            return false;
        }

        ShareValues values = ShareValues.Parse(parts[1]);
        content.Type = type;

        switch (type)
        {
            case ContentType.Link:
                content.Link.Address = values.Get("address", "");
                break;
            case ContentType.Wifi:
                LoadWifi(values, content.Wifi);
                break;
            case ContentType.Contact:
                LoadContact(values, content.Contact);
                break;
            case ContentType.Email:
                LoadEmail(values, content.Email);
                break;
            case ContentType.Phone:
                content.Phone.Number = values.Get("number", "");
                break;
            case ContentType.Sms:
                content.Sms.Number = values.Get("number", "");
                content.Sms.Message = values.Get("message", "");
                break;
            case ContentType.Location:
                content.Location.Latitude = values.Get("latitude", "");
                content.Location.Longitude = values.Get("longitude", "");
                break;
            case ContentType.Text:
                content.Text = values.Get("text", "");
                break;
            default:
                throw new UnreachableException();
        }

        SettingsValues.Read(values, settings);

        return true;
    }

    private static string TypeId(ContentType type)
    {
        return TypesById.Single(pair => pair.Value == type).Key;
    }

    /// <summary>
    /// The password is only written if it is part of the code. An open network can still have a password
    /// in its field from before, which would otherwise be shared without the warning on the page.
    /// </summary>
    private static ShareValues WifiValues(WifiNetwork wifi)
    {
        var values = new ShareValues
        {
            ["ssid"] = wifi.Name,
            ["security"] = wifi.Security.ToString(),
            ["hidden"] = ShareValues.FromBool(wifi.IsHidden),
        };

        if (wifi.HasPassword)
        {
            values["password"] = wifi.Password;
        }

        return values;
    }

    private static void LoadWifi(ShareValues values, WifiNetwork wifi)
    {
        wifi.Name = values.Get("ssid", "");
        wifi.Password = values.Get("password", "");
        wifi.Security = values.GetEnum("security", WifiSecurity.Wpa);
        wifi.IsHidden = values.GetBool("hidden", false);
    }

    private static ShareValues EmailValues(EmailMessage email)
    {
        return new ShareValues
        {
            ["address"] = email.Address,
            ["subject"] = email.Subject,
            ["body"] = email.Body,
        };
    }

    private static void LoadEmail(ShareValues values, EmailMessage email)
    {
        email.Address = values.Get("address", "");
        email.Subject = values.Get("subject", "");
        email.Body = values.Get("body", "");
    }

    private static ShareValues ContactValues(ContactCard contact)
    {
        return new ShareValues
        {
            ["firstName"] = contact.FirstName,
            ["lastName"] = contact.LastName,
            ["organization"] = contact.Organization,
            ["jobTitle"] = contact.JobTitle,
            ["phone"] = contact.Phone,
            ["email"] = contact.Email,
            ["website"] = contact.Website,
            ["street"] = contact.Street,
            ["postalCode"] = contact.PostalCode,
            ["city"] = contact.City,
            ["country"] = contact.Country,
        };
    }

    private static void LoadContact(ShareValues values, ContactCard contact)
    {
        contact.FirstName = values.Get("firstName", "");
        contact.LastName = values.Get("lastName", "");
        contact.Organization = values.Get("organization", "");
        contact.JobTitle = values.Get("jobTitle", "");
        contact.Phone = values.Get("phone", "");
        contact.Email = values.Get("email", "");
        contact.Website = values.Get("website", "");
        contact.Street = values.Get("street", "");
        contact.PostalCode = values.Get("postalCode", "");
        contact.City = values.Get("city", "");
        contact.Country = values.Get("country", "");
    }
}
