# Card Designs for WPF

See [Decks.swift](../macOS/Sources/Solitaire/Decks.swift) for preferences and preview, [Cards.swift](../macOS/Sources/Solitaire/Cards.swift) for drawing, and [Table.swift](../macOS/Sources/Solitaire/Table.swift) for Golf.

## Next update — App icon

Planned for Windows before Microsoft Store submission. The [256 px Royal Siam A reference](Reference/Royal-Siam-KQ.png) shows the approved design. Keep the teal tile, gold borders, King of Spades behind the Queen of Hearts, and inward-facing portraits. Use Royal Siam for the packaged default icon, including the executable, installer and Store assets. Keep the original two-suit artwork available.

Add a keyboard-accessible **App icon** selector to Card Designs. Offer Royal Siam (default), the other 11 courts, Original and **Match current card design**. Store the choice independently in local preferences. Preserve existing face, back and numeral settings on upgrade. Missing or unknown icon preferences fall back to Royal Siam.

In matching mode, follow `Design.Faces` on startup and on `Designs.Changed`. Classic and Modern use Original. Changing only Backs or Thai numerals must leave the icon alone. A fixed choice stays fixed. Reuse `Deck.Panel(0)` and `Deck.Panel(1)` from the existing JPEGs. Mirror the king and render onto a transparent WPF bitmap at the required size. Cache the result by court and size. Avoid shipping full-size copies of every illustration.

Update the main and owned window icons. Keep packaged assets fixed and avoid modifying pinned shortcuts or the installation directory. Explain in Help that the Start menu and pinned icons may retain Royal Siam. Check the installed Store package, taskbar, Alt+Tab and window captions at 100–200% scaling. Test all 14 face selections, independent backs, fixed choices, restart and invalid preferences. Verify that switching icons preserves the active game, timer, undo history and statistics.

## Interaction checks

Add a palette button beside Statistics and a Card Designs menu item. Offer Ctrl+Shift+Comma if available. Open one modeless window and bring it forward on repeated requests. Keep gameplay and elapsed time running as with Statistics. Use a dark background and a green preview strip. Show K♠, Q♥, J♣, 4♦, a stack of 10♠ over 9♥ over A♠ with only the first two indices exposed, and a face-down card. Each card is 92 × 127 logical units with a 24-unit stack step.

Underneath, provide two labeled, keyboard-accessible drop-down menus, Faces and Backs. Flank each with previous and next buttons that wrap around, plus a one-based position count. Change only the selected row. Each menu has exactly 14 choices. Both menus use these built-in display names and stable preference values in order.

| Choice | Value | Appearance |
| --- | --- | --- |
| Classic | classic | Existing faces and blue backs |
| Modern | modern | Bold black and red on white, violet-to-pink diagonal gradient with nested white diamonds |
| Royal Siam | siam | Gold elephant and Thai court portraits, indigo lotus back |
| English Court | english | Tudor-inspired court, rose and burgundy crown back |
| Versailles | versailles | Fleur-de-lis and a sapphire sun back |
| Imperial Russia | russia | Double-headed eagle and jeweled egg |
| Ancient Egypt | egypt | Scarab and turquoise papyrus |
| Imperial China | china | Dragon and red phoenix back |
| Imperial Japan | japan | Chrysanthemum and cranes |
| Mughal India | india | Jeweled elephant and peacock |
| Ottoman Empire | ottoman | Tulip and floral tiles |
| Royal Scotland | scotland | Thistle and tartan |
| Ancient Persia | persia | Winged lion and lapis scrolls |
| Habsburg Austria | austria | Crown and black-and-gold eagle |


Save each selection immediately to local per-user preferences outside the checkout. Default both to Classic and fall back independently for unknown values. Match Back to Faces copies the face selection to backs and is disabled when equal. Restore Defaults sets both to Classic. Done or window close retains changes. Explain Thai numerals below the selectors when Royal Siam faces are active. Update Help and shortcuts.

## Artwork and drawing

Use the [Mac rendering reference](Reference/CardDesigns.png) for comparison. To regenerate it from macOS run `SOLITAIRE_DECK_PREVIEW="$PWD/../Windows/Reference/CardDesigns.png" swift test` in the macOS directory.

Embed the twelve [shared JPEGs](../Shared/Decks) as WPF resources by preference value (for example, `japan.jpg`). Classic and Modern are procedural. Load each sheet on demand, freeze the CroppedBitmap instances and cache recent decks. All sheets are 2172 × 724 pixels. Read adjacent pairs of horizontal edges as left and right. Use `Int32Rect(left + 3, 2, right - left - 6, 720)` for K, Q, J, emblem and back respectively. This skips the dividers. Draw the same back on every hidden card.

| Sheet | Horizontal edges in pixels |
| --- | --- |
| ottoman | 0, 403, 856, 1303, 1765, 2172 |
| japan | 0, 434, 869, 1303, 1745, 2172 |
| austria | 0, 434, 869, 1301, 1736, 2172 |
| scotland | 0, 434, 869, 1304, 1740, 2172 |
| All others | 0, 434, 869, 1303, 1738, 2172 |

Apply preferences to TableSurface.CardArt, tutorial examples, dragged cards, flips and victory effects. Invalidate cached drawings on change. Use 100 × 138 logical card coordinates. Preserve rounded corners, hit testing, shadows, hint and selection outlines. Draw rank and suit together at the top left, rotated at the opposite corner. In overlapped stacks scale the top index to the exposed height and omit the body. Keep rank, suit and accessibility names independent of presentation.

- Modern uses heavy sans-serif corner labels and a central 48-unit rank at (50,54) above a 28-unit suit at (50,91).
- All illustrated courts use ivory paper, a thin inset gold rule, serif indices and small gold ornaments. Draw the framed portrait at (21,24,58,90), the ace emblem at (17,27,66,84), and small centered emblems on 2, 4 and 6. Keep Classic pip counts on all number cards.
- Royal Siam defaults to A ๒ ๓ ๔ ๕ ๖ ๗ ๘ ๙ ๑๐ J Q K in rank order. Use a Thai-capable font such as Leelawadee UI and allow room for both glyphs of ๑๐. Match the Golf next-rank prompt. Leave deal numbers, statistics, rules and shared lesson files unchanged.

## Preferences

Store these choices outside game sessions, with separate playtest storage.

- Show **Royal Siam ranks** only for Siam faces. Persist a boolean `thaiDigits` (default true). **Thai ๒–๑๐** uses the mapping above. **Standard 2–10** uses Western digits with the same court art. Update both corners, compressed indices, previews and Golf suggestions immediately. Keep the choice when changing decks. Restore Defaults re-enables Thai.

## Compatibility with older preferences

If an older profile selects `photo` or an unknown back, use Classic. Preserve the face deck, numeral preference and every valid built-in back. Leave existing `custom-back.png` files and original images untouched. Never load them or package them. Keep privacy exclusions in Git and installers.

## Acceptance

Test an older profile with Royal Siam faces, Standard digits and a retired back, with and without an existing image. Check Classic backs after relaunch, unchanged faces and digits, and no image controls or Help references. Verify the file remains unchanged. Test both numeral modes, including Golf's “Play 8 or 10” with Standard.

Verify all 196 built-in combinations, including mixed faces and backs, across restart and game switches. On Golf deal 8 after four opening moves check that Royal Siam with Thai digits offers ๘ or ๑๐. Check tight Spider columns, a Klondike flip, tutorial moves and undo/redo. Verify the same board, move count and statistics after changing designs. Check both installed and development builds offline at multiple DPI settings. Keep preferences, saved games and personal history out of Git.
