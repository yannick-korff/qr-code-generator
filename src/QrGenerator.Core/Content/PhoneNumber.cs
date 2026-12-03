using System.Text;

namespace QrGenerator.Core;

public static class PhoneNumber
{
    /// <summary>
    /// Removes spaces, dashes, slashes and brackets, which a phone number in a link must not contain.
    /// Only digits and a leading + are kept, for example "+49 (30) 123-456" becomes "+4930123456".
    /// </summary>
    public static string Normalize(string number)
    {
        string trimmed = number.Trim();
        var digits = new StringBuilder();

        if (trimmed.StartsWith('+'))
        {
            digits.Append('+');
        }

        foreach (char character in trimmed)
        {
            if (char.IsAsciiDigit(character))
            {
                digits.Append(character);
            }
        }

        return digits.ToString();
    }
}
