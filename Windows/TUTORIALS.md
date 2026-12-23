# Guided lesson format and regression checks

The WPF app and Core tests link the eight [shared lessons](../Shared/Tutorials/). Verify that the installer preserves the Tutorials directory.

Load relative to AppContext.BaseDirectory. Parse UTF-8 with System.Text.Json using camel-case names. The filename is the Kind enum name plus .json. Compare the display string in game with MainWindow.Name(kind), including the space in Forty Thieves. Each file supplies game, deal, goal, summary, steps and optionally suits (one-suit Spider). A step has title, action, why, source, target and count. Display all three strings verbatim. Decode moves from the structured fields.

| Game | Deal | Steps | Checkpoint |
| --- | ---: | ---: | --- |
| FreeCell | 1 | 14 | A♥ to hearts, three temporary cells, then move Q♠ and J♥ together |
| Klondike | 157036 | 11 | A♦ to diamonds, uncover A♣, then build through the waste |
| Spider | 1 | 13 | One suit, join the runs, deal a row on the last step |
| Pyramid | 1 | 10 | Pair 9♥ and 4♣, remove kings, use the waste |
| TriPeaks | 1 | 10 | 4♣ then 5♥, draw 10♣, play 9♥ |
| Yukon | 1 | 10 | Grab 7♠ with four followers, later move twelve cards |
| Forty Thieves | 2 | 13 | Use the left foundations, empty column 1, play a waste ten into it |
| Golf | 8 | 11 | Q♣, J♥, 10♥, 9♣, then two draws |

### Move format and snapshots

Compare [Swift decoding](../macOS/Sources/Rules/Tutorial.swift) with [C# decoding](src/Solitaire.Core/Tutorial.cs). Location codes are **one-based** in these scripts. Convert the suffix to a zero-based Place.Index. The older solutions.json convention is different.

| Code | Windows mapping |
| --- | --- |
| c1…c10 | Zone.Column, left to right. For Pyramid and TriPeaks use c1…c28 in row-major slot order |
| f1…f4 | Zone.Cell, left to right |
| h1…h8 | Zone.Home in ♠ ♥ ♦ ♣ order, repeated for the second set |
| s and w | Zone.Stock and Zone.Waste, index 0 |

An s to w step with count 1 maps to Move.Draw, including Spider. A Pyramid move from one place to itself removes a king. Count includes the leading card and all followers. For example c3 to c1 with count 5 in Yukon is the top face-up seven plus four more cards.

1. Create a private [Board](src/Solitaire.Core/Board.cs) using Board.Deal(kind, deal, suits). Capture frame zero via Copy(). For each step build a Move, require Moves().Contains(move), call Play(move) and append a fresh Copy(). Validate every step before presenting the lesson. Never call CollectSafe separately. Keep mandatory reveals and Spider run collection.
2. Frame i is the board **before** step i. Advance to i+1 exactly once per accepted move. Frame steps.Count is lesson complete, even though the game itself is unfinished. Keep this independent of Session.Play, history, saves, preferences, normal undo and statistics. Reject missing, malformed, wrong-game or illegal lessons without changing the player’s state. Explain the failure.
3. In [MainWindow.cs](src/Solitaire.Wpf/MainWindow.cs), park the live game while a practice controller owns the displayed board. Stop PlayClock without charging practice time on return. Preserve all sessions, active kind, paused state, selections, undo/redo, hint count, settings and visited games. Block normal game shortcuts and save only real sessions on shutdown. Starting a tutorial from the library must never activate the corresponding real game.
4. In [TableSurface.cs](src/Solitaire.Wpf/TableSurface.cs) use the practice board consistently for drawing, hit testing, automation peers and previewing. Route tutorial actions before normal click and drag handling. Retain existing high-DPI transforms.

## Interaction checks

- Add **Show Me How to Play** to Help for the displayed game, Ctrl+Shift+T for the current game and a Game Library toggle that changes all eight tiles to lesson launchers. A second toggle returns to normal tiles. Offer tutorials even on an empty table.
- Replace the toolbar with a graduation cap, serif game name, tutorial deal number, Spider mode, Start Over and Exit Tutorial. Replace the footer with a dark panel below the board. Show step number and title, gold action, explanation, progress bar and controls. Prefix the first explanation with the goal. Keep the cards visible. See [TutorialView.swift](../macOS/Sources/Solitaire/TutorialView.swift) and [Game.swift](../macOS/Sources/Solitaire/Game.swift).
- Mark the exact source group and destination in gold. For draws mark the stock only. Click source then target, double-click the source or drag the group. A preselected column move can also be completed by clicking the target. For Golf and TriPeaks click the bottom or exposed source. Pyramid pairs accept either order of two clicks or a drag, kings one click. Wrong choices keep the same frame and explain how to retry. A different legal move can still be outside the script.
- **Show Me** animates a copy of the moving cards on a dashed gold line with an arrow for 850 ms and advances at 1050 ms. Fade a single king. Draws use the normal stock reveal or Spider row animation. Respect reduced motion with direct transitions. **Next** immediately applies the scripted move. **Previous** restores the prior frame. **Start Over** returns to zero.
- **Auto Play** waits nine seconds on the opening and six on later steps before each demonstration. Pause, manual navigation, deactivation and exit must cancel pending work. Use a cancellation token or generation counter. Never let a delayed callback advance an abandoned lesson.
- On completion show the summary and Return to Game. Allow Previous and Start Over. Escape or Exit Tutorial restores the original game from anywhere. No tutorial win, loss or clock time enters the real history.

## Regression tests

- Run all 92 moves in Core tests. Check each leading label against the script, every frame in reverse, mandatory reveals, both Pyramid orders, invalid moves and an out-of-range file. Verify no shared mutable lists between frames.
- Use the existing playtest and visual checks. Start from Golf #8 after four plays, open Yukon practice via the library, exercise Show Me, Auto Play, Previous, restart and exit during animation. Verify the original four moves, clock, 4/35, waste 9♣, undo and history. Repeat from paused, cleared and won states. Close mid-lesson, relaunch and confirm no practice state leaked.
- Check the lesson layout at default and minimum sizes, including 150% and 200% DPI. Check the 12-card Yukon step, stock and waste on narrow screens and that no panel overlaps a card. Use synthetic data only.
- Follow [Windows build and install instructions](README.md). Run tests, publish and install. Launch from outside the checkout and open all eight tutorials offline. Check the installed Tutorials directory against the shared originals. Update shared Help topics, Windows documentation and validation results. Keep personal saves and statistics out of Git.
