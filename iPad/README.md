# Solitaire for iPad

This SwiftUI app targets iPadOS 17 and newer. It runs in portrait and landscape. Landscape gives you wider cards, especially in Spider and Forty Thieves. Portrait gives you more room to grab cards in long columns.

## Play

Tap the grid to open Game Library. Choose a game or select **Show Me How to Play** for a guided walkthrough. The graduation cap starts a lesson for the current game. Your own deal is preserved while the lesson runs.

Drag a card or run until the destination glows gold, or tap the source and then the destination. Double-tap an eligible card for an automatic move. Use single taps for Golf and TriPeaks. In Pyramid, tap a king or two exposed cards that total 13.

All eight games celebrate a win with a card cascade before showing your score. Tap **Skip Cascade** to go straight to the result. With Reduce Motion enabled, the cards appear in sequence without bouncing. Reopening a completed deal shows the result immediately.

The arrow beside **New Deal** offers numbered deals, restarts and game options. The palette changes faces and backs, the bar chart opens statistics and the question mark opens the current game's guide. From the guide, go back to **Solitaire Help** to search the offline topics, find keyboard shortcuts or read the MIT license.

Your games and history are stored locally, separately from the desktop apps. Leave the app to keep your place. **End Game** clears the deal and records a loss if you confirm after making a move. The clock stops in the background. An active deal resumes timing when you return unless paused. A fresh launch restores the most recent deal and resumes the clock for a game already in progress.

## App Store identity

**Tim’s Royal Solitaire** shares the `com.tim.solitaire.freecell` bundle identifier with the [Mac App Store target](../macOS/Store/Store.xcconfig). App Store Connect lists the iPad version under iOS. The Xcode target supports iPad only.

Starting with iPad build 5, installing on a device with an earlier development build creates a separate app. The new app starts with its own games, preferences and statistics. The two platforms also keep their data separate.

## Build and test

Open [Solitaire.xcodeproj](Solitaire.xcodeproj) in Xcode. Select the Solitaire scheme and an iPad simulator. For a physical iPad, choose your own development team under Signing & Capabilities. Use your own bundle identifier if required by your team. Install over an existing build with the same identifier and team to retain local games.

The Xcode project links the Rules product of the [local Swift package](../macOS/Package.swift) and compiles the shared board, cards, deck preferences, history, tutorial and game controller directly from the Mac source directory. Keep the sibling macOS and Shared folders in place. The app bundles [Help topics](../Shared/Help/), [tutorials](../Shared/Tutorials/), [deck artwork](../Shared/Decks/) and the MIT license. There are no third-party packages.

Run Product → Test on an iPad simulator. The UI tests use `--playtest` to isolate saves and preferences. The victory tests load synthetic one-move endings in temporary simulator storage. They cover all eight games, skipping, the final score, returning to a won deal and the reduced-motion presentation. For rule checks run `swift test` and `swift run -c release Checks` in the macOS folder. Do not commit development profiles, signing credentials, local saves, statistics or test result bundles.
