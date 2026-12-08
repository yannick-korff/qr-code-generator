# QR Code Generator

With the QR Code Generator, you create QR codes for links, texts, WiFi networks, contacts, emails, phone numbers, SMS and places. Everything happens in your browser, nothing you enter leaves your computer.

**Open it here:** https://yannick-korff.github.io/qr-code-generator/

## What you can create

Table 1 shows what a phone does when it scans your code.

*Table 1: Kinds of content*

| Kind | You enter | The phone that scans the code |
|---|---|---|
| text | any text | shows the text |
| link | a web address like `example.com`, `https://` is added for you | opens the address in the browser |
| wifi | network name, password, security | joins the network, without typing the password |
| contact | name, phone, organization, email, address, website, with `more fields` up to 31 fields | offers to save the contact |
| email | address, subject, text | opens a new email in the mail app |
| phone | phone number | offers to call the number |
| sms | phone number, text | opens a new message in the messaging app |
| location | latitude and longitude | opens the place in the maps app |

## How to use it

1. Choose the kind of content with the buttons at the top. `link` is chosen when the page opens.
2. Fill in the fields. The code appears on the right as soon as you pause typing.
3. Adjust the settings if needed, for example the colors, a logo or the print width.
4. Save the code with `save svg` or `save png`, copy it with `copy png`, send it with `share` or print it with `print`. With `copy link`, you get a link to your inputs.

Below the code, you see its size and the error correction it uses. Before you print many copies, scan the code once with your phone.

## Contact

At first, the contact shows the 11 most used fields. With `more fields`, you get all 31, sorted like in the contacts app of a phone: name, phone, work, email, work and home address, website, birthday and note.

If you hide the extra fields again, their values stay in the code. The button then shows how many, for example `more fields (2 filled)`. A link with extra fields opens with all fields.

At the end, "Additional vCard lines" takes everything without a field, one vCard line each, for example `X-SOCIALPROFILE;TYPE=linkedin:https://www.linkedin.com/in/…`. The lines are written into the code as they are.

## Settings

Table 2 lists the settings. Your browser remembers them and your logo for your next visit, but never the content. With `reset settings`, you get the defaults back.

*Table 2: Settings*

| Setting | Meaning |
|---|---|
| Error correction | How much of the code may be dirty or covered: L about 7 %, M 15 %, Q 25 %, H 30 %. A higher level makes the code larger. |
| Raise the error correction | Uses a higher level if the code keeps its size. It is switched on by default. |
| Quiet zone | The empty border around the code. Keep at least 4, otherwise some phones cannot read the code. |
| Color, Background | The colors of the code. You choose them with the colored field or type a code next to it, for example `#000` for black. You get a warning if the contrast is too low or the code is lighter than its background. |
| Transparent background | Leaves the background out, for example for colored flyers. The background color then only shows how the code will look. |
| Logo | An image in the middle of the code, for example the logo of your company (see "Logo in the middle"). |
| Logo size | The width of the logo, from 10 to 35 % of the code. |
| Logo border | A light border of 1 or 2 modules around the shape of the logo, or none. 1 module by default. |
| PNG width | The size of the PNG in pixels. |
| Print width | The printed size in millimeters, including the quiet zone. The saved files and the page printed with `print` have this size. |

## Logo in the middle

You choose a PNG, JPG, SVG or WebP image of up to 512 KB as logo. It covers the middle of the code, and phones restore the covered part through the error correction. Therefore, the code always uses the error correction H while a logo is set.

The logo lies on top of the code. Where the logo is transparent, the code shows through, so a round logo fits without empty corners. The logo border leaves the modules around the shape of the logo light, so a round logo gets a round border and a square logo a square one. The border is made of whole modules, so its edge is stepped. The parts that a scanner needs to find the code, like the three squares in the corners, are never cleared.

The cleared modules are restored by the error correction as well. If the logo and its border would hide more of the code than the largest logo alone, the border gets narrower or is left out, and a note below the code says so. This happens with a logo of 30 or 35 % and with small codes.

After every change, the page reads the code back, as a scanner app does, and shows the result below the code: "The code was read back with the logo." or a warning. Your browser remembers the logo, until you remove it with `remove logo`. A copied link does not contain the logo, so it shows the code without it.

