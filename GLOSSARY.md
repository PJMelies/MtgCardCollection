# MtgCardCollection

A personal organizer for the physical Magic: The Gathering cards someone owns.

## Language

**Card**:
A Magic card as a game object, regardless of where or how often it was printed. "Lightning Bolt" is one **Card**.
_Avoid_: Oracle card

**Printing**:
One published version of a **Card**, identified by its set and collector number. Only paper versions count.
_Avoid_: Card (when a specific version is meant), version, edition

**Copy**:
One physical piece of cardboard that someone owns.
_Avoid_: Card, item

**Collection**:
All the **Copies** one person owns.
_Avoid_: Inventory, library, binder

**Collection Entry**:
The **Copies** in a **Collection** that are interchangeable: same **Printing**, **Finish**, **Condition** and **Language**. A **Collection** never has two entries for the same combination.
_Avoid_: Row, line, stack

**Finish**:
The physical surface treatment of a **Copy**: nonfoil, foil or etched. Each **Printing** exists only in certain finishes.
_Avoid_: Foiling, treatment

**Condition**:
The degree of wear on a **Copy**: near mint, lightly played, moderately played, heavily played or damaged.
_Avoid_: Grade, quality

**Deck**:
A named list of **Cards** and their quantities, split into a **Main Deck** and an optional **Sideboard**, built for one **Format**. It must be legal in that **Format** when added, and can stop being legal later if the rules change. It does not depend on the **Collection**: a **Deck** may list **Cards** its owner has no **Copy** of.
_Avoid_: List, build

**Format**:
The set of deck construction rules a **Deck** is built for, including which **Cards** are allowed: Vintage, Legacy or Premodern.
_Avoid_: Game type, mode

**Main Deck**:
The **Cards** of a **Deck** that a game starts with: at least 60.
_Avoid_: Mainboard, maindeck

**Sideboard**:
Up to 15 **Cards** of a **Deck** set aside to swap in between games. The limit on how many of one **Card** a **Deck** may hold counts the **Main Deck** and **Sideboard** together.
_Avoid_: Board, side

**Preferred Printing**:
The **Printing** a **Deck** optionally specifies for one of its **Cards**, such as the Limited Edition Beta Swords to Plowshares. Without one, any **Printing** of the **Card** will do.
_Avoid_: Default printing, chosen version

**Language**:
The language printed on a **Copy**. It may differ from the language of the **Printing** it is recorded against.
_Avoid_: Locale
