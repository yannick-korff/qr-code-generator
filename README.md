# QR Code Generator

With the QR Code Generator, you create QR codes for links, texts, WiFi networks, contacts, emails, phone numbers, SMS and places. Everything happens in your browser, nothing you enter leaves your computer.

**Open it here:** https://yannick-korff.github.io/qr-code-generator/

## What you can create

Table 1 shows what a phone does when it scans your code.

*Table 1: Kinds of content*

| Kind | You enter | The phone that scans the code |
|---|---|---|
| link | a web address like `example.com`, `https://` is added for you | opens the address in the browser |
| text | any text | shows the text |
| wifi | network name, password, security | joins the network, without typing the password |
| contact | name, organization, phone, email, website, address | offers to save the contact |
| email | address, subject, text | opens a new email in the mail app |
| phone | phone number | offers to call the number |
| sms | phone number, text | opens a new message in the messaging app |
| location | latitude and longitude | opens the place in the maps app |

## How to use it

1. Choose the kind of content with the buttons at the top. `link` is chosen when the page opens.
2. Fill in the fields. The code appears on the right as soon as you pause typing.
3. Adjust the settings if needed, for example the colors or the print width.
4. Save the code with `save svg` or `save png`, copy it with `copy png`, share it with `share` or print it with `print`.

Below the code, you see its size and the error correction it uses. Before you print many copies, scan the code once with your phone.

## Settings

Table 2 lists the settings. Your browser remembers them for your next visit, but never the content. With `reset settings`, you get the defaults back.

*Table 2: Settings*

| Setting | Meaning |
|---|---|
| Error correction | How much of the code may be dirty or covered: L about 7 %, M 15 %, Q 25 %, H 30 %. A higher level makes the code larger. |
| Raise the error correction | Uses a higher level if the code keeps its size. It is switched on by default. |
| Quiet zone | The empty border around the code. Keep at least 4, otherwise some phones cannot read the code. |
| Color, Background | The colors of the code. You get a warning if the contrast is too low or the code is lighter than its background. |
| Transparent background | Leaves the background out, for example for colored flyers. The background color then only shows how the code will look. |
| PNG width | The size of the PNG in pixels. |
| Print width | The printed size in millimeters, including the quiet zone. The saved files and the page printed with `print` have this size. |

## Saving, copying and sharing

- **SVG or PNG:** For printing, the SVG is the better choice, because it stays sharp at every size. The PNG fits for websites, documents and chats.
- **File names:** A saved file is named after its content, for example `wifi-Home.svg` or `contact-Erika-Mustermann.png`, so you can tell several codes apart.
- **copy png:** Puts the code into the clipboard, so you can paste it directly into a document or a chat.
- **share:** Copies a link with all your inputs. Whoever opens it sees the same code.
- **print:** Opens the print dialog of your browser. Only the code and its size are printed, in the print width from the settings.

For a WiFi network, the shared link also contains the password, and the page warns you about this. Only send such a link to people who may know the password.

## Your data

Your inputs never leave your computer. A shared link holds them after the `#`, and this part of a link is not sent to any server. Your browser only remembers the settings, never the content, so no password and no contact data is stored.

## Typical problems

- **The phone does not read the code:** Check for a color warning below the settings. A dark code on a light background works best. If the printed code is small, choose a larger print width, and keep the quiet zone at 4 or more.
- **"The content is too long":** Choose a lower error correction or shorten the content. For a link, a shorter address helps.
- **The phone shows a web address as text:** Choose the kind `link` instead of `text`. Below the field, you see the address that phones will open.
- **The printed PNG looks blurred:** Below the code, you get a warning if the PNG has less than 300 dpi. Choose a larger PNG width or use the SVG.
- **The WiFi code does not connect:** Check the network name and the password, both are case-sensitive. For a hidden network, tick "Hidden network".
- **`copy png` fails:** Your browser does not support images in the clipboard, for example Firefox before version 127. Use `save png` instead.
- **A shared link shows other settings:** The link brings its own settings, so everybody sees the same code. Your own settings are kept and come back on your next visit, unless you change a setting while the link is open.
- **The printed code has another size:** Set the scale to 100 % in the print dialog. A print width that is larger than the paper is reduced to the width of the page.
- **The address appears on the printout:** Your browser prints the address of the page at the top. For a WiFi code from a shared link, it can contain the password. Switch off "Headers and footers" in the print dialog.
- **The settings are not remembered:** In a private window, or if your browser deletes site data, nothing can be remembered.

## Limits

- **Length:** A code holds about 2900 characters of normal text with error correction L and about 1250 with H. Umlauts and emojis count twice or more.
- **No logo in the middle:** A logo covers a part of the code. It is not offered, because the code could then fail with some phones without you noticing.
- **No calendar entries:** Events are read differently by different phones, so there is no input for them.
- **Network names like `CAFE1234`:** Some phones take a network name that only consists of the digits 0 to 9 and the letters A to F as a number. If such a code does not work, test it with the phones of your guests.
- **Contrast:** The warning is a rule of thumb. Whether a code with your colors can be read depends on the phone.

## Keyboard and screen readers

All functions work with the keyboard alone. Screen readers announce the selected kind of content, the size of the code and every action, for example "Saved wifi-Home.svg.".

## Development

How the app is built, tested and published is described in [DEVELOPMENT.md](DEVELOPMENT.md).

## License

The QR Code Generator is published under the MIT License (see [LICENSE](LICENSE)).