## Saving, copying and sharing

- **SVG or PNG:** For printing, the SVG is the better choice, because it stays sharp at every size. The PNG fits for websites, documents and chats.
- **File names:** A saved file is named after its content, for example `wifi-Home.svg` or `contact-Erika-Mustermann.png`, so you can tell several codes apart.
- **copy png:** Puts the code into the clipboard, so you can paste it directly into a document or a chat.
- **share:** Opens the share menu of your phone or computer with the PNG, for example to send the code in a chat.
- **copy link:** Copies a link with all your inputs. Whoever opens it sees the same code and can change it.
- **print:** Opens the print dialog of your browser. Only the code and its size are printed, in the print width from the settings.

For a WiFi network, the copied link also contains the password, and the page warns you about this. Only send such a link to people who may know the password.

## Your data

Your inputs never leave your computer. A copied link holds them after the `#`, and this part of a link is not sent to any server. Your browser only remembers the settings and your logo, never the content, so no password and no contact data is stored.

## Typical problems

- **Your phone offers no black in the color field:** Some phones only show a few colors there. Type the color into the field next to it, for example `#000` for black or `#fff` for white, or use `reset settings`.
- **The phone does not read the code:** Check for a color warning below the settings. A dark code on a light background works best. If the printed code is small, choose a larger print width, and keep the quiet zone at 4 or more.
- **"The content is too long":** Choose a lower error correction or shorten the content. For a link, a shorter address helps.
- **The phone shows a web address as text:** Choose the kind `link` instead of `text`. Below the field, you see the address that phones will open.
- **The printed PNG looks blurred:** Below the code, you get a warning if the PNG has less than 300 dpi. Choose a larger PNG width or use the SVG.
- **The WiFi code does not connect:** Check the network name and the password, both are case-sensitive. For a hidden network, tick "Hidden network".
- **`share` does not work:** Some browsers have no share menu, for example Firefox on a computer. Use `copy png` or `save png` instead.
- **`copy png` fails:** Your browser does not support images in the clipboard, for example Firefox before version 127. Use `save png` instead.
- **A copied link shows other settings:** The link brings its own settings, so everybody sees the same code. Your own settings are kept and come back on your next visit, unless you change a setting while the link is open.
- **The printed code has another size:** Set the scale to 100 % in the print dialog. A print width that is larger than the paper is reduced to the width of the page.
- **The address appears on the printout:** Your browser prints the address of the page at the top. For a WiFi code from a copied link, it can contain the password. Switch off "Headers and footers" in the print dialog.
- **"A scanner could not read the code with this logo":** Choose a smaller logo size, keep the quiet zone at 4 or more and use a dark code on a light background.
- **A copied link shows no logo:** A link cannot hold an image. Send the saved file instead, or the logo together with the link.
- **The settings are not remembered:** In a private window, or if your browser deletes site data, nothing can be remembered.

## Limits

- **Length:** A code holds about 2900 characters of normal text with error correction L and about 1250 with H. Umlauts and emojis count twice or more. A contact with all fields filled needs about 700 to 900 characters.
- **Phonetic name:** The standard of the contact has no field for it. iPhones and many Android phones read it, others ignore it.
- **Logo:** The page reads the code back like a common scanner app. Some phones are less tolerant, so scan a code with a logo with your phone before you print many copies.
- **No calendar entries:** Events are read differently by different phones, so there is no input for them.
- **Network names like `CAFE1234`:** Some phones take a network name that only consists of the digits 0 to 9 and the letters A to F as a number. If such a code does not work, test it with the phones of your guests.
- **Contrast:** The warning is a rule of thumb. Whether a code with your colors can be read depends on the phone.

## Keyboard and screen readers

All functions work with the keyboard alone. Screen readers announce the selected kind of content, the size of the code and every action, for example "Saved wifi-Home.svg.".

## Development

How the app is built, tested and published is described in [DEVELOPMENT.md](DEVELOPMENT.md).

## License

The QR Code Generator is published under the MIT License (see [LICENSE](LICENSE)).
