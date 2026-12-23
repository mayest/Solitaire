# Solitaire for macOS

See the [game list and keyboard shortcuts](../README.md#playing-on-macos-and-windows).

## Build and run

Requires macOS 14 or newer and a Swift 5.9 or newer toolchain with the macOS SDK. Install Xcode in /Applications or set DEVELOPER_DIR to its Contents/Developer directory. There are no external package dependencies.

```sh
git clone https://github.com/mayest/Solitaire.git
cd Solitaire/macOS
export DEVELOPER_DIR=/Applications/Xcode.app/Contents/Developer
scripts/build.sh
open Solitaire.app
```

The build script generates the icon and creates an ad hoc signed application at `macOS/Solitaire.app`. For interactive development, open Package.swift in Xcode and run the Solitaire scheme.

## Native Help

Edit the [shared topics](../Shared/Help/) for game rules and strategies. Keep Mac shortcuts and menu directions in [build_help.py](scripts/build_help.py). Run `scripts/build.sh` with Python 3 and macOS `hiutil` available. It generates pages, validates internal links and builds both search indexes before signing. The Swift package alone does not package the Help book.

Test the installed app via **Help → Solitaire Help**. Search for Klondike and open the result. Check the table question mark for the current game and the contextual buttons in Statistics, Card Designs, Game Library and guided play.

## Tests and project layout

Run these commands from the `macOS` folder. Keep the sibling [Shared](../Shared/) folder available for the reference deal check.

```sh
swift test
swift run -c release Checks
```

- [Rules](Sources/Rules) contains the card types, deal generation, legal moves, and saved sessions.
- [Solitaire](Sources/Solitaire) contains the SwiftUI tables, Game Library, card artwork, animations, Help, and statistics.
- [Checks](Sources/Checks) exercises all eight games, including full solutions to the Pyramid, TriPeaks, and Golf opening layouts, undo and redo, and save restoration.

For manual testing, quit Solitaire and run `open Solitaire.app --args --playtest`. This uses separate saves. To test the celebration, quit first and run `python3 scripts/test-finish.py` to replace the FreeCell playtest board. Launch in playtest mode, choose FreeCell, and double-click the last king.

## Local data

Games and results stay on the Mac. Each game uses `~/Library/Application Support/Solitaire.<game>/session.json`, with the game name as shown in the library. Playtests use `playtest.json` in the same directory. The source repository excludes saved games, build products, and generated app bundles.

## Guided practice and packaging

See [Show Me How to Play](../README.md#show-me-how-to-play) for the controls. The [lesson loader](Sources/Rules/Tutorial.swift) validates the [shared scripts](../Shared/Tutorials/) on a fresh board before displaying step one. The build script copies all eight JSON files into the application. SwiftPM development runs load the same files from the checkout.

Keep the user-facing version at **1.0.0** until a change warrants a new release number. Increment the internal build number as needed. Run from this folder with Xcode selected to test a universal build using the bundled files.

```sh
UNIVERSAL=1 scripts/build.sh
SOLITAIRE_LESSONS="$PWD/Solitaire.app/Contents/Resources/Tutorials" swift run -c release Checks
codesign --verify --deep --strict --all-architectures Solitaire.app
```
