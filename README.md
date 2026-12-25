# Tim’s Royal Solitaire

Tim’s Royal Solitaire is 100% free and open source. Play eight games on Mac, Windows and iPad.

[Website](https://mayest.github.io/Solitaire/) · [All 14 card designs](https://mayest.github.io/Solitaire/#decks) · [Mac](https://mayest.github.io/Solitaire/mac.html) · [iPad](https://mayest.github.io/Solitaire/ipad.html) · [Windows](https://mayest.github.io/Solitaire/windows.html) · [Support](https://mayest.github.io/Solitaire/support.html) · [Privacy Policy](https://mayest.github.io/Solitaire/privacy.html)

## Download Tim’s Royal Solitaire 1.0.0

- **[Download for Mac (.dmg)](https://github.com/mayest/Solitaire/releases/download/v1.0.0/Solitaire-1.0.0-macOS-Universal.dmg)** — macOS 14 or later, Apple silicon or Intel
- **[Get it free on the App Store for iPad](https://apps.apple.com/app/tims-royal-solitaire/id6851447066)** — iPadOS 17 or later
- **[Get it free from the Microsoft Store](https://apps.microsoft.com/detail/9PGCWJF2PRRX)** — Windows 10 or 11, x64
- **[Download the Windows installer from GitHub (.exe)](https://github.com/mayest/Solitaire/releases/download/windows-v1.0.0-build20/Tims-Royal-Solitaire-1.0.0-Windows-x64-Setup.exe)** — unsigned, so Windows may show an unknown-publisher warning

For direct GitHub downloads, see installation instructions, signing notices and checksums for [Mac](https://github.com/mayest/Solitaire/releases/tag/v1.0.0) and [Windows](https://github.com/mayest/Solitaire/releases/tag/windows-v1.0.0-build20).

## Bug Reports and Contributions

Tim’s Royal Solitaire is provided as a free, open-source application under the MIT License. You are welcome to download, modify, fork and redistribute it in accordance with that license.

Bug reports are welcome through [GitHub Issues](https://github.com/mayest/Solitaire/issues). Please include your operating system, application version, the game you were playing and steps to reproduce the problem. If applicable, include the deal number.

This project is independently maintained and does not currently accept pull requests.

## Playing Tim’s Royal Solitaire

Choose a numbered deal, ask for a hint or follow a guided lesson. Each game saves its own board, undo history, clock and results locally. You can switch among 14 face and back designs during play. Rules, strategies and tutorials work offline.

![Game Library on Mac showing all eight layouts](Windows/Reference/Library.png)

## Source layout

The Mac and iPad apps share Swift game rules and SwiftUI views. The Windows app uses C# and WPF.

| Folder | Contents |
| --- | --- |
| [macOS](macOS/) | SwiftUI app, Swift game rules, tests, and [build instructions](macOS/README.md) |
| [iPad](iPad/) | SwiftUI app for iPadOS 17 or later, [touch controls and build instructions](iPad/README.md) |
| [Windows](Windows/) | Native WPF app, tests, installer and [build instructions](Windows/README.md) |
| [Shared](Shared/) | Card artwork, tutorials, Help topics, shuffle conventions and reference deals |

## Website

The [overview](docs/index.html), [Mac guide](docs/mac.html), [iPad guide](docs/ipad.html), [Windows guide](docs/windows.html), [support page](docs/support.html) and [privacy policy](docs/privacy.html) are static HTML. Open `docs/index.html` locally to preview. No site build is needed.

GitHub Pages publishes `/docs` from `main` with HTTPS enabled. Check the live pages after updates. The gallery shows five cards per design rendered with the Mac app’s SwiftUI `Face` view.

In builds from this branch, open the **About** window on Mac or Windows for the website, support and privacy links. On iPad, open **Solitaire Help → Online** or **About Solitaire**. These links require an internet connection. The game guides and tutorials still work offline.

### Store release checklist

- Before submission, check support contact details and retention practices and verify the privacy answers against the shipping builds.
- When the Mac App Store listing is live, update the Mac download links in this README and [the Mac guide](docs/mac.html) to the verified listing.
- For each launch, update the homepage and support instructions. Keep signing warnings specific to direct downloads and verify the published links while signed out.

## Build and test

Clone the whole repository. Each platform needs files in `Shared` and the root license. Start each block at the repository root.

### macOS 14 or later

Use Xcode with Swift 5.9 or later, the macOS SDK, Python 3 and the macOS Help indexing tool `hiutil`. The Apple apps have no external package dependencies. Adjust `DEVELOPER_DIR` for a different Xcode installation. The script generates the icon and Help book and signs the local app ad hoc.

```sh
cd macOS
export DEVELOPER_DIR=/Applications/Xcode.app/Contents/Developer
UNIVERSAL=1 scripts/build.sh
swift test
SOLITAIRE_LESSONS="$PWD/Solitaire.app/Contents/Resources/Tutorials" swift run -c release Checks
open -n Solitaire.app --args --playtest
```

Omit `UNIVERSAL=1` to build only for your Mac. Launch normally for regular saves. The playtest profile keeps test games separate.

### iPadOS 17 or later

Use Xcode with an iOS SDK and an iPad simulator runtime. Open `iPad/Solitaire.xcodeproj`, select **Solitaire** and an iPad, then choose **Product → Run** or **Product → Test**. For a physical device, select your own development team and a unique bundle ID. The project uses the local Swift package in `macOS`.

```sh
export DEVELOPER_DIR=/Applications/Xcode.app/Contents/Developer
xcrun simctl list devices available
# Replace the placeholder with the identifier of an available iPad.
xcodebuild -project iPad/Solitaire.xcodeproj -scheme Solitaire \
  -destination 'id=YOUR_IPAD_SIMULATOR_UDID' -parallel-testing-enabled NO test
```

### Windows 10 or later

The installer targets x64-compatible Windows 10 and 11. Use a [Windows release supported by .NET 10](https://learn.microsoft.com/dotnet/core/install/windows), the .NET 10 SDK and the .NET 10 Windows Desktop Runtime. Restore downloads the xUnit test dependencies from NuGet. Run the visual checks on an interactive Windows desktop.

```powershell
cd Windows
dotnet restore Solitaire.slnx
dotnet build Solitaire.slnx -c Release --no-restore
dotnet test Solitaire.slnx -c Release --no-build
dotnet run --project tests/Solitaire.VisualChecks -c Release
dotnet run --project src/Solitaire.Wpf -c Release -- --playtest
```

See the [Windows guide](Windows/README.md) for keyboard, Help and deck checks and optional Inno Setup packaging.

## Play on iPad

Install the [iPad app from the App Store](https://apps.apple.com/app/tims-royal-solitaire/id6851447066). Tap the grid to open the Game Library or the graduation cap to try a tutorial. Drag cards or tap a card and its destination. Turn the iPad sideways for wider cards. The question mark opens the current game’s rules and the searchable guide.

## Playing on macOS and Windows

Open **Game Library** (⌘L on Mac or Ctrl+L on Windows) to see each layout, difficulty, win percentage, and saved deal. Switch games at any time. Each game keeps its own board, clock, undo history, and statistics.

| Game | Mac Shortcut | Windows Shortcut | How to play |
| --- | --- | --- | --- |
| FreeCell | ⌘1 | Ctrl+1 | Use four free cells to build alternating runs and send each suit home from ace to king. |
| Klondike | ⌘2 | Ctrl+2 | Uncover the seven columns and draw one card at a time with unlimited passes. |
| Spider | ⌘3 | Ctrl+3 | Build eight king-to-ace runs in one, two, or four suits. Each run must be a single suit. |
| Pyramid | ⌘4 | Ctrl+4 | Pair free cards totaling 13 and remove kings individually. Clear the pyramid in up to three stock passes. |
| TriPeaks | ⌘5 | Ctrl+5 | Play one rank above or below the waste, including king to ace. Clear three peaks with one stock pass. |
| Yukon | ⌘6 | Ctrl+6 | Move any face-up card and everything below it onto the next higher card of the opposite color. Only kings can lead into spaces. |
| Forty Thieves | ⌘7 | Ctrl+7 | Build down in suit one card at a time. Fill eight foundations from two decks with one stock pass. |
| Golf | ⌘8 | Ctrl+8 | Clear 35 cards onto the waste by moving up or down one rank. Kings and aces don’t connect. You get 16 draws. |

### Show Me How to Play

Press **⇧⌘T** on Mac or **Ctrl+Shift+T** on Windows for the current game. You can also choose **Show Me How to Play** in Help or open **Game Library → Show Me How to Play** and pick any of the eight games. Each lesson uses a fixed deal and explains why each move helps. Follow the gold outlines, click **Show Me** for one demonstration or use **Auto Play** to watch the whole lesson.

**Previous** restores the preceding position. **Next** plays the step immediately. **Start Over** returns to the opening deal. **Exit Tutorial** or Escape returns to your original game with its clock, undo history and statistics preserved. Practice never records a result.

Both apps include the same [92 tutorial steps](Shared/Tutorials/) and work offline.

### Getting started

On Mac, choose **Help → Solitaire Help** to search the offline guide in macOS Help Viewer. Click the table’s question mark for the current game’s rules. Game Library, tutorials, Statistics and Card Designs each have their own Help button.

On Windows, click **Help** or press **F1**. The offline guide opens **Game rules and strategies** for your current game. Use the topic menu for the Windows **Keyboard Shortcuts** page and other Help topics. The guides include walkthroughs for Yukon #1, Forty Thieves #2, and Golf #8. Use **Choose Deal** to replay them. These numbered examples count toward statistics. **Show Me How to Play** is a guided, step-by-step walkthrough that leaves your record unchanged. Pyramid #1, TriPeaks #1, and Golf #8 have verified solutions. Numbered deals are repeatable within this app. Other shuffles may be unwinnable.

| Action | Mac Shortcut | Windows Shortcut |
| --- | --- | --- |
| New deal | ⌘N | Ctrl+N |
| Choose deal | ⌘D | Ctrl+D |
| Restart deal | ⌘R | Ctrl+R |
| Undo | ⌘Z | Ctrl+Z |
| Redo | ⇧⌘Z | Ctrl+Shift+Z or Ctrl+Y |
| Cycle through hints | ⇧⌘H | Ctrl+Shift+H |
| Statistics | ⌘I | Ctrl+I |
| Pause or resume | ⌘P | Ctrl+P |

Statistics keeps a separate history for each game and lets you filter Spider results by suit count. Quitting saves your place automatically. When you reopen an unfinished deal after at least one move, the clock resumes once the table is active. **End Game** clears the table and asks for confirmation before counting a loss on a started game.

On both platforms, mint outlines mark legal destinations during a drag. Release when the destination turns gold, even if the pointer is slightly outside the card.

To reset one game on either platform, open **Statistics**, choose the game and click its **Clear History** button. Confirming permanently deletes the finished results for that game, including all suit counts for Spider. Current deals, undo history and other games are preserved.

## Card designs

Choose the **palette** beside Statistics. On Windows, you can also choose **Card Designs** from the **Options** menu beside **New Deal** or press **Ctrl+Shift+Comma**. On Mac, choose **Game → Card Designs** (⇧⌘,).

Use the arrows or the **Faces** and **Backs** menus to mix any of the 14 designs below. Changes apply immediately across all eight games and tutorials and persist after you quit. **Match Back to Faces** pairs the designs. **Restore Defaults** returns to Classic.

| Faces and backs | Face design | Back design |
| --- | --- | --- |
| Classic | Traditional pips and chess pieces | Blue diamonds and spade |
| Modern | Oversized black and red ranks | Violet and pink diamonds |
| Royal Siam | Thai court and elephant | Indigo lotus |
| English Court | Tudor court and rose | Burgundy crown |
| Versailles | French court and fleur-de-lis | Sapphire sun |
| Imperial Russia | Double-headed eagle | Jeweled egg |
| Ancient Egypt | Pharaohs and scarab | Turquoise papyrus |
| Imperial China | Imperial court and dragon | Red phoenix |
| Imperial Japan | Imperial court and chrysanthemum | Cranes |
| Mughal India | Mughal court and jeweled elephant | Peacock |
| Ottoman Empire | Ottoman court and tulip | Floral tiles |
| Royal Scotland | Scottish court and thistle | Tartan |
| Ancient Persia | Persian court and winged lion | Lapis scrolls |
| Habsburg Austria | Habsburg court and crown | Black and gold eagle |

[Preview all 14 decks](Windows/Reference/CardDesigns.png)

With Royal Siam faces, choose **Thai** (๒–๑๐, the default) or **Standard** (2–10). A, J, Q and K stay the same.

## About Solitaire

Choose **Solitaire → About Solitaire** on Mac or **About** in Windows Help. Select **MIT License** to read the full license offline. On iPad, open the Help index and choose **About Solitaire** to read the license.

## License

Copyright © 2026 Tim Mayes. Solitaire is available under the [MIT License](LICENSE). Include the copyright and permission notice when redistributing copies or substantial portions.

The illustrated court decks include AI-generated artwork created for this project. They are imaginative interpretations of historical themes. Classic and Modern use programmatic drawing. Screenshots show the Mac app.

Apple SDKs, .NET, NuGet test tools and the optional Inno Setup compiler have their own licenses. When distributing a self-contained Windows build, retain the runtime license and third-party notices.
