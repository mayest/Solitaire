# Solitaire Help topics

[topics.json](topics.json) holds the English text for all eight games and the general guide. Each topic has a stable `id`, a display `title` and an ordered array of `sections` with plain-text `heading` and `text` fields. Game IDs use lowercase names without spaces. Render optional `items` as a list after the paragraph, in source order. Keep IDs stable for contextual Help.

The [Mac generator](../../macOS/scripts/build_help.py) adds navigation, keyboard shortcuts and platform-specific directions. The [iPad guide](../../iPad/PadHelp.swift) decodes these topics from the app bundle and presents them in a searchable SwiftUI view. The table’s question mark opens the current game ID. The [Windows guide](../../Windows/src/Solitaire.Wpf/HelpGuide.cs) adapts the same topics for WPF. Keep the interactive lessons in [Tutorials](../Tutorials/) separate.

Replace the following tokens in section text before displaying or indexing it.

| Token | Mac | iPad |
| --- | --- | --- |
| `{Select}` / `{select}` | Click / click | Tap / tap |
| `{Double}` / `{double}` | Double-click / double-click | Double-tap / double-tap |

## Keyboard shortcuts

Keep the shortcuts page specific to each platform. For iPad, update the external keyboard section in PadHelp.swift alongside the commands in SolitairePad.swift. Test the bindings and describe the equivalent touch controls. Keep the iPad instructions for backgrounding, resuming and the game clock accurate when updating shared wording.
