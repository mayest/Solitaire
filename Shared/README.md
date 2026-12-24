# Shared game data

Keep platform-independent game conventions and test examples here. Each app implements its own rules and interface. The reference deals contain no player data.

## Next update

- [ ] Use [Royal Siam A](../Windows/Reference/Royal-Siam-KQ.png) as the default app icon on Mac, iPad and Windows. Keep the original icon available.
- [ ] Add **Match current card design** to Card Designs on Mac and iPad. Follow the Faces selection across all 12 courts. Use the original icon for Classic and Modern. Keep Royal Siam as the default until the player opts in. Windows uses a [fixed icon and optional shortcut icons](../Windows/CARD-DESIGNS.md#app-icon).
- [ ] Test the running Dock icon on Mac and bundled alternate Home Screen icons on iPad. Verify the iPad system confirmation flow and distribution validation before shipping. Avoid repeated prompts while browsing previews.

## FreeCell numbered deals

[freecell-1.json](freecell-1.json) gives the starting layout for this app’s deal #1. Columns run left to right. Cards within a column run from the top down to the exposed bottom card. All free cells and foundations start empty.

For one deck, card IDs run from 0 through 51. Divide by 13 using integer division to get the suit in spades, hearts, diamonds, clubs order. The remainder plus one gives the rank from ace (1) through king (13). For example, card 32 is the seven of diamonds.

1. Start with an ordered list of IDs from 0 through 51 and an unsigned 64-bit state equal to the deal number.
2. Before choosing each card, update the state using the formula below. Keep only the low 64 bits. Use unchecked unsigned arithmetic in C#.
3. Remove the card at the calculated zero-based index, preserving the order of the remaining cards.
4. Append that card to the next column, cycling left to right through eight columns starting with the leftmost. Repeat until the list is empty.

```text
state = (state * 6364136223846793005 + 1442695040888963407) mod 2^64
index = (state >> 32) mod remainingCount
```

The [Mac checks](../macOS/Sources/Checks/main.swift) compare every card against this file. Keep existing numbered deals stable when extending the examples. Other games can use different deck sizes and deal orders.

## Windows parity examples

[openings.json](openings.json) contains ten starting boards exported from the Swift rules. There is one per game, with all three Spider suit counts.

- Identify a board by `game`, `deal`, and Spider’s optional `suits`. Card IDs are physical IDs. Use `(id / 13) % 4` with integer division for suit and `id % 13 + 1` for rank. Duplicate faces retain distinct IDs.
- `columns` lists piles left to right, with the exposed end last. `hidden` counts face-down cards at the beginning of each column. Pyramid and TriPeaks instead use 28 one-card arrays in row order and zero-based `coveredSlots`. Covered Pyramid cards are visible.
- The next stock card and current waste card are at the **end** of their respective arrays. Other piles start empty. FreeCell #1 must agree with [the smaller example](freecell-1.json).

[solutions.json](solutions.json) transcribes the [Mac regression tests](../macOS/Sources/Checks/main.swift) into playable sequences. Replay each from its matching opening. Each step is a pair of integers. A first value of −1 means draw or recycle and the second value is ignored. Otherwise move one card from the first location to the second. Locations 0–27 are zero-based peak slots, 0–6 for Golf are zero-based columns, and 28 means waste. A same-location Pyramid step removes a king. Expect one win after 60 moves in Pyramid #1, 49 in TriPeaks #1, and 50 in Golf #8.

These are test inputs and expected results. Generate live deals in code. If the rules change, review differences against both implementations before replacing the examples.

## Guided lessons

[Tutorials](Tutorials/) contains one playable JSON script per game. These ship inside the application. The opening boards and winning solutions above remain test fixtures. See the [step format, playback contract and tests](../Windows/TUTORIALS.md). Keep these lessons shared across platforms. Validate any edits with the Mac Checks executable and the corresponding Windows tests before release.
