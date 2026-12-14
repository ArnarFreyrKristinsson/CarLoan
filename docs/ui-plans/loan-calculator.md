# Loan calculator

**Story:** US-1 to US-6 in `docs/spec/user-stories.md`
**Status:** built and reviewed. The owner's change of 2026-11-26 (narrower inputs beside the
results, no payment bar, new slider ends, two texts) ended its review with no findings. On
2026-12-06 the display logic moved to `CarLoan.Presentation` with nothing on screen changed
(self-check below), and the display-logic review's findings were fixed the same day in three
rounds (self-checks below), with nothing on screen changed for Lykill's answers. Both 2026-12-06 gaps are settled.
The same day the engine began reporting the term limit that applies and the term within the 80%
threshold, and the term and car-age messages use both (self-checks of 2026-12-06 and 2026-12-09).
On 2026-12-10, by owner decision, a car too old for any term at any ratio is told both car-age
limits, 12 and 20 years, from the engine (change and self-check of that date).

## Story review settlement

`ux-reviewer` reviewed the stories before anything was built (2026-11-02) and reported 15
findings. The story file defines correct, so it is not rewritten. Each finding is settled
below, and the screen and the engine are built to the settlement. Three of them were decided by
a human: the contract change (1, 3), the down payment after a price cut (6) and the
first car age (8).

| # | Finding | Sev | Settled as |
|---|---|---|---|
| 1 | The stories need figures the contract does not carry | 4 | The contract gains them: loan amount, financing ratio rounded up to one decimal, down payment percentage (100 − that ratio, so Language 5 is the engine's), financed amount, total interest (P5), whether the loan is accepted, and the reasons a price is missing. Human decision: `MonthlyPayment`, `InterestRate` and `OriginationFee` become nullable, null exactly when the lender's schedule has no price for the terms. |
| 2 | The term marker needs eligibility logic, edge cases undefined | 4 | The engine reports the longest term the term and car-age rules allow. The marker shows when that is from 6 up to 83 months. At 84 it is not shown (AC10's "moves to 84" means the marker leaves the slider). Below 6, or when there is none, there is no marker; the rule message says what to change. |
| 3 | "Always show" against "can't be calculated" | 4 | Every US-2 row is always on screen. A figure the lender has no price for shows "—", never a number: above 90% financing the interest rate. Past the fee schedule (over 84 months since schedule no. 95, outside 6–84 before it): the fee rate, fee, amount saved and principal (the financed amount before 2026-11-22); the registration fee still shows. With no loan (down payment covers the price): every loan figure. Whenever a rule fails, all figures are muted with the payment, not only the payment. |
| 4 | No story covers `InvalidRequest` | 3 | An empty field: the results ask for that field and show no rule message. A price or term of 0, or a value above the contract's `Maximum…` constants: a plain message beside that field, and the payment area says why it can't be calculated. The fields take no more digits than those constants need. A down payment above the price while the user is still in the field: the "no loan" statement, until the user leaves the field (AC15). |
| 5 | "Digits only" against the Icelandic format and pasting | 3 | Typing inserts digits only. The dots already shown stay as separators while editing and are ignored when the value is read. The field is reformatted when the user leaves it. A paste keeps the digits before a decimal comma and drops "kr.", spaces and dots: "5.000.000 kr." gives 5.000.000, and "4.500.000,50" gives 4.500.000, never 450.000.050. Since 2026-11-15, by request: in the krónur fields the dots are added as the user types. |
| 6 | AC14 overwrites the down payment and never restores it | 3 | Human decision: the down payment the user set comes back when the price rises again (S6). A typed price cuts the down payment only when the user leaves the price field, never during a typing pause. |
| 7 | Which fee rate is shown | 3 | The rate as it applies, as in the reference table and Language 6: 1,60% for V3, 2,20% for V2 on 72–84 months. When F4 raised the fee to the minimum, the fee shows a "minimum fee" note, from an engine flag. A rate with more decimals shows them all: 1,125% for V3 on 36–47 months, which showed as 1,13% until fixed on 2026-11-15. |
| 8 | No car age on the first switch to used | 3 | Human decision: empty, and the results ask for the car's age until it is entered. |
| 9 | No boundary scenarios | 2 | The engine tests cover every limit in `lykill.md` (`LykillBoundaryTests` plus the new pricing tests). The self-check walks a sample of them on the screen. |
| 10 | Rule message and "can't be calculated" can repeat | 2 | Both show: the rule message says what to change, and the one-line statement says why there is no number. Two reasons at once are both named in the statement. One message per failing rule code. |
| 11 | Engine-side criteria, unmeasured timings | 2 | The rate and fee table choices are checked through engine tests and the figures they put on screen. Typing pause: 600 ms. Highlight: 2 seconds. |
| 12 | How car age is counted is not stated | 2 | For human decision (below). The field takes whole years, the only unit the contract has. |
| 13 | Combined years can round onto the limit | 2 | Car-age messages state the limit and what to change, not the computed total. |
| 14 | Slider definitions incomplete | 2 | Down payment slider steps of 10.000 kr., term slider steps of 1 month. A typed value off the step keeps its exact value, and the slider sits at the nearest step. With a price under 150.000 kr. the down payment slider is disabled at its minimum (since 2026-11-26: whenever the engine gives it no top end, US-6 AC6). |
| 15 | Criteria not in Given/When/Then | 2 | For human decision (below). Not rewritten here, because the story file defines correct. |

Needs user test, from the review: whether a muted payment reads as "not an offer". Whether a
typed value with its slider parked at the end looks like a mismatch. Whether "amount saved"
on a small V2 or V3 loan looks like a fault. Whether hand-checkers distrust total interest (P5
uses the payment before it is rounded to whole krónur). Whether the brief highlight is noticed.

## Rule plan

Written before the screen was built. The design aim from the request: the user should feel
trust, clarity, calm, control and that they are taken seriously. Every rule below is read
through that aim.

| ID | How this screen satisfies it, or why it doesn't apply |
|---|---|
| N1 / S3 | Every change recalculates at once: sliders and choices immediately, typing after a 600 ms pause or on leaving the field. The payment area always says which of three states it is in: available ("Stenst lánareglur Lykils"), not on these terms (muted, labelled), or cannot be calculated (with the reason). Feedback is modest for frequent actions (numbers change in place). It is substantial for the rare system-made change: the down payment field is highlighted for 2 seconds and a note says why. On a narrow screen a compact payment bar stays at the bottom while the inputs scroll (removed 2026-11-26: see that change). |
| N2 | Icelandic throughout, in the lender's vocabulary (kaupverð, útborgun, lánsfjárhæð, fjármögnunarhlutfall, lántökugjald, vextir), kr. and %, terms in months. Icelandic number format, whole krónur. Inputs are ordered the way a buyer thinks: the car (type, new or used, age, price), then the financing (down payment, term). No rule IDs, field names or codes anywhere. |
| N3 / S6 / S7 | Nothing is committed and nothing is destructive. Every input is changed back the way it was changed. Switching new → used → new restores the car age. A down payment cut by a lower price comes back when the price rises (human decision). A typed value outside a slider's range is kept, and the term marker never caps the slider. The only change the screen makes on its own is that down payment cut, and the screen says so. Undo/redo: not applicable, because there is no committed action to undo. |
| N4 / S1 | One name per figure, used in the figures list and in every message ("fjármögnunarhlutfall", US-5 AC5). The three slider fields are one component, so they look and behave the same. The two choices are one component. Same number format everywhere. Native radio groups and range inputs, so keyboard behaviour follows the platform. |
| N5 / S5 | Fields accept digits only, and only as many as the engine's input bounds need. Sliders are bounded. The down payment cannot stay above the price. The term marker shows the longest allowed term before the user crosses it. Out-of-range values are kept, never corrected silently. |
| N6 / S8 | All inputs and all figures are on one screen at once. Slider ends are labelled, the down payment shows its percentage beside it, and the marker labels the longest term. Messages repeat the limit, so the user never has to remember it from elsewhere. |
| N7 / S2 | Sliders for exploring, typed fields for an exact number (the accelerator), arrow and Page keys on sliders. Universal usability: layout from 320 px up, every control reachable and operable by keyboard with a visible focus ring, labels tied to inputs, results in a polite live region, touch targets at least 44 px, AA contrast, reduced motion respected. Languages: Icelandic only, as the stories require. |
| N8 | One emphasised number (the payment). The figures are a quiet list. Messages appear only when a rule fails. No decoration, no marketing copy. One short footnote says what the numbers are based on and that they are not a loan offer. |
| N9 | Each message says what is wrong, the limit, and what to change, in plain Icelandic (US-5 AC3). "Can't be calculated" always says why. |
| N10 | No separate help: labels and the hints on the two fields that need one (car age in whole years, down payment as a share of the price) carry it. The footnote says where the numbers come from. |
| S4 | Each change ends with a clear result state, so the user knows when the loan works: "Stenst lánareglur Lykils", or the reasons it does not. |

### Layout and tone

The vehicle type and new-or-used choices sit above the cards as two sets of pill buttons
(since 2026-11-15). Below them, the inputs on the left in one card: car age (used cars only)
and price, then the financing (down payment, term). Results on the right, sticky while the
inputs scroll (no longer sticky since the one-card change, 2026-11-26: see that change). The
monthly payment is the one large number, with total interest beneath it and a plain status
line. Below that come the messages, only when a rule fails, and then the figures as a quiet
list.

The palette follows the colour brief (below): off-white surfaces and slate text, one deep blue
for every control, the selected state and focus, and warm teal only on the available monthly
payment.
A loan that is not on these terms gets amber, not red: the screen informs rather than scolds.
Red is kept for a value the engine cannot evaluate at all. The type is the system font with
tabular figures, so numbers do not jitter as they change. There is no imagery, no marketing
copy and no exclamation marks. One footnote says what the numbers rest on and that they are
not a loan offer. That honesty is what earns trust.

The only decisions the UI makes are which engine fact to show and how to word it: a figure
or "—", one of three payment states from the result's nulls and `IsAccepted`, one message per
failed rule code. It computes no figure.

### Change: colours and a dark mode (2026-11-02)

Requested: colours that carry trust, clarity, calm, control and being taken seriously, and a
dark mode. Rules this change touches:

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | The theme switches at once when chosen, and the toggle shows its state (`aria-pressed`, filled when dark is on). |
| N3 / S6 / S7 | The visitor decides. The page follows the system setting until they choose; the choice is remembered in their browser, and choosing the theme the system gives forgets it, so the same toggle is the way back to following the system. A theme that differs from the system stays until the visitor changes it; once they are back on the system's theme, the page follows the system again. |
| N4 / S1 | One set of colour tokens with the same meaning in both themes: teal for controls and focus (since the colour brief, deep blue; teal now marks only the payment), green for "stenst", amber for "not on these terms" and limits, red only for a value the engine cannot evaluate. |
| N8 | Dark is deep slate, not black, and the accent is lifted only enough to keep its contrast. Nothing new competes with the payment. |
| S2 / N7 | Every text colour is WCAG AA (4.5:1) on every background it sits on, and control edges and focus are 3:1 or more, in both themes; computed, not eyeballed. The light theme's text-field border was about 1.6:1 and is now 3:1. Native controls follow the theme (`color-scheme`). |
| N2, N5, N6, N9, N10, S4, S5, S8 | Not changed by colour alone. |

### Change: the colour brief (2026-11-02)

The requester set the palette: a deep blue main colour (#1E4D8C) for trust; off-white
backgrounds (#F7F9FB) and slate text (#1F2933) for calm; one warm teal accent (#0F8B8D) used
only for what to look at, the monthly payment; sliders and inputs in the main colour with
clear focus and hover states for control; no gradients, neon or playful colours, with status
colours only for meaning; and a dark mode on slate (#121820) with lighter versions of the same
blue and teal.

| ID | How the change satisfies it |
|---|---|
| N8 | One accent with one job: teal marks the monthly payment when the loan is available, nothing else. Every other element is neutral or the main blue. |
| N4 / S1 | Main blue means "a control you work" in both themes; green, amber and red keep the meanings set above. |
| N1 / S3 | Every control answers the pointer: text fields take a blue border on hover, slider thumbs a soft blue halo on hover and fill while dragged, choices a blue tint, the toggle a blue border. Focus stays the solid outline. |
| S2 / N7 | All text pairs are AA and control edges 3:1 in both themes, computed. The teal payment in light is 4.04:1, which meets AA for large text only, so teal is used on the payment's large bold figure and nowhere smaller. |
| N2, N3, N5, N6, N9, N10, S4–S8 | Not changed by colour. |

### Change: less scrolling, and a softer, warmer light theme (2026-11-10)

Requested: the screen should be seen with as little scrolling as possible, using a screenshot of
Lykill's own calculator as support (fields with the slider on their lower edge, the choice in one
compact row, everything in one view), while following these rules. The results panel on the right
stays as it is, by the requester's choice; it changes only where a rule needs it. The light theme
becomes softer and warmer without losing trust, clarity, calm, control and being taken seriously.

The screenshot is support for density only. Its "see more" fold is not used, because US-2 AC1 has
every figure always on screen, and its apply button is out of scope.

Measured before the change, with the starting values: on a 1366 × 657 viewport (a 1366 × 768
laptop) the page is 1.275 px tall and the inputs end at 1.166 px, so the last slider is 500 px
below the fold. On a 390 px phone the page is 2.246 px.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | On a laptop the inputs and the payment are in view together, so the effect of every change is seen without scrolling. Feedback itself is unchanged. |
| N2 | Same words, same order: the car, then the financing. |
| N3 / S6 / S7 | Nothing in a field changes height while its slider is dragged, and a notice coming or going moves nothing below it: the hint sits under the label in the row's own height, its line kept while empty; the refusal or notice has one fixed-height line below the slider, beside the end labels (its own fixed line on narrow cards). The term slider still reserves its marker space. |
| N4 / S1 | The two choices take the same shape as the fields: the label on the left, the options on the right. All slider fields share the new arrangement through the one component. |
| N5 / S5 | Not changed. |
| N6 / S8 | Inputs and results are visible together on a laptop. Slider ends, the down payment's share and the marker stay visible. No figure is folded away. |
| N7 / S2 | Touch targets stay 44 px; no text is smaller than before. On narrow screens the page reserves room under the footer for the payment bar, and scrolling keeps a focused control clear of it, so neither the footnote nor a focused control hides under the bar (the review of 2026-11-10 found both). Every light-theme pair recomputed: text 4.5:1 or more, control edges 3:1 or more. |
| N8 | One card for the inputs instead of two, less empty space, nothing added. Warmer neutrals, the same single teal accent on the payment, the same deep blue for controls. |
| N9, N10, S4 | Not changed. |

Light palette (the colour brief's off-white #F7F9FB and slate #1F2933 become warm equivalents;
the deep blue #1E4D8C and the teal #0F8B8D stay): page #F6F3EE, surface #FDFBF8, subtle surface
#F1ECE5, borders #E6E0D7 and #8B8275, text #272623, muted #545049, quiet #635E56, softer warm
shadows. Dark mode is not changed.

### Change: vehicle choices above the cards, and a lighter page (2026-11-14–15)

Requested one step at a time, and each step was the requester's decision:
- move the vehicle type and new-or-used choices above the cards, and drop their labels ("Tegund
  bíls", "Nýr eða notaður") and the "Bíllinn" heading;
- make the options rounded buttons, with no box around each set;
- on wide screens, line the new-or-used set up with the right edge of the results card; on
  narrow screens, put it on the type row, also flush right;
- put the instruction under the question at every width;
- remove the header's brand text, then its banner, keeping the theme toggle;
- add the thousands dots while the user types;
- hide the "Það sem þarf að breytast" heading above the rule messages.

What the screen does now:
- **Choices.** Above the cards are the three vehicle types, then Nýr / Notaður. Each option is a
  pill: 44 px tall, fully rounded, with a thin border and regular text. The selected pill has a
  blue border, a light blue fill and semibold blue text; in high contrast it gets a thick
  Highlight ring. Hovering an unselected pill turns its border blue (until
  now it was a blue tint, colour brief N1/S3).
- **Choice layout.** Above 860 px the two sets follow the cards' columns, and Nýr / Notaður ends
  flush with the results card's right edge. At 860 px and below they share one line, Nýr /
  Notaður flush right, and the pair wraps together when the line is too short.
- **Choice names.** Each set is still a native radio group. Its name stays as a visually hidden
  legend.
- **Input card.** Car age (used cars only) and purchase price come first, with no heading, then
  "Fjármögnun" with the down payment and the term.
- **Top of the page.** The question, with the instruction on its own line under it. There is no
  header banner and no brand text; the theme toggle sits top right on the page background.
- **Typing.** Price and down payment get their thousands dots as the user types, and the caret
  stays after the same digit. The term field takes up to four digits (the engine's 1.200-month
  bound), so a term of 1.000 or more is grouped too, while typing and after leaving the field.
  Car age never reaches four digits.
- **Rule messages.** They sit in their box with no visible heading. The heading stays as
  visually hidden text that names the region.
- **Fee rate.** It shows every decimal it has: 1,125% for an electric car on 36–47 months, where
  it showed 1,13% (Language 6, US-2 AC1; found in code review on 2026-11-15).

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | The selected type and condition read at a glance: filled, blue-edged and semibold against regular text. A typed amount shows its grouping as it is typed, so 5.000.000 and 500.000 can be told apart before the field is left. |
| N2 | The reading order is unchanged: the car (type, new or used, age, price), then the financing. The options name the choice in the user's own words ("Bensín eða dísil", "Notaður"), which is why the labels could go. Whether that holds for real people is for user test (below). |
| N3 / S6 / S7 | The dots are the only text the screen changes while a field has focus. The digits, and so the value, are only ever the user's (US-6 AC13), and the caret stays after the digit just typed. Every pill is as wide as its semibold label from the start, so selecting one never widens it or rewraps the row (review round 1). |
| N4 / S1 | The two choices are still one component, and the pills share the theme toggle's shape and hover. Two places no longer match: the choices no longer share the fields' label-left shape (the 2026-11-10 N4/S1 row no longer holds), and the card's first group has no heading while the second keeps "Fjármögnun" (for human decision, below). |
| N5 / S5 | In the krónur fields a typed dot still gets "Punktarnir bætast við sjálfkrafa.", which is now literally what happens. In the term and car age a typed dot means a decimal point, so it gets "Aðeins heilar tölur, án kommu." (review round 1; the term used to get the dots note). |
| N6 / S8 | Every input and figure is still on one screen. The choices' names are no longer visible, but their options are (for user test). |
| N7 / S2 | Pills are 44 px tall. Below 420 px the type options no longer stack (the 2026-11-02 fix); they wrap as pills instead. The hidden legends keep each group named for assistive technology. |
| N8 | Less chrome: no banner, no brand line, no labels on the choices and no heading over the messages. Nothing was added. |
| N9 | Each message still says what is wrong, the limit and what to change; only the heading above them is hidden. |
| N10, S4 | Not changed. The footnote still says what the numbers rest on. |

Needs user test, from this change:
- whether people read the unlabelled first row as the car's fuel type, and the second as new or
  used;
- whether, with no header, people know the figures are Lykill's before they reach the status
  line or the footnote;
- whether Nýr / Notaður, flush right and apart from the types, is seen as part of the same set of
  questions. On wide screens it sits above the results column while the car age it reveals is
  in the input card; at 860 px and below, once the row wraps, the gap between the two sets is
  the same as between pills in a set (review round 1);
- whether a petrol, hybrid or used-car buyer who misses the unlabelled pills reads off the
  starting payment, which is electric and new, the lowest rate and fee (review round 1);
- whether, when a loan is declined, people take the refusal as Lykill's: neither the badge nor
  the messages name Lykill, only the footnote does (review round 1);
- whether, in the light theme, a hovered pill (blue border) is mistaken for the selected one,
  whose soft fill is faint on the page background (review round 1);
- whether, with no visible heading, the amber messages after the "can't calculate" reasons are
  read as what to change rather than as more reasons (review round 1).

### Change: the down payment's share stays, and no headings in the card (2026-11-15)

Owner decisions on the findings left by the vehicle choices change:
- **Contract gap 2:** the share is kept when there are no `LoanFigures`. The engine gained
  `CalculateLoanFigures(purchasePrice, downPayment)`, and the screen reads "x% af kaupverði" from
  it whenever the price and down payment are filled in, whatever the other fields hold. At a down
  payment equal to the price it reads "100,0% af kaupverði" (owner decision); above the price, or
  with the price empty, there is no share.
- **Headings:** "Fjármögnun" is removed too, so neither group in the card has a heading. The line
  between the groups stays. The 2026-11-14–15 "Input card" line and its N4/S1 row above no longer
  describe the screen on this point; they are recorded here, not rewritten.
- **US-6 AC13:** the dots added while typing do not change the value ("It's the same value"), so
  AC13 is met.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | The share answers every change of the price or down payment, including while the car age or term is empty, so the down payment's effect is seen before the loan can be priced. |
| N3 / S6 / S7 | The share's line is reserved under the label, so it coming or going moves nothing. |
| N4 / S1 | The card's two groups now match: neither has a heading, and one divider line separates the car from the financing. |
| N6 / S8 | The share no longer vanishes when the user switches to a used car, so they need not remember it while entering the age. |
| N8 | One heading fewer; nothing added. |
| N2, N5, N7 / S2, N9, N10, S4, S5 | Not changed. The share keeps its words and format, and stays the hint describing both the field and its slider. |

Needs user test, from review round 1: whether people see a contradiction between the share
beside the down payment and the "—" the waiting results show for the financing ratio and loan
amount while the car age or term is empty.

### Change: a share for an empty down payment, and Nýr / Notaður beside the last type (2026-11-15)

Requested by the owner, with both details chosen by them:
- **Empty down payment.** The share shows "0,0% af kaupverði", as a typed 0 does. The screen
  asks `CalculateLoanFigures` for a down payment of 0 while the field is empty; the results still
  ask for the down payment.
- **Nýr / Notaður below 860 px.** When the vehicle types wrap and "Rafmagn eða vetni" starts a
  line, Nýr / Notaður sits on that line, flush right, instead of a line below. Where the types
  fit on one line and Nýr / Notaður does not (about 560–700 px), it keeps its own line, flush
  right, as before.

How: below 860 px the type set's fieldset and its option row are `display: contents`, so the type
pills flow in the shared row themselves. Nýr / Notaður stays one box, so the pair never splits. On
a shared line it keeps a gap of at least 1rem from the types, twice the gap between pills of one
set. Below 440 px every pill's side padding drops from 1.1rem to 0.75rem, so the pair fits beside
"Rafmagn eða vetni" on 375–430 px phones. The 2026-11-14–15 "Choice layout" line no longer
describes the screen on this point; it is recorded here, not rewritten.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | Every down payment state now shows its share, so emptying the field shows at once what it means for the share. |
| N2 | Same words. The order is unchanged: the types, then new or used. |
| N3 / S6 / S7 | The share's line was already reserved, so it showing for an empty field moves nothing. Pills keep their selected width from the start, so selecting one never rewraps the line, now shared by both sets. |
| N4 / S1 | The two sets keep one pill shape. On a shared line the wider gap keeps the sets apart, and each set still shows one selected pill. |
| N5 / S5 | Not changed. |
| N6 / S8 | On phones the choices take one line fewer, so more of the card is in view with them. |
| N7 / S2 | Pills stay 44 px tall, and the narrowest, "Nýr", is about 53 px wide. Both sets are still native radio groups named by their hidden legends: checked in Edge's accessibility tree at 390 px, where the type set's fieldset is `display: contents`. Arrow keys still move within a set. |
| N8 | Nothing added; one row fewer on phones. |
| N9, N10, S4 | Not changed. |

Needs user test, from this change:
- whether "0,0% af kaupverði" under an empty field reads as "no down payment" or as a fault;
- whether, on a phone, Nýr / Notaður beside "Rafmagn eða vetni" is read as a separate question,
  not as two more vehicle types. In the starting state on a 375–520 px phone both selected pills
  ("Rafmagn eða vetni" and "Nýr") share line 2 and line 1 has none, so the test should include
  whether that line reads as one group with two selections (review round 1);
- on an iPhone (Safari, San Francisco): that the pair sits beside "Rafmagn eða vetni" as measured
  in Edge, and the type pills flow in the line (review round 1).

### Change: the term message after fee schedule no. 95 (2026-11-22)

Lykill's fee schedule no. 95 prices the origination fee from 1 month (`lykill.md` §6, FR1 1–23),
so the engine's fee gap for the term is now 1–84, while T4 still declines terms under 6 months.
The message built from both ends of the gap would read "1 til 84 mánaða", which is false: Lykill
does not lend for 1–5 months. The owner chose the story's new wording, "loans are offered for at
most 84 months" (US-5 AC8). The message uses only the gap's maximum. It neither hardcodes 6 nor
joins T4 to the gap on the screen, since that would be loan logic in the UI.

- **Over 84 months:** "Ekki er hægt að reikna mánaðarlega greiðslu" with "Lykill veitir lán til að
  hámarki 84 mánaða." The T1–T3 term message shows beside it, as before.
- **1–5 months** (typed; the slider starts at 6): the fee rate, fee, amount saved, financed amount,
  payment and total interest now have numbers instead of "—". They show muted with the T4 message
  (AC7), like any other loan a rule declines.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | Not changed: the payment area still says which of its three states it is in. |
| N2 | Plain Icelandic in the lender's words, a limit in months, no codes. |
| N3 / S6 / S7 | Not changed. |
| N4 / S1 | The fee-gap message keeps the shape of the rate-gap message beside it: "Lykill …" and the limit. A 1–5 month term now behaves like every other declined loan: muted figures and a rule message. |
| N5 / S5 | Not changed. The slider still runs 6–84. |
| N6 / S8 | The message still states the limit, so nothing has to be remembered. |
| N7 / S2, N8, N10, S4 | Not changed. |
| N9 | The message states the limit that was crossed and so what to change (a shorter term). It no longer states a lower limit the schedule does not have. The minimum term is T4's message, shown when it applies. |

### Change: the principal and the registration fee (2026-11-22)

The owner compared the screen with Lykill's own calculator: Lykill's principal ("Höfuðstóll
láns") is the loan amount plus the origination fee plus the 1.500 kr. registration fee, the fee
for registering the loan contract, which makes it legally valid (`lykill.md` RF1). By owner
decision the engine now does the same, and the contract reports `RegistrationFee` and
`Principal` in place of `FinancedAmount`. The monthly payment stays without Lykill's payment fee
per instalment (greiðslugjald), and the screen says so (US-2 AC7).

- **Figures list.** A "Þinglýsingargjald" row follows the origination-fee rows. The last row is
  "Höfuðstóll (lánsfjárhæð með lántökugjaldi og þinglýsingargjaldi)", in the owner's words. Its
  value comes from `Principal`; the screen adds nothing.
- **No loan** (down payment covers the price): both rows show "—", like every loan figure
  (US-2 AC5). **Past 84 months:** the principal shows "—" and the registration fee still shows
  1.500 kr., since its price does not depend on the term (US-2 AC6). Both follow settlement 3:
  "—" means the lender has no price for that figure.
- **Payment fee.** Under the payment amount, in the full results only, a quiet line: "Án
  greiðslugjalds á hverjum gjalddaga." It uses the fee schedule's own phrase ("Greiðslugjald á
  hverjum gjalddaga"), and shows only when there is a payment number. It gives no amount: the
  contract carries none, and the UI may not hold a lender's price. The compact bar stays as it
  is.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | Not changed: both new rows update with every evaluation, like the rest of the list. |
| N2 | Lykill's own words: "Höfuðstóll" as in Lykill's calculator, "þinglýsingargjald" and "greiðslugjald á hverjum gjalddaga" as in its fee schedule. The parenthesis says what the principal is made of, so no one has to know the term. |
| N3 / S6 / S7 | Not changed. |
| N4 / S1 | The row "Þinglýsingargjald" and the word in the principal's label are the same fee in the same words, as are "Lántökugjald" and "lántökugjaldi". The new rows look like every other row. |
| N5 / S5 | Not changed. |
| N6 / S8 | The principal's parts are named in its label and listed above it, so nothing has to be remembered or worked out. The payment note sits next to the number it qualifies, not in the footer. |
| N7 / S2 | Not changed. The long label wraps; its value never does (the 2026-11-02 rule). Checked at 320 and 390 px. |
| N8 | One row and one short line added, both quiet. The payment stays the one emphasised number. |
| N9, N10, S4 | Not changed. The registration fee needs no help text: its name is the one on Lykill's fee schedule. |

Needs user test, from this change:
- whether people tell the loan amount from the principal, and which they take as what they borrow;
- whether the principal's long label is read on a phone, or crowds the list;
- whether "Án greiðslugjalds á hverjum gjalddaga" without an amount lets people judge what leaves
  their account each month.

### Change: the payment fee in the monthly payment (2026-11-22)

By owner decision the monthly payment now includes Lykill's payment fee per instalment by direct
debit (greiðslugjald, 120 kr., `lykill.md` P6), as Lykill's own calculator does; the contract
reports it as `PaymentFee`. This replaces the earlier note "Án greiðslugjalds á hverjum
gjalddaga." from the change above. Total interest is unchanged: it counts the annuity alone (P5).

- **The note** under the payment amount now reads "Með greiðslugjaldi, 120 kr. á hverjum gjalddaga
  (beingreiðsla)." The amount is the engine's `PaymentFee`, formatted like every other amount; the
  screen holds no fee of its own. It shows whenever a payment number does (US-2 AC7), and turns
  quiet with a muted payment (US-5 AC7). With no payment there is no note.
- **The compact bar** on narrow screens shows the payment too, so it carries a short form, "Með
  120 kr. greiðslugjaldi", on its own line across the bar (review round 1, US-2 AC7). Below 360 px
  the bar's status already wraps, so with this line the bar is 6.56rem tall; the room kept under
  the page grows from 5.5rem to 6.75rem there, so the bar never covers the footnote or a focused
  control (S2).

| ID | How the change satisfies it |
|---|---|
| N2 | The fee schedule's own words: "greiðslugjald", "á hverjum gjalddaga", "beingreiðsla". |
| N4 / S1 | In the results: same place, size and colour as the note it replaces. In the compact bar: the same statement in short form, the same quiet colour. Both are muted with the payment, as the total interest is. |
| N6 / S8 | The amount is beside the number it is part of, in the results and in the bar, so no one has to look it up. |
| N7 / S2 | The bar's line is 0.75rem, the size `.figure-note` already uses, in colours already checked at AA. It runs across the bar, so it keeps to one line at 320 px. The room kept under the page stays 5.5rem from 361 to 860 px, where the bar is 5.36rem, and grows to 6.75rem below 360 px, where it is 6.56rem, so the bar never covers the footnote or a focused control. |
| N8 | One short line in the results, as before, and one in the bar, which gains a line; the payment stays the one emphasised number. |
| N1 / S3, N3 / S6 / S7, N5 / S5, N9, N10, S4 | Not changed. |

### Change: narrower inputs beside the results, no payment bar, new slider ends, two texts (2026-11-26)

Requested by the owner (`tofix.txt`), and settled with them on 2026-11-26:
- the purchase price slider runs to 30.000.000 kr. (US-6 AC5);
- the down payment slider ends at 97% of the price (US-6 AC6). Owner decision: both of its ends
  come from the engine (`CalculateDownPaymentSliderEnds`), and so does whether it has a range
  (since 2026-12-06 the bottom end is `GetLenderLimits().MinimumDownPayment`, and the 97% top end
  is the screen's display logic, `CalculatorSliders`, asking the engine `IsValidPurchasePrice`);
- the sliders get narrower ("50%, steeper") so the results card stays beside the inputs. Owner
  decision: side by side down to about 600 px, stacked on phones;
- the compact payment bar at the bottom of narrow screens is removed;
- the instruction "Breyttu forsendunum og niðurstaðan uppfærist strax." is removed, and the
  figures heading "Það sem greiðslan byggir á" becomes "Sundurliðun mánaðargreiðslu". Nothing
  else in the texts changes.

What the screen does after the change:
- **Columns.** The input card is at most 22rem wide (it was 1.1 of 2.1 shares of 72rem, about
  35.5rem), and at most half the row on narrower windows; the results card takes the rest. 22rem
  rather than an exact half: it is the narrowest card in which a field's label, its hint ("x% af
  kaupverði") and its input box still share one row, so the fields do not grow taller. The input
  box is 10rem, enough for "29.100.000 kr.". The cards stack only below 600 px (was 860 px), and the
  repeated rule notes beside an input (S8) show only when they stack, as before.
- **Choices.** The vehicle types and Nýr / Notaður form one row at every width, Nýr / Notaður flush
  right, wrapping as it did below 860 px, because the narrower first column can no longer hold the
  three types.
- **Down payment slider.** Its ends and step come from the engine. With no top end (no price, a
  price input error, or a top end not above the bottom), it is disabled at its bottom end, which
  replaces the screen's own "price under 150.000 kr." check. A down payment above the top end is
  kept, and the slider sits at its top end, with no highlight (AC6, AC12).
- **No payment bar.** On a phone, the payment is at the top of the results card, below the inputs.

Older lines this change overrides are recorded here, not rewritten: the payment bar in the rule
plan's N1 / S3 line and in the 2026-11-10 change's N7 / S2 line (the room kept under the page), the
choice layout above and below 860 px in the 2026-11-14–15 change and its 2026-11-15 follow-up, and
the bar's payment-fee line in the 2026-11-22 changes. The cards now stack at 600 px, not 860 px.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | From 600 px up, the payment stays beside the inputs (sticky; no longer since the one-card change below), so every change shows its effect without scrolling, now also from 600 to 860 px, where it used to be below the inputs. Below 600 px there is no bar: the payment is out of view while the inputs are worked, and the repeated rule notes beside each input are the feedback there. That is the owner's choice (2026-11-26), made knowing this. |
| N2 | "Sundurliðun mánaðargreiðslu" is the owner's wording for the list of figures. The lender's words are unchanged everywhere else. |
| N3 / S6 / S7 | A down payment the user set is never changed by the new top end: it is kept, and only the slider parks at the end (AC6). Out-of-range typed values are kept as before. |
| N4 / S1 | All three sliders still use the one component and get the same narrower track. Both down payment ends come from one engine call, so the screen cannot disagree with itself about them. |
| N5 / S5 | Slider ends from the engine, and a slider with no range is disabled rather than inverted. The fields keep their digit limits. |
| N6 / S8 | Inputs and results are side by side from 600 px, so the figures no longer need to be remembered from a scrolled-away card on tablets. Slider end labels stay. |
| N7 / S2 | Touch targets stay 44 px. A shorter track makes each pixel worth more (the price slider is 582 steps on a track of about 270 px), so the typed fields and the arrow and Page keys stay the way to an exact number. Layout checked from 320 px up. The figures card narrows to about half the row from 600 to 860 px; its rows wrap rather than overflow. |
| N8 | The instruction line is gone, and so is the duplicate payment in the bar. Nothing is added. |
| N10 | Without the instruction, nothing says the results update live; they do so on the first change, and the payment sits beside the inputs from 600 px. |
| N9, S4 | Not changed. |

### Change: one card for inputs and results (2026-11-26)

Requested by the owner: the input card and the results card become one card. The inputs keep
their narrow column (at most 22rem, at most half the card) and the results the rest, split by a
quiet vertical line that runs the card's full height; stacked (600 px and below), the line runs
across. Since both columns now fill the card, the results are no longer sticky. No reviewer, by
the owner's request. Checked in screenshots at 1366, 601 and 600 px: one border, one shadow, the
line between the columns from top to bottom, and nothing else moved.

Older lines this change overrides (recorded 2026-12-06, after UX review, severity 1): "Results on
the right, sticky while the inputs scroll" in Layout and tone; the 2026-11-26 change's N1 / S3 line
("the payment stays beside the inputs (sticky)"); and that change's self-check N1 / S3, N6 / S8 line
("beside the inputs, sticky"). `app.css` has no sticky position. What holds now:

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | From 600 px up the payment is at the top of the results column, beside the inputs, and scrolls with the page. It stays in view while an input is worked only as long as that input and the top of the card fit in the window together. With the car-age row shown on a 1366 × 657 window, the owner checked by eye that the payment stays in view while the term slider is worked (2026-12-10). |

**Checked by the owner (2026-12-10):** on a 1366 × 657 viewport with a used car (the car-age row
shown), the monthly payment stays in view while the term slider is worked (N1 / S3).

## Acceptance criteria

Checked against the running screen (2026-11-02) by driving it through each state and reading
what it showed. "Engine" means the behaviour is proven by the engine tests, and the screen only
shows the result. Rows marked 2026-11-15 were updated from the code for the later change, not
re-driven on the screen. Rows marked 2026-11-22 were re-checked on the running screen that day,
by the self-checks of the term message change and of the principal and registration fee change.

| Criterion | How the built screen satisfies it |
|---|---|
| US-1 AC1 | Purchase price, down payment and term, each a typed field with a slider, with the term in months. |
| US-1 AC2 | The payment is the one large number at the top of the results, with only the payment-fee note under it, and total interest and the status line beside it (2026-11-22). |
| US-1 AC3 | Reference example (used V3, 5 years, 5.000.000, 1.000.000, 84 months) shows 69.624 kr. (2026-11-22, with the payment fee; from the engine, not re-driven on screen) |
| US-1 AC4 | The screen opens on V3, new, 5.000.000 kr., 1.000.000 kr., 60 months, already calculated (88.326 kr.; 2026-11-22, with the payment fee). The page is rendered with it, so there is no empty first frame. |
| US-1 AC5 | Starting state shows no rule message. Its loan passes every rule. |
| US-2 AC1 | Loan amount, financing ratio, interest rate, fee rate, fee amount, registration fee and principal are always listed (2026-11-22). Total interest sits under the payment. A figure the engine has no number for shows "—". |
| US-2 AC2 | "Sparnaður á lántökugjaldi" is shown for plug-in hybrid and electric/hydrogen. |
| US-2 AC3 | Not shown for petrol/diesel. |
| US-2 AC4 | Reference example shows 4.000.000 kr., 80,0%, 20,0% (beside the down payment), 10,95%, 1,60%, 64.000 kr., 64.000 kr., 1.500 kr., 4.065.500 kr., 69.624 kr. with the 120 kr. payment-fee note, and 1.772.872 kr. (2026-11-22; payment from the engine, not re-driven on screen) |
| US-2 AC5 | Down payment = price: "Þinglýsingargjald" and "Höfuðstóll …" show "—" with every loan figure (2026-11-22). |
| US-2 AC6 | Term 85: "Höfuðstóll …" shows "—", "Þinglýsingargjald" shows 1.500 kr. (2026-11-22). |
| US-2 AC7 | "Með greiðslugjaldi, 120 kr. á hverjum gjalddaga (beingreiðsla)." under the payment amount whenever there is one, quiet with a muted payment, none without a payment (2026-11-22). The compact bar's short copy went with the bar (2026-11-26). |
| US-3 AC1–2 | One radio group with exactly the three types, and one always selected, shown as pill buttons above the cards (2026-11-15). |
| US-3 AC3–5 | Engine: the rate table and fee discount per type (`LykillPricingTests`, `LykillPricingBoundaryTests`). The screen shows 10,95% / 1,60% for V3 and 11,65% / 2,20% for V2 on the reference loan. |
| US-3 AC6 | Changing the type re-evaluates at once. |
| US-4 AC1–2 | New/used choice, as pill buttons above the cards. Used shows "Aldur bílsins" in whole years, first in the input card (2026-11-15). |
| US-4 AC3 | New hides the field and sends no car age (2026-12-06; it sent 0 before), which the engine never checks for a new car. |
| US-4 AC4 | Used → new → used restores the age entered (checked with 7). |
| US-4 AC5 | Engine: T1–T3, C1–C2 (`LykillBoundaryTests`, `LykillLongestTermTests`). |
| US-5 AC1–2 | One message per failed rule code. A used car aged 8 at 85% over 84 months shows both the T3 and the C1 message. |
| US-5 AC3 | Each message gives the problem, the limit and the change to make. The T3 message is the story's example, in Icelandic. |
| US-5 AC4 | No rule IDs or codes appear anywhere. |
| US-5 AC5 | "Fjármögnunarhlutfall" in the figures and in every message. |
| US-5 AC6, AC9 | Messages and states are rebuilt from each evaluation, so a passing rule's message disappears and the normal state returns. |
| US-5 AC7 | The payment and total interest turn grey with the "Ekki í boði á þessum kjörum" badge, and the figures are muted with them. |
| US-5 AC8 | No number. "Ekki er hægt að reikna mánaðarlega greiðslu" with the reasons: no rate above 90%, loans for at most 84 months, no loan when the down payment covers the price. Both reasons show when both apply. A 1–5 month term is priced and falls under AC7 (2026-11-22). |
| US-6 AC1 | Price, down payment and term each have a slider and a typed field, kept in sync. |
| US-6 AC2 | Sliders and choices re-evaluate on every movement, with no button. |
| US-6 AC3 | Typing re-evaluates after a 600 ms pause or on leaving the field. |
| US-6 AC4 | The down payment shows in kr. and as "x% af kaupverði" (engine's figure). Since 2026-11-15 the share stays while another field is empty or has an error, and reads 100,0% at a down payment equal to the price (checked on the running screen). With the field empty it reads 0,0%, as a typed 0 does (owner decision, 2026-11-15). |
| US-6 AC5–7 | Price from the engine's lowest purchase price, 900.000, to 30.000.000 in 50.000 steps (2026-11-26; bottom end from the engine since 2026-12-06). Down payment from 150.000 (the engine's lowest minimum down payment) to 97% of the price rounded down to a 10.000 step, 4.850.000 at the starting price; disabled at 150.000 when the engine says the price is not valid or the top end is not above 150.000 (2026-12-06); a down payment above the top end is kept and the thumb parks at the end (2026-11-26). Term 6–84, from the engine's lender limits since 2026-12-06. |
| US-6 AC8–9 | Marker "Hámark 48 mán." at the longest allowed term when it is below 84. The slider moves past it freely; the fill turns amber past the marker and the rule message appears. |
| US-6 AC10 | Nothing but the user changes the term. |
| US-6 AC11 | Only digits can be typed; in the krónur fields the thousands dots are added as the user types (2026-11-15). A paste keeps the digits before a decimal comma, and the fields take no more digits than the engine's bounds need. |
| US-6 AC12 | Typed 3 months: kept, slider at 6, T4 message. Typed 100.000 kr. down: kept, A2 message. Typed 35.000.000 kr.: kept, slider at its 30.000.000 end. At 5.050.000 kr., a typed 4.895.000 kr. down: kept, slider at its 4.890.000 end (2026-11-26). |
| US-6 AC13 | The number in a field is never changed while it has focus. Only the thousands dots are added as the user types, with the caret kept after the same digit (2026-11-15). A typed price of "4" left the down payment at 1.000.000 during the pause. The owner settled on 2026-11-15 that the dots do not change the value, so they meet AC13. |
| US-6 AC14 | Price slider to 900.000: the down payment drops to 900.000 and is highlighted, with a note. Price back to 5.000.000: it returns to 1.000.000, also with a note (human decision). |
| US-6 AC15 | A typed 6.000.000 kr. down payment on 5.000.000 shows "no loan" while in the field, and comes down to 5.000.000, highlighted, on leaving it. |

## Findings applied

None yet: `docs/ux-findings.md` has no entries.

## Self-check

2026-11-02, against the screen as built: every rule ID, then every criterion above, on desktop
(1280 px) and phone (375 px) widths. Fixed before review:

| Rule | What was wrong | What changed |
|---|---|---|
| N8 / S1 | Every slider had a sliver of amber at its right end, even with no marker. | The shaded "past the limit" track only appears on a slider with a marker. |
| N1 / N6 | Past the marker, the track looked the same as an allowed term. | The fill turns amber from the marker on. |
| N9 | An empty car age read as an error ("Ekki er hægt að reikna…"). | A missing input has its own calm state that just asks for the value. |
| S2 | At 375 px "Tengiltvinnbíll" filled its segment edge to edge, and narrower phones would overflow it. | Below 420 px the three vehicle types stack. |
| N8 | "Lánsfjárhæð með lántökugjaldi" pushed "kr." onto its own line on a phone. | Figure values never wrap. |
| N2 | Messages ending in an amount read "kr..". | The amount's own full stop ends the sentence. |
| N5 / S7 | Typing before the page went live was overwritten when it did, which once turned a typed 100.000 into 100. | Fields, sliders and choices take no input until the page is live, a fraction of a second after it appears. A value can no longer change silently. |
| — | An Icelandic singular month rule was logic in the UI with no test. | Removed: every term Lykill's rules name takes the plural. |

### Self-check: colours and dark mode (2026-11-02)

Checked both themes on the running screen at 1280 and 375 px (start, declined, no payment), and
computed every colour pair. The theme follows the system setting with no saved choice, the
toggle overrides it, and the choice survives a reload. Every text pair is 4.5:1 or more in both
themes: the lowest is quiet text on the page background, 5.07 light and 7.05 dark. Control
edges and focus are 3:1 or more.

| Rule | What was wrong | What changed |
|---|---|---|
| S2 / N7 | In the light theme, a text field's border was about 1.6:1 against white, below the 3:1 a control edge needs. | Border darkened to 3.14:1. |
| S1 / N4 | Shadows and the reconnect overlay used fixed colours that would not follow a theme. | They use theme tokens. |

### Self-check: the colour brief (2026-11-02)

Both themes checked on the running screen (start, declined, no payment; 1280 and 375 px), and
every colour pair computed. The lowest text pair is quiet text on the page, 5.40 light and 6.69
dark. The teal payment is 4.04 light (large bold figure only) and 7.14 dark. Control edges are
3.08 light and 3.06 dark. Teal appears only on the available payment; muted, it turns grey.
Nothing needed fixing.

### Self-check: less scrolling, warmer light theme (2026-11-10)

Driven on the running screen (start, used car declined with both messages and the marker, a
price at the slider's end, a term of 3 with no payment; light and dark; 1366 and 390 px) and
measured at six viewports. Inputs and results now end at about 730 px on a desktop, from 1.166
and 798 px. Scrolling with the starting values: 1366 × 657 from 618 to 166 px (the footnote is
most of it), 1440 × 789 from 486 to 34 px, 1920 × 945 none. A used car adds the car-age row, so
its state scrolls a little more; the results stay in view while it does. The phone page is
about 300 px shorter.

Every light pair computed: lowest text pair is quiet text on the subtle surface, 5.47:1; control
edges 3.22:1 or more; the teal payment 3.99:1, large bold figure only, as before.

| Rule | What was checked | Result |
|---|---|---|
| S7 / N3 | Content above each slider while dragging | Within a field nothing changes height: the hint's line is kept while empty, the line below the slider has a fixed height. The term slider keeps its marker space. (On narrow screens a rule message repeated after the down payment slider still moves the term slider below it, as accepted in round 2 of 2026-11-02.) |
| S2 / N7 | The payment bar on narrow screens | Scrolled to the bottom at 390 px, the footnote ends 63 px above the bar. Tabbing through every control at 360, 375, 390, 414 and 768 px, none ends under the bar. Both were found in the review of 2026-11-10 and are fixed by room under the page and scroll padding. |
| S2 / N7 | Targets and text | Fields, choice options and slider bands stay 44 px; no text got smaller. |
| N6 / S8, US-2 AC1 | Figures and hints | Every figure still listed; slider ends, the down payment's share and the marker still shown. |
| S1 / N4 | Choices beside fields | Label left of the options where the card is wide enough (from 31rem), above them where it is not, as the field rows wrap. |

After round 1 the line under each slider was checked on the running screen at 1366, 390 and 320 px:
a down payment cut, its notice expiring after 5 s, and the down payment coming back. No slider
moved for a notice, the share stayed beside it, and the refusal's live region stays rendered.

The type options wrap to two lines on a laptop ("Bensín eða dísil", "Rafmagn eða vetni"); they
stay 44 px or more and readable, so this was left.

### Self-check: vehicle choices above the cards (2026-11-15)

Checked against the code, not on the running screen. The app was not driven through its states
for this change, and no colour pair was recomputed: the pills reuse the existing tokens (the
strong border at rest, the main blue when selected or hovered, the soft blue fill when
selected).

| Rule | What was checked | Result |
|---|---|---|
| S2 / N7 | Pill height and wrapping | 2.75rem (44 px) minimum. The options wrap, and at 860 px and below the condition pair wraps as one, flush right. |
| N4 / S1 | Older claims in this plan against the screen | Two no longer describe it: the 2026-11-10 row saying the choices share the fields' label-left shape, and the 2026-11-02 fix that stacks the types below 420 px. They are recorded here, not rewritten. |
| US-2 AC1, Language 6 | Fee rate format | Fixed: the rate shows all its decimals (1,125%, not 1,13%). |
| — | CSS left without effect | `.choice .field-label` and its `@container (min-width: 31rem)` float, `.choice + .field`, the 420 px `.choice-options--many` stacking rule and the `--options` property no longer matched anything or did anything. Removed after review round 1, with the class and style that fed them. |

After review round 1 (2026-11-15), on the running screen in headless Edge:
- **Pill widths.** For each window width, every pill was selected in turn while each pill's
  width, the number of pill rows and the cards' top edge were measured.
  - Windows Edge maps Segoe UI 500 and 600 to the same face, so the pills never changed width
    there. The finding shows with a font whose 500 and 600 differ.
  - With Arial forced, the measurement ran at 1366, 1024, 860, 760, 700, 640, 600, 560 and
    520 px, which covers one, two and three pill rows. Before the fix, every selection changed
    the pill widths ("Tengiltvinnbíll" 133 to 144 px). After it, nothing changed at any width.
  - Headless Edge does not lay out windows narrower than about 500 px, so phone widths were not
    measured. The fix does not depend on width.
- **Look.** Screenshots at 1366 px show the pills as before, labels centred.
- **Term dot note.** Checked from the code, not typed on the screen.

After review round 2, with the same measurement in three modes: the page as served, Arial forced,
and the stylesheet's forced-colors rules applied as if high contrast were on. At 1366, 1024, 860,
700, 560 and 520 px, no selection changed a pill's width or height, the pill rows or the cards'
top edge, in any mode. Every resting pill now computes weight 400 and every selected one 600.
Before the ring, the high-contrast 3 px border made a selected pill 1 px wider even with the
padding reduced to match, because the 1.5 px resting border is drawn as 1 px at this zoom.
Screenshots show the regular and semibold labels clearly apart, and the ring at the pill's own
size.

### Self-check: the down payment's share and no headings (2026-11-15)

Driven on the running screen in headless Edge (1366 px, the system's dark theme), reading the
share, the field's `aria-describedby` and the card's headings in each state:

| State | Share under "Útborgun" |
|---|---|
| Start (5.000.000, 1.000.000, 60 months) | 20,0% af kaupverði |
| Used, car age empty | 20,0% af kaupverði (it vanished here before) |
| Used, age 5, term empty | 20,0% af kaupverði (it vanished here before) |
| Down payment typed to 5.000.000 | 100,0% af kaupverði, beside "Útborgunin nær yfir allt kaupverðið…" |
| 6.000.000 typed, still in the field | none |
| After leaving it, cut to 5.000.000 | 100,0% af kaupverði |
| Price emptied | none |

When the share is empty, the field and slider are described by nothing, and when it shows, by the
hint. The card has only its visually hidden "Forsendur" heading. Screenshots at 1366 and 390 px
show the divider line between price and down payment, with even spacing above and below it.
Nothing needed fixing.

### Self-check: empty down payment and Nýr / Notaður beside the last type (2026-11-15)

Driven on the running screen in headless Edge (Segoe UI). Down payment: typed 149.000, 100.000, 1
and 0, then emptied; the share read 2,9%, 2,0%, 0,0%, 0,0% and, empty, 0,0%, both while in the field
and after leaving it.

Pill positions measured with phone emulation (overlay scrollbars) and desktop widths:

| Width | Line 1 | Line 2 | Line 3 |
|---|---|---|---|
| 760–860 px | three types, Nýr / Notaður | | |
| 560–700 px | three types | Nýr / Notaður, flush right | |
| 375–520 px | Bensín, Tengiltvinnbíll | Rafmagn eða vetni … Nýr / Notaður | |
| 360 px, 320 px | Bensín, Tengiltvinnbíll | Rafmagn eða vetni | Nýr / Notaður, flush right |

At 360 and 320 px the pair needs about 5 px more than the line has, so it keeps its own line, as
before. At 390 px the pair fits only with the slimmer pills: with the old padding it missed by
under a pixel. Other fonts (San Francisco, Roboto) were not measured, so the widths where the pair
fits may shift a little on real phones. Edge's accessibility tree at 390 and 1366 px: group "Tegund
bíls" and group "Nýr eða notaður", each holding its radios. ArrowLeft on the selected type moved to
the previous type. Safari and Firefox were not checked.

After review round 1: a browser that does not apply `display: contents` to a fieldset would have
stacked the type pills in a column. The pills are now `inline-flex`, which lays out the same as
flex items (re-measured at every width above, no change). With the fieldset forced back to a block
at 390 px, the pills wrap two to a line, 44 px tall, touching with no gap: plainer, but not a
column.

### Self-check: the term message after fee schedule no. 95 (2026-11-22)

Driven on the running screen in headless Edge at 1366 px, with the 85-month state also at 390 px.
Starting state (V3, new, 5.000.000 / 1.000.000, 60 months): 88.173 kr., 10,95%, "Stenst
lánareglur Lykils".

| Term | Payment area | Rule message | Fee figures |
|---|---|---|---|
| 85 | "Ekki er hægt að reikna mánaðarlega greiðslu" · "Lykill veitir lán til að hámarki 84 mánaða." | "Lengsti lánstími er 84 mánuðir. Styttu lánstímann." | "—" |
| 5 | 829.431 kr., muted, "Ekki í boði á þessum kjörum" | "Lánstíminn þarf að vera að minnsta kosti 6 mánuðir. Lengdu lánstímann." | 0,90%, 36.000 kr., 4.036.000 kr. |
| 1 | 4.072.829 kr., muted, as for 5 | as for 5 | as for 5 |
| 6 | 694.313 kr., "Stenst lánareglur Lykils" | none | as for 5 |

Reference example (used, 5 years, 84 months): 69.479 kr., total interest 1.772.218 kr., 10,95%,
1,60%, 64.000 kr., matching US-1 AC3 and US-2 AC4. A used car aged 5 at 85% over 90 months shows
both gap and rule messages with the rate (11,75%) still priced.

Against the rules: N2 and N9 hold for the new text (plain Icelandic, the limit, no lower bound
that is not there). N4: the fee-gap line has the same shape as the rate-gap line. US-5 AC7
covers 1–5 months (muted, with the T4 message), and US-5 AC8 covers 85 (no number, the reason).
Nothing else on the screen changed.

Seen, not caused by this change: the used car at 85% over 90 months gets "Lengsti lánstími er 84
mánuðir" from the term rule while the car-age message next to it says "Styttu lánstímann í 72
mánuði eða skemur". The 72 is right (T3), and the 84 is the general limit the term rule reports
first, so shortening to 84 brings a second message.

### Self-check: the principal and the registration fee (2026-11-22)

Driven on the running screen in headless Edge at 1366 px, and the starting state also at 320 and
390 px.

| State | Payment area | Þinglýsingargjald | Höfuðstóll |
|---|---|---|---|
| Start (V3, new, 5.000.000 / 1.000.000, 60 months) | 88.206 kr., "Án greiðslugjalds á hverjum gjalddaga.", 1.230.837 kr. | 1.500 kr. | 4.061.500 kr. |
| Term 85 | "Ekki er hægt að reikna mánaðarlega greiðslu" · "Lykill veitir lán til að hámarki 84 mánaða." (no note) | 1.500 kr. | — |
| Term 5 | 829.739 kr., muted, with the note | 1.500 kr. | 4.037.500 kr. |
| Reference example (used, 5 years, 84 months) | 69.504 kr., total interest 1.772.872 kr. | 1.500 kr. | 4.065.500 kr. |
| Lykill's comparison (petrol, new, 2.500.000 / 500.000, 84 months) | 36.076 kr., total interest 964.904 kr. | 1.500 kr. | 2.065.500 kr. |
| Down payment = price | "…það er ekkert lán." | — | — |

The principal for the owner's comparison is Lykill's 2.065.500 kr. The payment is Lykill's 36.196
kr. less its 120 kr. payment fee, which the note says is left out. US-2 AC5 (no loan), AC6 (term
85) and AC7 (the note, only beside a payment number) hold.

Layout: at 390 px the principal's label takes three lines beside its value, at 320 px four; the
value never wraps (N7). At 320 px the total interest's value broke "kr." onto a second line, a
break the 2026-11-02 rule forbids for figure values but which the payment area's own row had
never been given. Not caused by this change, and fixed: `.payment-interest-amount` no longer
wraps (re-checked at 320 and 390 px).

### Self-check: the payment fee in the monthly payment (2026-11-22)

Driven on the running screen in headless Edge at 1366 px, and Lykill's comparison loan at 320 px.

| State | Payment | Note | Total interest |
|---|---|---|---|
| Start (V3, new, 5.000.000 / 1.000.000, 60 months) | 88.326 kr. | "Með greiðslugjaldi, 120 kr. á hverjum gjalddaga (beingreiðsla)." | 1.230.837 kr. (unchanged) |
| Term 5 (declined, priced) | 829.859 kr., muted | the same, in the quiet colour with the payment | 111.196 kr. |
| Term 85 (no payment) | "Ekki er hægt að reikna mánaðarlega greiðslu" | none | — |
| Lykill's comparison (petrol, new, 2.500.000 / 500.000, 84 months) | 36.196 kr., as on Lykill's own calculator | as at the start | 964.904 kr. |

The reference example's 69.624 kr. was not re-driven on the screen; the engine tests pin
69.624,43, and the screen shows the engine's number. At 320 px the note takes two lines under the
payment and nothing else moves. US-2 AC7 holds in every state above.

After review round 1, the compact bar: "Með 120 kr. greiðslugjaldi" under the status, across the
bar. Measured bar height against the room kept for it: 320 px 6.56rem / 6.75rem, 360 px 5.36 /
6.75, 390 px 5.36 / 5.5; with no payment (term 85) 4.02rem and no line. A first try with the line
in the bar's left column wrapped it to two lines at 320 px (7.63rem), so it runs across the bar.

### Self-check: narrower inputs, no payment bar, new slider ends, two texts (2026-11-26)

Checked against the running screen, in screenshots of the page as the server first renders it,
at 1366, 760, 601 and 600 px, and about 500 px (headless Edge would not lay out narrower). Below
500 px the stylesheet is the one checked before, minus the bar. The interactive states were checked
in the code paths, since a screenshot shows only the first render.

| ID / criterion | Result on the built screen |
|---|---|
| US-6 AC5 | The price slider reads 900.000 kr. to 30.000.000 kr. at every width. |
| US-6 AC6 | At the starting state the down payment slider reads 150.000 kr. to 4.850.000 kr. (the engine's figures for 5.000.000 kr.), step 10.000 kr. With an empty price or one under 164.949 kr. the engine gives no top end and the slider is disabled with both ends at 150.000 kr. A price change that leaves the down payment between the top end and the price does not touch it (`FitDownPaymentToPrice` acts only above the price), so no highlight, and `SliderField` parks the thumb at its top end. |
| US-6 AC12 | A typed down payment above the top end is kept; only the thumb is clamped. |
| US-6 AC14, AC15 | Unchanged: above the price the down payment comes down to it, highlighted. |
| US-2 AC7 | The payment fee note is beside the payment in the results card; the bar's short copy is gone with the bar. |
| Texts | The instruction line is gone; the figures heading reads "Sundurliðun mánaðargreiðslu". Nothing else in the texts changed. |
| N1 / S3, N6 / S8 | At 1366, 760 and 601 px the results card is beside the inputs, sticky (no longer since the one-card change, 2026-11-26). At 600 px and below the cards stack and there is no bar, by owner decision; the rule notes show beside the inputs there. |
| N4 / S1 | All three sliders use the one component, with the same track. At 1366 px each field's label, hint and box share a row (input card 22rem). From 601 to about 700 px the card is half the row and the box wraps under the label, as it did on phones before. |
| N7 / S2 | Thumbs and fields are still 44 px. At 601 px the results card is about 270 px: long labels ("Höfuðstóll (lánsfjárhæð…)", "Vextir alls á lánstímanum") wrap, and the values stay on one line. Nothing overflows. |
| Vehicle choices | One row at 1366 and 760 px, Nýr / Notaður flush with the results card's right edge. At 600 px Nýr / Notaður wraps to its own line, flush right. |

Nothing needed a fix.

### Self-check: display logic in `CarLoan.Presentation` (2026-12-06)

A cleanup, with nothing on screen meant to change. The display logic left `CarLoan.Web` for the
new `CarLoan.Presentation` library, tested by `CarLoan.Presentation.Tests` (233 tests, written
from the stories, the contract and these rules). The components now only bind and branch on what
it prepares:

- `CalculatorScreen`: the inputs and their starting state (US-1 AC4), the missing-input prompt, the
  request (no car age for a new car), fitting the down payment to the price and which notice says
  so (US-6 AC14–15), the down payment's share (US-6 AC4), the term marker (US-6 AC8).
- `ResultView`: the payment's state, the figure rows, the messages and the input beside each, the
  input errors beside their fields, the payment-fee note and the status line.
- `CalculatorSliders` and `SliderRange`: slider ends (price and term bottom ends from
  `GetLenderLimits`, US-6 AC5–7), clamping and the position along the track (US-6 AC12).
- `FieldEditor` and `TypingRules`: when typing becomes a value (US-6 AC3, AC13, S6), digit limits
  from the contract's `Maximum…` constants (N5), which refusal note fits the field.
- `IcelandicFormat`, `ShownShare`, `TypedNumber`: formatting, display rounding and parsing.
- `Labels`, `LoanText`, `Notices`: the wording, keyed by message and notice kind.

Checked against the built screen: the page as the server renders it (fetched over HTTP, 200) and
the code paths for the interactive states. The first render reads 88.326 kr., "Stenst lánareglur
Lykils", "20,0% af kaupverði", price slider 900.000 kr. to 30.000.000 kr., down payment slider
150.000 kr. to 4.850.000 kr., term slider 6 mán. to 84 mán., and the amount-saved row, as before.

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 | Unchanged: every commit re-evaluates; the down payment change notice and highlight are timed in the component as before, the notice kind now from `CalculatorScreen`. |
| N2 | Unchanged wording, now in `Labels`, `LoanText` and `Notices`. The pricing-gap reasons and the never-reached fallback take the lender's name from the engine's result. |
| N3 / S6 / S7 | Unchanged: the chosen down payment comes back, typed values are kept, passing through a field commits nothing (`FieldEditor`). |
| N4 / S1 | Unchanged: one component per kind of field. The two places that decided which message goes beside which input are one (`ResultView.MessagesFor`, `InputErrorFor`). |
| N5 / S5 | Unchanged digit limits (13, 4, 2) and slider bounds; the price and term bounds now come from the engine's lender limits, with the same values. |
| N6 / S8 | Unchanged: slider ends, share, marker and the repeated rule notes. |
| N7 / S2 | Unchanged markup and CSS rules; only class names with no rule (`payment--none`, `site-header`, `figures-list`, `reconnect`) were removed. `reload` stays: Blazor's script looks for `#blazor-error-ui .reload`. |
| N8, N9, N10, S4 | Unchanged. |
| US-1 AC1–5 | Tested: starting state, reference payment 69.624 kr., no message at start. |
| US-2 AC1–7 | Tested: every row and the reference values, amount saved for V2/V3 only, "—" rows for no loan and past the fee schedule, payment-fee note only beside a payment, the minimum-fee note. |
| US-3 AC1–6 | Tested: a vehicle type change updates the rate and fee rate. The three options are unchanged markup. |
| US-4 AC1–5 | Tested: car age shown for used only, restored after new and back, not checked for a new car. |
| US-5 AC1–9 | Tested: a message per failed rule beside the input that fixes it, both messages at once, muted payment, the three "cannot be calculated" reasons, return to normal. |
| US-6 AC1–15 | Tested: slider ends and steps, the down payment top end at 5.000.000 and 5.050.000 kr. and its disabled cases, typed values kept, marker at 48, 72 and 12 months and none at 84 or 0, term unchanged by other inputs, the down payment cut, restored and raised with its notices, the typing-pause rule. |

Nothing needed a fix. Not done, for human decision (below): the status line still names Lykill in
the genitive, and the amount-saved row is still decided by vehicle type. Both settled later that
day: see the next self-check.

### Self-check: display-logic review fixes (2026-12-06)

The findings of the first `display-logic-reviewer` round on `CarLoan.Presentation`, fixed test
first. Nothing on screen is meant to change: every text and figure is the same, now with the
decision behind it tested.

- **Amount saved (US-2 AC2–3).** The row shows when the engine's `OffersFeeDiscount` says the
  vehicle type has a fee discount, asked by `CalculatorScreen` and passed to `ResultView` as a
  yes/no, so no display logic reasons about vehicle types any more. Tested with the real engine
  for V1, V2 and V3, with a payment and with an empty field, and on `ResultView` for a payment, an
  input error and an empty field.
- **Status line (N1, S4, US-5 AC7).** It now has a kind, `MeetsLenderRules` or
  `NotOnTheseTerms`, and the tests say which goes with which state: meets the rules at the start,
  not on these terms for term 3, none when there is no payment.
- **Payment fee (US-2 AC4, AC7).** The fee is a figure of its own on `ResultView`, "120 kr." for
  the reference example and for a muted payment, none without a payment, and the note is built
  from it. On screen the fee shows only inside that note (corrected in round 3: this line used to
  say it was also shown on its own).
- **The limit in each message (US-5 AC3).** Each rule message carries the limit it states, written
  as the message writes it, and the message is built from that figure: 750.000 kr. (A1),
  30.000.000 kr. (A3), 150.000 kr. (A2), 6 mánuðir (T4), 90% (financing), 84 mánuðir (T1),
  72 mánuðir (T3), 48 mánuði for US-6 AC10's example (C1), 20 ár (C2 with no term left) and 12 ár
  (the car-age rule with no longest term). The limit is there for the tests and to build the text; the
  screen shows only the message.
- **The down payment's notice (N1, US-6 AC14–15).** `CalculatorScreen.CommitDownPayment` says
  what happens to the notice: cleared, because the user set the value, or replaced by the new
  one. The component only applies it and runs the timers.
- **The term marker (US-6 AC8, AC10).** Its figure is exposed apart from its label and tested:
  "48 mán." for an 8-year-old car at 85%. The figure is there for the tests and to build the
  label; the screen shows only the label.
- **One lender.** A test on the engine built as `Program.cs` builds it asserts exactly one lender
  result, so a second lender profile fails that test instead of the page.
- A digit-limit test that recomputed its expectation with the production formula was removed;
  the contract-driven case (13 digits) covers it. `CarLoan.Presentation.Tests` now builds with the
  same settings as the other test projects, so it needs no suppression.

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 / S4 | Unchanged: the same status line, the same notice and highlight on a down payment cut, cleared when the user sets the down payment. |
| N2 | Unchanged wording; each message still names its limit, now the tested figure. |
| N3–N10, S1, S2, S5–S8 | Unchanged: no markup, CSS or wording changed. |
| US-2 AC2–3 | Amount-saved row for V2 and V3, none for V1, now from `OffersFeeDiscount`. |
| US-2 AC7 | Note with "120 kr." beside a payment, muted with it, none without one. |
| US-5 AC3 | Every rule message's limit tested per rule. |
| US-6 AC8, AC10 | Marker at 48 with "48 mán."; term kept past it. |

Checked against the built screen: the page as the server renders it (fetched over HTTP, 200)
shows the same first render as the previous self-check.

### Self-check: display-logic review fixes, round 2 (2026-12-06)

The second `display-logic-reviewer` round's findings, fixed test first. Lykill's own answers look
the same on screen; two changes show only with answers Lykill does not give today.

- **Term marker without a payment (US-5 AC8, US-6 AC8).** Tested: a used car, 8 years old,
  5.000.000 kr. with 750.000 kr. down over 85 months has no payment and the marker still sits at
  48 months.
- **One lender, the real composition.** `Program.cs` and the tests both take the engine from
  `LoanEngine.Create()`, the engine's one composition point (docs/api-contract.md), so the
  one-lender test checks the engine the page runs, not a copy of its setup.
- **A slider whose bottom end is above its top end.** `SliderRange` raises the top end to the
  bottom end, so lender limits with a lowest purchase price above the fixed 30.000.000 kr. would
  give a price slider with both ends at that price instead of a page that fails to render (the old
  `SliderField` guard, lost in the move). Lykill's 900.000 kr. is unaffected.
- **Unknown rule or pricing-gap codes (S8 / N2).** A code the screen does not know is shown in the
  results only, beside no input, since no input is known to fix it. Before, it went beside the
  down payment because that was the default branch. Every code the contract names keeps its input.
- **One reason for input errors that read the same.** Tested with an answer the engine gives: a
  negative car age and an unsupported vehicle type both read "check the value", and the results
  list it once. The test of a price reported both too large and not positive, an answer the engine
  never gives, was removed.
- **The notice on a price change (N1, US-6 AC6, AC14).** `CommitPrice` now says what happens to the
  down payment's notice as `CommitDownPayment` does: shown when the price moved the down payment,
  kept when it did not (the note shown still describes the down payment), and never cleared. The
  component only applies the change and runs the timers.

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 | Unchanged: a price change that moves the down payment shows its note and highlight; one that does not leaves the note shown; the user setting the down payment clears it. |
| N2 / S8 | Every message from Lykill's rules sits beside the same input as before. A code the contract may gain later shows in the results list only. |
| N3–N10, S1, S2, S4–S7 | Unchanged: no markup, CSS or wording changed. |
| US-5 AC8 | Term 85 on the used-car example: no payment, the reason, and the marker at 48. |
| US-6 AC5–7 | Unchanged ends for Lykill; a bottom end above the top end now gives a slider with both ends at the bottom end. |
| US-6 AC14 | Unchanged notices, now returned by `CommitPrice` as a notice change. |

### Self-check: display-logic review fixes, round 3 (2026-12-06)

The third `display-logic-reviewer` round's findings, fixed test first. Every text Lykill's answers
produce reads as before; two input errors that had no place on screen now show beside their field.

- **Every figure a message states is carried with it (US-5 AC3, N9).** A message now carries each
  figure it states, `Limit` and, where the limit follows from another figure, `Basis`, and its text
  is built from those alone, so no figure reaches a message without being on its data. Tested with
  the real engine on US-6 AC10's example (used, 8 years old, 5.000.000 kr., 750.000 kr. down,
  84 months): the T3 message carries 72 mánuðir and 80%, the car-age message 48 mánuði and 12 ár,
  and each text contains them. The pricing-gap reasons now carry their limit too, 90% for no rate
  and 84 mánaða for no fee (a new tested form, `MonthsAfterTil`), and the not-positive price and
  term errors carry 0 kr. and 0 mánuðir. Every message kind that states a figure has it on its
  data and asserted; the kinds that state none carry none.
- **Car-age and down-payment input errors beside their fields (S8, N9).** `Calculator.razor` binds
  `Message` on the car-age and down-payment fields to `InputErrorFor`, as on price and term, so
  what `ResultView` places beside them is shown there. "No loan" stays out of `InputErrorFor` and
  shows once beside the down payment, as its rule note.
- **The status line from one value (N1, S4).** `PaymentSummary` takes icon, class and words from
  `Status.Kind` and `Status.Text`, no longer the icon from `State`. Same result: there is a status
  exactly when there is a payment, meeting the rules exactly when the state is available.
- **The notice change says what to do (N1).** `NoticeChange` exposes `Action` (Keep, Clear, Show)
  and the component switches on it; the private flag that only made Keep and Clear unequal is gone,
  and its test is replaced by tests of each factory's action and of the action every commit path
  returns.

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 / S4 | Unchanged: the same status line with its tick or none, the same notice, highlight and clearing. |
| N2 / N9 | Unchanged wording; every figure in a message is now from its tested data. |
| S8 | A car-age or down-payment value the engine rejects now shows its message beside the field as well as the reason in the payment area, as price and term already did. Lykill's screen cannot produce either today: the engine's only errors for these fields are a negative value, and both fields take digits only. |
| N3–N8, N10, S1, S2, S5–S7 | Unchanged: no CSS or wording changed. |
| US-5 AC3 | Every figure of every message tested against the engine, the 80% and 12 years included. |

Checked against the built screen: the page as the server renders it (fetched over HTTP, 200)
shows the same first render, 88.326 kr. with "Stenst lánareglur Lykils" and its tick.

### Self-check: UX review fixes after the engine's term and car-age change (2026-12-06)

The engine now reports the term limit that applies (`MaximumLoanPeriod` gives the used-car band's
72 with its 80% threshold when that band is tighter, even past 84) and, above the threshold, the
longest term the car could get at 80% or less (`CarAge`'s `MaximumLoanPeriodMonthsWithinThreshold`,
docs/api-contract.md). Three `ux-reviewer` findings, fixed test first with the real engine:

- **A used car with no term above 80% was given no way forward (severity 3, US-5 AC3, N9).** A car
  aged 12–19 at 85% read "enginn lánstími er í boði miðað við þessar forsendur" with nothing to
  change. When the engine reports a term at the threshold or below, the message now names the
  threshold, the 12-year limit above it, and the term open below it, and sends the user to the down
  payment, beside which it now shows (S8: no term fixes it). Used, 15 years, 5.000.000 kr., 750.000
  kr. down, 12 months: "Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn
  samanlagt ekki vera meira en 12 ár. Bíllinn nær því hámarki einn og sér. Hækkaðu útborgunina: ef
  fjármögnunarhlutfallið er 80% eða lægra er hægt að fá allt að 60 mánuði." When the term at the
  threshold is 0 (20 years at 85%, or any car the 80%-or-less limit already rules out), the message
  says no term is open for this car whatever the financing ratio, offers no change that cannot
  help, and carries no threshold figures: "Miðað við núverandi forsendur mega aldur bílsins og
  lánstíminn samanlagt ekki vera meira en 12 ár. Bíllinn nær því hámarki einn og sér, svo enginn
  lánstími er í boði fyrir þennan bíl, sama hvert fjármögnunarhlutfallið er."
- **The C1 message where a term remains (decided under N9 / S5 and N4 / S1).** A car 8 years old at
  85% may run 48 months, or 84 at 80% or less. Both are real ways out, and the T3 message beside it
  already offers the down payment, so the car-age message offers it too, with its term: "Þegar
  fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki vera meira en
  12 ár. Styttu lánstímann í 48 mánuði eða skemur, eða hækkaðu útborgunina: ef
  fjármögnunarhlutfallið er 80% eða lægra er hægt að fá allt að 84 mánuði." It stays beside the term.
  At 80% or less (15 years at 80%: 60 months) nothing lower financing could open exists, and the
  message is unchanged.
- **Every figure carried (US-5 AC3).** `ScreenMessage` gains `Threshold` and `TermWithinThreshold`,
  and the text is built from them. Asserted on exact text: 15 years at 85% → limit 12 ár, threshold
  80%, term 60 mánuði; 8 years at 85% → 48 mánuði, 12 ár, 80%, 84 mánuði; 15 years at 80% and 20
  years at 85% → no threshold figures. "allt að" takes the accusative, the tested "mánuði" form.
- **The term message past 84 above 80% (severity 2).** No display change needed: the engine reports
  72 with the threshold, so the message is the used-car one. Tested: used, 2 years, 85%, 85 months →
  one term message beside the term, "72 mánuðir" and "80%", and the marker at 72. The payment
  area's reason "Lykill veitir lán til að hámarki 84 mánaða" stays: it says why there is no payment
  (no origination fee past 84 in the fee schedule, US-5 AC8, whose wording the story gives), a
  different fact from the term rule. The term message names its condition (a used car above 80%),
  so 84 overall and 72 for this loan read as a general limit and a narrower one, not as two answers
  to one question. No rule asks to remove it, and removing it would leave the missing payment
  unexplained (N9).
- **Sticky results in the plan (severity 1).** The one-card change now names the older lines it
  overrides and states N1 / S3 as built, with the 1366 × 657 check left open for the owner (see
  that change).

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 | Unchanged behaviour; the plan no longer claims sticky results. Open for the owner: the payment's visibility on 1366 × 657 with a used car. |
| N2 | Lender's words, the financing ratio named "fjármögnunarhlutfall" as in the figures (US-5 AC5), figures in Icelandic format, no codes. |
| N4 / S1 | Both car-age messages above 80% open with the same sentence and close with the same way out, and the T3 message offers the same change (raise the down payment). |
| N5 / S5, N9 | Every car-age message above 80% says what is wrong, the limit, and the change that helps, with the term it opens; a car too old at any ratio is told so and sent nowhere. |
| N6 / S8 | The message for no term above 80% shows beside the down payment, the input that fixes it, and in the results list; the others stay beside the term. |
| N3, N7, N8, N10, S2, S4, S6, S7 | Unchanged: no markup or CSS changed. The messages above 80% are a sentence longer; they appear only when that rule fails (N8). |
| US-5 AC1–AC3 | One message per failed rule; each above-80% car-age message gives the threshold and the term at or below it, from the engine. |
| US-6 AC8 | Unchanged: the marker shows 72 past 84 months above 80%, matching the term message. |

### Self-check: review fixes for the term and car-age messages (2026-12-09)

Findings of the `display-logic-reviewer`'s first round and the `ux-reviewer`'s second round on
the term and car-age messages, fixed test first with the real engine. Three existing tests pinned
the placement these findings change (a car too old for any term, beside the term); their
expectations were changed to the new requirement, and the rest are new tests. The owner accepted
these changed expectations, and the one below, on 2026-12-10.

- **A car too old at any ratio, above 80% (UX, severity 2, N9, US-5 AC3).** Used, 20 years,
  5.000.000 kr., 750.000 kr. down: the 12 years are now tied to their band, and the message says
  80% or less opens nothing either, with no claim that would read as "no used car of 12 years or
  more": "Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki
  vera meira en 12 ár. Bíllinn nær því hámarki einn og sér, og enginn lánstími er heldur í boði ef
  fjármögnunarhlutfallið er 80% eða lægra." It carries 12 ár and 80%. The 20-year limit that rules
  out every ratio is not stated: the contract does not carry it above the threshold, and the UI
  does not supply it. At 80% or less the message is unchanged ("… 20 ár … sama hvert
  fjármögnunarhlutfallið er"), true there since a higher ratio only tightens the limit.
- **A message about no term sat beside the term (display logic, severity 2, S8 / N6).** Both
  "no term at any ratio" messages now sit beside the car age, the only input whose change can
  fix them; the car-age field shows its rule notes as the down payment and term fields do.
- **The used-car term message offered shortening when no term is left (display logic,
  severity 2, US-5 AC3, N9).** Used, 15 years, 750.000 kr. down, 84 months: when the engine's
  longest term is 0, the term message states its limit and that the car's age leaves no term at
  this ratio, instead of "Styttu lánstímann eða hækkaðu útborgunina": "Á notuðum bíl með
  fjármögnunarhlutfall yfir 80% er lengsti lánstími 72 mánuðir, en miðað við aldur bílsins er
  enginn lánstími í boði við þetta fjármögnunarhlutfall." The way out stays in the car-age message
  beside the down payment (raise it: up to 60 months at 80% or less), or, for a 20-year-old car,
  beside the car age. Tested for both cars.
- **Two rule messages with the same text (display logic, severity 2).** `ResultView` shows each
  rule message once, so two codes the screen does not know give one "lánar ekki á þessum kjörum"
  and the results' keyed list never gets two equal keys. Tested.
- **Stale comment and plan items (display logic, severity 1; UX, severity 1).** The car-age
  comment in `Messages` names what the decision now rests on; the two "For human decision" items
  the 2026-12-06 contract change settled are marked so, and the status line names the change.

Read on the real engine through `CalculatorScreen` (a probe in the session scratchpad), each a
used car at 5.000.000 kr.:

| Case | Messages, beside |
|---|---|
| 15 years, 750.000 down, 84 months | term: the no-term-left T3 message; down payment: raise it, up to 60 months |
| 15 years, 750.000 down, 12 months | down payment: raise it, up to 60 months (unchanged) |
| 20 years, 750.000 down, 12 months | car age: the no-term-at-any-ratio message with 12 ár and 80% |
| 20 years, 750.000 down, 84 months | term: the no-term-left T3 message; car age: as above |
| 20 years, 2.500.000 down, 12 months | car age: "… 20 ár … sama hvert fjármögnunarhlutfallið er" (moved from the term) |
| 8 years, 750.000 down, 60 months | term: shorten to 48 or raise the down payment, 84 at 80% (unchanged); marker 48 |
| 2 years, 750.000 down, 85 months | term: 72 months above 80% (unchanged); marker 72 |

The page as the server renders it (fetched over HTTP, 200) shows the same first render: 88.326
kr., "Stenst lánareglur Lykils", "20,0% af kaupverði".

| ID / criterion | Result on the built screen |
|---|---|
| N1 / S3 | Unchanged. |
| N2 | Lender's words, "fjármögnunarhlutfall" as in the figures, no codes. |
| N4 / S1 | The two term messages for a used car above 80% open the same way; both "no term at any ratio" messages end the same way and sit in the same place. |
| N5 / S5, N9 | The used-car term message no longer offers shortening when no term is left, and a car too old at any ratio is sent to nothing but its age. Every message states its limit. (Claimed here for every message; not yet true of the general-limit and minimum-term messages, corrected in the next self-check.) |
| N6 / S8 | Each message sits beside the input whose change can fix it: car age for no term at any ratio, down payment when lower financing opens a term, term otherwise. |
| N3, N7, N8, N10, S2, S4, S6, S7 | Unchanged: no CSS changed; the car-age field gains the same rule-note markup the other fields have, shown only when a rule fails (N8). |
| US-5 AC1–AC3 | One message per failed rule, each with its limit and the change that helps, from the engine's figures. |
| US-6 AC8 | Unchanged: no marker when no term is left; 48 and 72 as before. |

### Self-check: term messages when the car's age leaves no term (2026-12-09, after UX round 3)

Findings of the `display-logic-reviewer`'s round 2 and the `ux-reviewer`'s round 3, fixed test
first with the real engine. UX round 3 was the last the stop rule allows, so these fixes are not
re-reviewed by it; the display-logic reviewer's round 3 covers them.

The screen now reads one fact off the engine's answer, `TermOutlook`: when the longest term is 0
and the car-age rule failed, lower financing opens a term if the engine reports one within the
threshold (`MaximumLoanPeriodMonthsWithinThreshold` above 0), and otherwise no ratio does. Every
term message follows it:

- **Lower financing opens a term (UX 1, display logic).** The used-car term message ends with the
  change that helps and moves beside the down payment (S8): "Á notuðum bíl með
  fjármögnunarhlutfall yfir 80% er lengsti lánstími 72 mánuðir, en miðað við aldur bílsins er
  enginn lánstími í boði við þetta fjármögnunarhlutfall. Hækkaðu útborgunina." The minimum-term
  message keeps "Lengdu lánstímann" beside the term: once the down payment is raised, 3 months
  still breaks the minimum, so lengthening is still a step on the way (tested, 15 years, 3 months).
  A general-limit message in this case (a lender whose band is not the tighter one; Lykill never
  gives it) first read the same way; corrected after display-logic round 3, below: the general
  limit applies at every ratio, so it stays beside the term with "Styttu lánstímann".
- **No ratio opens a term (UX 1 and 3, display logic).** The used-car, general-limit and
  minimum-term messages state their limit, say the car's age leaves no term for this car (no
  longer "at this financing ratio", which suggested another ratio would help), and end with the
  change that helps; all sit beside the car age: "Lengsti lánstími er 84 mánuðir, en miðað við
  aldur bílsins er enginn lánstími í boði fyrir þennan bíl. Lán fæst aðeins á yngri bíl." A
  theory over 20 years at 50% and 85%, terms 3, 12, 84 and 85, asserts every message sits beside
  the car age.
- **The change that helps when no term is open at any ratio (UX 2).** Both car-age messages for
  that case end with "Lán fæst aðeins á yngri bíl.", so each message says what the user can
  change (US-5 AC3), and from 600 px up, where the notes beside inputs are hidden, the results
  list still says it.
- **The plan's claim (UX 3).** The previous self-check's N5 / S5, N9 line claimed that no message
  offers a change that cannot make a loan, which was not yet true of the general-limit and
  minimum-term messages. It holds now, as narrowed below.

Read on the real engine through `CalculatorScreen`, each a used car at 5.000.000 kr.:

| Case | Messages, beside |
|---|---|
| 15 years, 750.000 down, 84 months | down payment: T3 with "Hækkaðu útborgunina."; down payment: raise it, up to 60 months |
| 15 years, 750.000 down, 3 months | term: "Lengdu lánstímann." (unchanged); down payment: raise it, up to 60 months |
| 20 years, 750.000 down, 84 months | car age: T3, no term for this car, younger car; car age: no term at any ratio, younger car |
| 20 years, 750.000 down, 3 months | car age: minimum term, no term for this car, younger car; car age: as above |
| 20 years, 2.500.000 down, 85 months | car age: 84 months, no term for this car, younger car; car age: 20 ár, younger car |
| 20 years, 2.500.000 down, 3 months | car age: minimum term, no term for this car, younger car; car age: 20 ár, younger car |
| 8 years, 750.000 down, 60 months | term: unchanged; marker 48 |
| 2 years, 750.000 down, 85 months | term: unchanged; marker 72 |

| ID / criterion | Result on the built screen |
|---|---|
| N5 / S5, N9 | No term message offers a term change that cannot lead to a loan. Where lower financing opens a term, the down payment is offered (and lengthening, for a term below the minimum, which is still needed then); where no ratio does, a younger car. Every message states its limit. |
| N6 / S8 | Each message sits beside the input whose change can lead to a loan: car age when no ratio opens a term, down payment when lower financing does, term otherwise. From 600 px up the notes beside inputs are hidden and the results list carries every message with its change. |
| N4 / S1 | The term messages for the same case end the same way: "Hækkaðu útborgunina." when lower financing opens a term, "Lán fæst aðeins á yngri bíl." when none does. |
| N2, N3, N7, N8, N10, S2, S4, S6, S7, N1 / S3 | Unchanged: no markup or CSS changed. |
| US-5 AC1–AC3 | One message per failed rule, each with what is wrong, its limit and the change that helps. |
| US-6 AC8 | Unchanged: no marker when no term is left. |

### Self-check: display-logic round 3 fixes (2026-12-09)

The last display-logic round's two findings, fixed after it, not re-reviewed.

- **The general term limit and lower financing (severity 2, US-5 AC3, S8).** The general limit
  applies at every ratio, so raising the down payment cannot fix it. With the term outlook "open
  at lower financing" the general-limit message is now the plain one, "Lengsti lánstími er …
  Styttu lánstímann.", beside the term, as the minimum-term message is: shortening stays a step on
  the way. The kind that sent it to the down payment is gone. The built-answer test that pinned
  the old placement was changed to the new requirement and now covers both outlooks. Lykill
  cannot produce this case: above 80% the engine reports the tighter 72-month band.
- **One reading of what the car's age leaves (severity 1, SRP).** The car-age message's "no term
  left" cases now take the same `TermOutlook` as the term messages, so the two cannot disagree
  about whether lower financing helps. The term within the threshold is still read directly for
  the two-way C1 message, where a term is left and the outlook is "open" by definition. A theory
  on the real engine (car ages 8, 12, 15 and 20; 85%, 80% and 50% financing; terms 3, 12, 84 and
  85) asserts that a term message beside the down payment goes with the car-age message that opens
  a term at lower financing, and one beside the car age with a car-age message that opens none.
  It was written before the change and passed before and after it.

Nothing on screen changed for Lykill's answers: every case in the previous self-check's table
reads the same.

### Change: both car-age limits for a car too old at any ratio (2026-12-10)

Owner decision on the open UX finding (N9, US-5 AC3): a used car's age plus the term may be at most
12 years above 80% financing and up to 20 years at 80% or less (Lykill's own wording). The engine's
`CarAge` now reports `MaximumCombinedYearsWithinThreshold` above the threshold, and the message for
a car too old at any ratio states it. Plan, before building:

| ID / criterion | How this change satisfies it |
|---|---|
| N9, US-5 AC3 | The message gives what is wrong, both limits with their bands (12 ár above 80%, 20 ár at 80% or less, both from the engine) and the change that helps: a younger car. |
| N2 | The lender's vocabulary only: aldur bílsins, lánstíminn, fjármögnunarhlutfallið; no rule IDs. |
| N4 / S1 | Built from the same sentence as the other above-80% car-age messages, and it ends like every "no term at any ratio" message: "Lán fæst aðeins á yngri bíl." |
| N6 / S8 | Unchanged: beside the car age, the only input whose change helps, and in the results list. |
| N1 / S3, N3, N5 / S5, N7, N8, N10, S2, S4, S6, S7 | Unchanged: no markup, CSS or input behaviour changes; the message appears only when the rule fails (N8). |
| Display logic | The 20 years travel as a figure of their own on `ScreenMessage`, like the threshold and the term within it, so a test checks them against the engine. The UI derives nothing. |

### Self-check: both car-age limits for a car too old at any ratio (2026-12-10)

Built test first on the real engine: `Results_StatesLimitWithinThreshold_WhenCarTooOldEvenAtThreshold`
(used, 20 years, 5.000.000 kr., 750.000 kr. down: "20 ár", and every figure the message carries is
in its text) and `Results_StatesNoLimitWithinThreshold_WhenLowerFinancingOpensTerm` (15 years: no
second limit, the term at 80% or less is offered instead). The message now reads:

"Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki vera meira
en 12 ár. Ef fjármögnunarhlutfallið er 80% eða lægra er hámarkið 20 ár. Bíllinn nær báðum hámörkunum
einn og sér, svo enginn lánstími er í boði fyrir þennan bíl. Lán fæst aðeins á yngri bíl."

| ID / criterion | Result on the built screen |
|---|---|
| N9, US-5 AC3 | Both limits with their bands, both from the engine, why neither ratio helps, and the change that does. |
| N2 | No rule IDs; the financing ratio is named as where it is shown (US-5 AC5). |
| N4 / S1 | Opens with the sentence every above-80% car-age message uses and ends with "Lán fæst aðeins á yngri bíl.", like every message for no term at any ratio. "Enginn lánstími er í boði fyrir þennan bíl" matches the term messages for the same case. |
| N6 / S8 | Unchanged: beside the car age and in the results list. |
| N1 / S3, N3, N5 / S5, N7, N8, N10, S2, S4, S6, S7 | Unchanged: no markup, CSS or input behaviour changed. The message is one sentence longer and shows only when this rule fails. |

## Review rounds

### Both car-age limits for a car too old at any ratio, display-logic round 2 — 2026-12-10
Round 1's two fixes hold. No findings.

### Both car-age limits for a car too old at any ratio, display-logic round 1 — 2026-12-10

| Finding | Reference | Severity | Action |
|---|---|---|---|
| `LoanText.Rule` took five string figures by position, so two could swap places in the wording with no allowed test to notice | SOLID, test style | 2 | Fixed: it takes the `ScreenMessage` and reads each figure by name |
| A `CarAge` fixture lacked `MaximumCombinedYearsWithinThreshold`, so it no longer matched the contract's exact key set | api-contract.md `CarAge` | 2 | Fixed: the fixture carries it |

### Both car-age limits for a car too old at any ratio, UX round 1 — 2026-12-10
No findings. Needs user test, from the review: whether "hámarkið 20 ár" is read as a limit on age
plus term, not as a maximum car age; whether the four-sentence message, beside the car age on a
phone and next to the T3 message for the same car past 72 months, reads as cluttered.

### Term and car-age messages, display-logic round 3 — 2026-12-09
Round 2's finding and the UX round 3 fixes hold. The last round the stop rule allows.

| Finding | Reference | Severity | Action |
|---|---|---|---|
| With lower financing opening a term, the general term limit's message went beside the down payment and offered raising it, which cannot fix a limit that applies at every ratio | US-5 AC3, S8 | 2 | Fixed after the last round: beside the term with "Styttu lánstímann", tested for both outlooks. Not re-reviewed |
| The car-age message worked out again what `TermOutlook` already reads | SRP | 1 | Fixed after the last round: it takes the outlook; a guard theory on the real engine. Not re-reviewed |

**Result after three rounds:** 2 findings remained (severity 2 and 1), both fixed after the last
round without another review.

### Term and car-age messages, display-logic round 2 — 2026-12-09
Round 1's fixes hold. Fixed in the self-check "term messages when the car's age leaves no term":

| Finding | Reference | Severity | Action |
|---|---|---|---|
| The general-limit and minimum-term messages still gave term advice when no ratio opens a term, beside the car-age message saying none is possible; no test | US-5 AC3, N9 / S5 | 2 | Fixed: both follow the term outlook, keyed on no term at any ratio; the minimum-term message keeps "Lengdu lánstímann" where lower financing opens a term. The suggested theory was added |

### Term and car-age messages after the engine change, UX round 3 — 2026-12-09
Round 2's fixes hold. The last round the stop rule allows.

| Finding | Rule | Severity | Action |
|---|---|---|---|
| The used-car term message gave no change when lower financing opens a term, and "við þetta fjármögnunarhlutfall" when no ratio does | US-5 AC3, N9 | 2 | Fixed after the last round: "Hækkaðu útborgunina." beside the down payment, or "fyrir þennan bíl" and a younger car beside the car age. Not re-reviewed |
| The two "no term at any ratio" car-age messages said nothing the user can change, and from 600 px up nothing points to the car age | US-5 AC3; plan vs screen | 2 | Fixed after the last round: both end with "Lán fæst aðeins á yngri bíl." Not re-reviewed |
| The general-limit message still said "Styttu lánstímann" to a car with no term at any ratio; the plan's N9 claim was too broad | N9, N4 / S1, plan vs screen | 2 | Fixed after the last round: the same no-term wording, beside the car age; the claim narrowed. "Lengdu lánstímann" kept where lower financing opens a term, as the reviewer asked. Not re-reviewed |
| A car 20 years or older above 80% is not told the 20-year limit | N9, US-5 AC3 | 2 | Open, for human decision: the contract does not carry it |

**Result after three rounds:** 4 findings remained (severity 2). Three were fixed after the last
round without another UX review; one is open for human decision.

Needs user test, from the review: whether "lengsti lánstími er 72 mánuðir, en … enginn lánstími í
boði" reads as a general limit followed by this car's situation, not a contradiction; whether
laptop users, who see the messages only in the results list, connect a car-age message to the
car-age field. Still open from round 2: the down payment that gets to "80% eða lægra", and the
two-way C1 message's length on a phone.

### Term and car-age messages, display-logic round 1 — 2026-12-09
The first `display-logic-reviewer` round on the term and car-age message change (its rounds 1–3
of 2026-12-06 were on the move to `CarLoan.Presentation`). Fixed in the self-check "review fixes
for the term and car-age messages":

| Finding | Reference | Severity | Action |
|---|---|---|---|
| No test of a car with no term left above 80% while the used-car term rule fails too; the term message offered shortening, which cannot help | US-5 AC3, US-6 AC8 | 2 | Fixed: tested; the term message says the car's age leaves no term at this ratio |
| "No term is open" sat beside the term, which cannot fix it | S8 / N6 | 2 | Fixed: beside the car age, tested from S8 |
| Rule messages were not de-duplicated, while the markup keys them by text | contract `LoanRuleCode` | 2 | Fixed: each rule message once, tested |
| Comment and plan item still said the contract does not tell the car-age band | contract 2026-12-06 | 1 | Fixed |

### Term and car-age messages after the engine change, UX round 2 — 2026-12-09
Round 1's fixes hold. Fixed in the self-check "review fixes for the term and car-age messages":

| Finding | Rule | Severity | Action |
|---|---|---|---|
| A car 20 years or older above 80% was told 12 years "whatever the ratio", and could be read as no used car of 12 years or more | N9, US-5 AC3 | 2 | Fixed: the 12 years are tied to their band, and 80% or less is said to open nothing either. The 20-year limit is not stated: the contract does not carry it above the threshold (open below) |
| Two "For human decision" items the 2026-12-06 change settled were still open; the status line did not name the change | Plan vs screen | 1 | Fixed |

Needs user test, from the review: whether people work out the down payment that gets them to
"80% eða lægra" (the messages give a ratio, not an amount); whether the two-way C1 message reads
as two options and is not too long on a phone; whether T3's 72 and C1's 48 side by side read as
two rules, not a contradiction; whether a car aged 12–19 at 85%, with no marker, leads people to
the down payment rather than the term.

### Term and car-age messages after the engine change, UX round 1 — 2026-12-06
| Finding | Rule | Severity | Action |
|---|---|---|---|
| A used car with no term left above 80% was told no term is open, with nothing to change | US-5 AC3, N9 | 3 | Fixed: the message names the threshold, the 12-year limit and the term open at 80% or less, and sits beside the down payment (self-check "UX review fixes after the engine's term and car-age change") |
| Past 84 months above 80% the term message said 84 though 72 applies | US-5 AC3, N9 | 2 | No display change: the engine now reports 72 with its threshold; tested |
| The plan still called the results sticky after the one-card change | N1 / S3, plan vs screen | 1 | Fixed: the one-card change names the lines it overrides; the 1366 × 657 check is left open for the owner |

### Display logic in `CarLoan.Presentation`, display-logic review rounds 1–3 — 2026-12-06
Three rounds, each one's findings fixed test first; what each fixed is in the self-checks
"display-logic review fixes", rounds 1 to 3, above. Severities were not recorded at the time.
Round 3's fixes ended the three rounds the stop rule allows for the move. The term and car-age
message change that followed has its own rounds, above.

### Narrower inputs, no payment bar, new slider ends, round 2 — 2026-11-26
No findings.

### Narrower inputs, no payment bar, new slider ends, round 1 — 2026-11-26
| Finding | Rule | Severity | Action |
|---|---|---|---|
| The acceptance-criteria rows for US-6 AC5–7, AC12 and US-2 AC7, and the rule plan's N1 / S3 line, still described the 20.000.000 end, the down payment to the price, and the bar | AC (US-6 AC5, AC6, AC12; US-2 AC7), plan vs screen | 2 | Fixed: the rows describe the built screen, the N1 / S3 line notes the removal, and the change section names the older lines it overrides |

Also fixed, not a rule finding: the stylesheet's comment and `.page-intro p` rule for the removed
instruction line. Needs user test, from the review: whether people can set a price by dragging a
shorter track (one pixel is more than 100.000 kr.), whether the slider looks broken when it greys
out while a price is retyped, whether a thumb parked at the top end with a down payment between
97% and 100% reads as a mismatch, whether the wide results card at 1366 px is easy to read across,
and whether people on phones find the payment below the inputs.

### Payment fee in the monthly payment, round 1 — 2026-11-22
One finding (severity 2, US-2 AC7): the compact bar showed the payment without the fee
statement. Fixed: a short form in the bar, with more room kept under the page below 360 px (self-check
above). Needs user test: whether "Með greiðslugjaldi, 120 kr. …" is read as already included, not on
top; whether people who will not pay by direct debit see that their fee may differ; whether hand
checkers distrust total interest, now 120 kr. × term below payment × term − principal (P5).

### Payment fee in the monthly payment, round 2 — 2026-11-22
The bar fix holds. One finding (severity 1, plan vs screen): the rule table still called N7/S2 not
changed and did not cover the bar's line; fixed (N4/S1, N6/S8, N7/S2, N8 rows). Needs user test:
whether the bar's 0.75rem line is read at all, and as included; whether the bar's third line on
phones below 360 px crowds the inputs. Round 3: no findings.

### Principal and registration fee, round 1 — 2026-11-22
US-2 AC1 and AC4–AC7 met, and the rule lines hold on the screen. One finding (severity 1, plan vs
screen): the US-1 AC2 row did not name the payment-fee note; fixed. The reviewer's notes were
applied: the acceptance table's introduction names both self-checks of the day, and the plan now
gives the true reason the note has no amount (the contract carries none). Needs user test: on a
phone the compact bar shows the payment without the note, so whether someone reading the bar
learns the fee is left out; and whether the bare phrase is read as being about the payment above.
Round 2: no findings.

### Term message after fee schedule no. 95, round 1 — 2026-11-22
AC7 and AC8 met, and the plan's rule lines match the screen. One finding (severity 2, AC US-5 AC3
/ N9): past 84 months a used car above 80% is told 84, though 72 applies. It is an engine
question, not caused by this change, and is under "For human decision". The reviewer's notes were
applied: the US-1 AC3 and AC4 rows now say they were re-checked on screen, and the US-5 AC8 row
carries the date. A further round would only report the same engine question, so none was run.
Needs user test: whether a muted payment reads as "not an offer" when it is as large as a typed
1-month term makes it (4.072.829 kr.).

### Empty down payment and Nýr / Notaður, round 1 — 2026-11-15
No findings. Not verified by review or self-check: Safari, Firefox and the phones' own fonts. The
reviewer pointed out that a browser not applying `display: contents` to the fieldset would stack
the type pills; the pills were made `inline-flex` so they wrap instead (self-check above). That
change was not re-reviewed.

### Down payment share and headings, round 1 — 2026-11-15
No findings. The reviewer noted that the "Acceptance criteria" heading had been lost when the
change section was inserted; it is restored.

### Vehicle choices, round 3 — 2026-11-15
Round 2's fixes held and nothing new was found.

**Result after three rounds:** 4 findings remain, all carried over from round 1 and none
caused by the round fixes:
1. The car-age message names nothing to change in the over-80% band (AC US-5 AC3, N9;
   severity 3). Contract gap 1, for human decision.
2. Delete does nothing at a thousands dot, and Backspace steps over it (S7/N3, N4/S1;
   severity 2). Declined by the owner.
3. "x% af kaupverði" disappears without `LoanFigures` (AC US-6 AC4; severity 2). Contract gap 2,
   for human decision.
4. The card's first group has no heading while the second keeps "Fjármögnun" (S1/N4;
   severity 1). For human decision.

### Vehicle choices, round 2 — 2026-11-15
Round 1's fixes held. Its four open findings carried over unchanged: the car-age message (3) and
the disappearing down-payment share (2) are the contract gaps, the Delete key at a dot (2) is
declined by the owner, and the card's headings (1) are for human decision.

| Finding | Rule | Severity | Action |
|---|---|---|---|
| Segoe UI draws 500 as semibold, so on Windows the selected pill was no heavier than the rest, and the plan's "bold" selected state rested on colour alone | N1/S3, S2/N7, plan vs screen | 2 | Fixed: pills rest at 400, so the 600 label is heavier on every platform; the width copy already reserves it. Measured and seen (self-check) |
| In high contrast a selected pill's border doubled to 3 px, so it still widened and could rewrap the row | S7/N3, plan vs screen | 1 | Fixed: the selection is a 3 px Highlight ring drawn over the pill's own border, taking no space at any zoom; focus keeps its outline. Measured with the forced-colors rules applied (self-check) |

### Vehicle choices, round 1 — 2026-11-15
| Finding | Rule | Severity | Action |
|---|---|---|---|
| A used car aged 12–19 at over 80% is told no term is possible, with nothing to change, though an 80% loan would allow one | AC US-5 AC3, N9 | 3 | For human: contract gap 1, open since 2026-11-02. Not caused by this change |
| At a thousands dot, Delete removes the dot and gets it back, so nothing happens; Backspace steps over it | S7/N3, N4/S1 | 2 | Declined (owner decision, 2026-11-15): the owner judged that a field staying the same is fine at a dot, and that making the key skip the dot to delete the digit past it does not make sense. Still counts as remaining |
| The term field took the thousands note: a typed "2.5" said the dots are added automatically, never true for 6–84 months; the plan said the term never reaches four digits | N9/S5, plan vs screen | 2 | Fixed: the note follows `IsAmount`, so the term and car age get "Aðeins heilar tölur, án kommu."; the plan's claim is corrected (the term is grouped from 1.000) |
| "x% af kaupverði" disappears whenever the engine returns no `LoanFigures` | AC US-6 AC4 | 2 | For human: contract gap 2, open since 2026-11-02. Not caused by this change |
| A selected pill turns semibold and widens, which can rewrap the row and move the cards | S7/N3 | 1 | Fixed: an invisible semibold copy of each label gives every pill its selected width from the start; measured stable (self-check) |
| The card's first group has no heading while the second keeps "Fjármögnun" | S1/N4 | 1 | For human: already listed below; comes from the requested removal of "Bíllinn" |

### Less scrolling, round 3 — 2026-11-10
| Finding | Rule | Severity | Action |
|---|---|---|---|
| Typing past a field's digit limit was silent, though a too-long paste now had a note ("2015" typed into the car age left "20" with no word why) | N1/S3, N4/S1 | 2 | Fixed after the last round: a refused extra digit shows the same note as a too-long paste, "Of margir tölustafir fyrir þennan reit." Checked on the running screen. Not re-reviewed |

**Result after three rounds:** 1 finding remained (severity 2), fixed after the last round
without another review. Needs user test, from the rounds: whether "x% af kaupverði" is found
under the label; whether the reserved empty line under each slider on a phone reads as uneven
spacing; whether the share centred between the slider ends on a wide card could read as a scale
mark (it moved under the label in round 1); whether the denser card still feels calm and the
warmer palette keeps the sense of trust; whether "Of margir tölustafir" leads someone who
entered a model year to enter an age.

### Less scrolling, round 2 — 2026-11-10
| Finding | Rule | Severity | Action |
|---|---|---|---|
| One paste refusal for every field and cause: a year pasted into the car age was called "not a number", and the amount example could not be entered in the months or years fields | N9 / S5 | 2 | Fixed: a readable paste with too many digits (and, after round 3, a typed extra digit) says "Of margir tölustafir fyrir þennan reit."; an unreadable one gets the amount example only in the krónur fields (an explicit `IsAmount` on them) and "Sláðu inn heila tölu." in the months and years fields. Checked on the running screen |
| The down payment slider never announced "x% af kaupverði"; only the text field was described by it | S2 / N7, AC US-6 AC4 | 2 | Fixed: the slider is described by the same hint (with the marker, where there is one). Checked on the running screen |

### Less scrolling, round 1 — 2026-11-10
| Finding | Rule | Severity | Action |
|---|---|---|---|
| A focused slider's outline crossed the end labels and the status in the line below | S2/N7 | 2 | Fixed: focus is a solid ring round the thumb (blue with a surface gap, 3:1 or better), placed after the hover rules so it stays under the pointer; the line below starts under the ring. In forced colours the native slider keeps its outline and the line steps down clear of it |
| "x% af kaupverði" was hidden while a notice or a refusal showed | AC US-6 AC4 | 2 | Fixed: the hint moved under the label, in the row's own height, so a notice never takes its place. The car-age hint moved the same way |
| On narrow cards the status line collapsed when a notice expired, moving the sliders below; a wrapping notice did the same on wide cards; the plan claimed nothing above a slider was conditional | S7/N3 | 2 | Fixed: the line under each slider keeps one line's height on every width (two on the narrowest cards), notices and refusals were shortened to one line ("Útborgunin er aftur sú sem þú valdir.", "Þetta er ekki tala. Dæmi: 4.500.000"), and the plan's claim corrected |
| The refusal's live region was `display: none` until filled, so a screen reader might not announce it | S2/N7, N1/S3 | 2 | Fixed: the refusal span is always rendered; only the notice is hidden while empty or while a refusal shows |

### Round 1 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| The car-age message cannot say which band failed: no 80% threshold, no "raise the down payment", and the 0-term wording suggested another ratio would help in the C2 band | AC US-5 AC3, N9 | 3 | Partly fixed, and the round-1 wording overstated the cap (round 2, finding 1). The rest is a contract gap, for human decision (below) |
| "x% af kaupverði" disappears when the engine returns no `LoanFigures` (an empty field, down payment ≥ price, input out of bounds) | AC US-6 AC4 | 2 | Contract gap, for human decision (below). The UI may not compute it |
| Tabbing through the down payment after a price cut made the cut value the remembered one | S6/N3 | 2 | Fixed: leaving a field counts as a choice only if the user typed in it |
| The restore note could be untrue, and stayed up after the user set the down payment | N1/S3 | 2 | Fixed: three wordings (cut, back to your choice, raised with the price), and the note and highlight clear when the user acts |
| On a phone, messages sat below every input | S8/N6 | 2 | Fixed: on narrow screens each message is repeated beside the input that fixes it (down payment or term) |
| Screen readers were not told a message appeared | S2/N7 | 2 | Fixed: a polite live region announces added messages only |
| A refused comma or paste was silent; other number formats were misread | S5/N5 | 2 | Fixed: a note says why; a paste is taken only if it reads as an Icelandic amount, otherwise refused |
| Slider touch area 32 px | S2/N7 | 2 | Fixed: the input is 44 px tall, thumb 24 px |
| Total interest lost its row when there is no payment | AC US-2 AC1 | 1 | Fixed: the row stays, with "—" |
| An over-long term quoted the engine's 1.200-month bound | N9, N4/S1 | 1 | Fixed: "Lánstíminn er of langur. Styttu lánstímann." (and the same for the price bound) |

### Round 2 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| The round-1 car-age wording stated the over-80% cap as the rule for every used car, and told a 12–19-year-old car at 85% that no term was offered, though at 80% one is | AC US-5 AC3, N9 | 3 | Wording fixed to what holds in both bands: "Miðað við núverandi forsendur mega aldur bílsins og lánstíminn samanlagt ekki vera meira en 12 ár…", and with no term left, "…enginn lánstími er í boði miðað við þessar forsendur". It no longer claims a universal cap or sends anyone to a change that cannot help. It still cannot offer the down payment as the fix in the C1 band, which stays open as a contract gap |
| On a phone, a message appearing beside a slider moved the slider mid-drag | S7/N3 | 2 | Fixed: the repeated messages come after the slider and its end labels |
| The "no loan" reason was not repeated beside the down payment on a phone | S8/N6 | 2 | Fixed: it is now |
| A typed dot got the comma note | S5/N9 | 2 | Fixed: a dot says the dots are added automatically, a comma says whole numbers only, anything else says digits only |
| Windows high-contrast mode would lose the selected option, the slider fill and the marker | S2/N7 | 2 | Fixed: in forced colours the selected option gets a system-colour outline, the sliders render natively and the marker uses a system-colour border |

### Round 3 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| Keyboard focus on sliders and choices was only a 35%-alpha halo (about 1.8:1), and vanished in Windows high contrast | S2/N7 | 3 | Fixed after the last round: a solid accent outline on every focusable control, and in forced colours selection is a border and focus an outline, so both show. Not re-reviewed |
| Content above the down-payment slider still changed height mid-drag: the percentage line vanishing at the price end, and the change notice appearing or expiring | S7/N3 | 2 | Fixed after the last round: one fixed-height status line above each slider shows a refusal, else a notice, else the hint, and input errors moved below the slider. Checked on screen: the slider no longer moves. Not re-reviewed |
| The "dots are added" note was untrue in the car-age field | S5/N9 | 2 | Fixed after the last round: a short field calls a dot a decimal point and says whole numbers only, and the note stays up while the user keeps typing. Not re-reviewed |

**Result after three rounds:** 3 findings remained, the most severe a 3. All three were fixed
after the last round without another review. Two contract gaps stay open for human decision
(below).

### Colours and dark mode, round 1 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| After Blazor's enhanced navigation the server HTML could put back an unpressed toggle and no theme | N1/S3, S7/N3 | 2 | Fixed: the theme is applied again after `enhancedload`. Checked: dark survives the error page and its link back |
| Every click saved a choice, so there was no way back to following the system | N3/S7 | 2 | Fixed: choosing the theme the system gives forgets the choice. Checked: after clicking back to light, the page follows the system to dark |
| In Windows high contrast the toggle did nothing and looked broken | S2/N7, N1/S3 | 2 | Fixed: hidden in forced colours |

### Colours and dark mode, round 2 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| The plan said nothing switches on its own once chosen, but choosing the system's theme means following the system again | S7/N3 (plan vs screen) | 1 | Fixed: the plan now describes what the screen does. The behaviour is the round-1 fix and stays |

### Colours and dark mode, round 3 — 2026-11-02
No findings.

### Colour brief, round 1 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| A text replace damaged the forced-colours focus rule: focused choices and sliders lost their CanvasText outline | S2/N7 | 2 | Fixed: the selector list is restored and the stray hover rule removed |
| The slider-thumb hover halo was about 1.16:1; a pressed toggle showed no hover | N1/S3 | 1 | Fixed: the halo uses the translucent blue focus colour; a pressed toggle's border thickens on hover |
| "Layout and tone" still described a teal control colour | plan vs screen | 1 | Fixed |

The reviewer noted, without severity, that the brief's "sliders and inputs in the main colour"
could also mean blue edges at rest. That would make rest, hover and focus look nearly the same,
against the brief's own "clear focus and hover states". So fields rest neutral and turn blue when
the user points at or enters them. Left to the requester.

### Colour brief, round 2 — 2026-11-02
| Finding | Rule | Severity | Action |
|---|---|---|---|
| The dark-mode change's N4/S1 row still said teal for controls and focus | plan vs screen | 1 | Fixed: the row notes the brief moved controls and focus to deep blue |

### Colour brief, round 3 — 2026-11-02
No findings. Needs user test: whether the faint hover tint on an unselected choice in the light
theme is noticed (the text also darkens).

## Engine review

The engine stage's `engine-reviewer` loop.

| Round | Finding | Sev | Action |
|---|---|---|---|
| 1 | Lykill's general rate table untested at its 90% edge | 3 | Fixed: `LykillPricingBoundaryTests`, every §5 and §6 band edge through the service |
| 1 | Each price and its gap come from two calls; the default rates and the fee band fallback still exist in the Domain | 2 | Declined at first: the fix rewrites existing Domain tests, beyond the agreed scope. Fixed after a human decision: each lookup returns its price or null, the gap is derived from the same lookup, and the default rates are gone |
| 1 | The guarantee test's priced extremes were never checked as priced | 2 | Fixed |
| 1 | The term limit is stated in `Evaluate` and in `MaximumLoanPeriodInMonths` with no test holding them together | 2 | Fixed: `LykillLongestTermTests`, plus Domain agreement theories in round 2 |
| 1 | `OriginationFeeSettings.MinimumContractMonths` defaults to 1, so a lender set up without it prices terms its schedule lacks | 2 | Declined at first for the same reason; fixed after the same human decision: the setting is required |
| 2 | A used-car limit longer than the general one was reported as the longest term | 2 | Fixed |
| 3 | An empty rate tier list was accepted and reported a 0–0% gap | 2 | Fixed after the last round: the constructor rejects it. Not re-reviewed |
| 3 | `MinimumContractMonths` was checked against the longest fee tier, so it could make the lower bands unreachable | 2 | Fixed after the last round: it must fall inside the shortest tier. Not re-reviewed |

Result after three rounds: 2 findings remained (both severity 2), and both were fixed after
the last round without another review.

### Down payment share, engine review — 2026-11-15

The engine part of closing contract gap 2: `CalculateLoanFigures(purchasePrice, downPayment)`.

| Round | Finding | Sev | Action |
|---|---|---|---|
| 1 | The share still disappeared at down payment = price, the slider's top and where the screen cuts the down payment to | 3 | Owner decision (2026-11-15): it shows 100% there. The call returns (0, 0, 100) at equal amounts, null above the price; the contract states the exception |
| 1 | A contract heading still said `LoanFigures` came "once per request" | 1 | Fixed: the heading names both sources |
| 2 | The interface summary said null for every input error, contradicting the equal-amounts exception | 2 | Fixed |
| 2 | The null theory's name claimed every input error gives null | 1 | Fixed: renamed to the cases it holds |
| 3 | No test held equal amounts above the price cap at null, so the exception could grow to lift the price's own error unnoticed | 2 | Fixed after the last round: a row in the null theory. Not re-reviewed |

Result after three rounds: 1 finding remained (severity 2), fixed after the last round without
another review. Two of the five review runs stalled with no report and were run again.

### Down payment slider ends, engine review — 2026-11-26

The engine part of US-6 AC6 as changed on 2026-11-26: `CalculateDownPaymentSliderEnds` (replaced
on 2026-12-06 by `GetLenderLimits` and `IsValidPurchasePrice`).

| Round | Finding | Sev | Action |
|---|---|---|---|
| 1 | The new contract section split "Engine entry point", so the outcome table read as part of it | 2 | Fixed: the section moved below the guard paragraph |
| 1 | The slider's 150.000 kr. bottom end (A2) stayed a UI constant while its top end came from the engine | 2 | Declined at first as outside the request; fixed after a human decision: the engine reports both ends, the bottom end is the lowest minimum down payment among the lenders (`IDownPaymentMinimum`), and a top end not above it is null, so the UI makes no comparison |
| 1 | One optional error added through an array and LINQ | 1 | Fixed |
| 1 | A test name stated a state the test does not set up | 1 | Fixed |
| 3 | Two CRLF files were saved as LF, so every line showed as changed | 1 | Fixed after the last round: both are CRLF again and the diff shows only the added lines. Not re-reviewed |

Result after three rounds: 1 finding remained (severity 1), fixed after the last round without
another review. The reviewer suggested two guardrails, not acted on: a public-API approval test on
`CarLoan.Application`, and a `.gitattributes` that fixes line endings.

## For human decision

- **The combined-years limit at 80% or less, for a car too old at any ratio (UX round 2,
  2026-12-09, severity 2, N9 / US-5 AC3).** Above 80%, a car 20 years or older is told the 12
  years of its band and that 80% or less opens nothing either, but not why: the limit there is 20
  years (C2), and `CarAge` carries only the failing band's `MaximumCombinedYears`. Stating the 20
  needs the contract to carry the combined-years limit at or below the threshold; the UI does not
  supply the number. **Settled 2026-12-10 by the owner:** the contract gained it (change of that
  date, above).

- **Two contract gaps found moving the display logic (2026-12-06). Both settled the same day.**
  1. **Decided by the owner:** the status line "Stenst lánareglur Lykils" keeps the lender's name
     written out in the genitive, in the wording. As raised: the line needs the genitive, and the
     contract's `LenderName` is the nominative ("Lykill").
  2. **Resolved by the contract:** the engine gained `OffersFeeDiscount(vehicleCategory)`, and the
     amount-saved row follows it (self-check above). As raised: the fee's discount flag came only
     with an origination fee, so with no fee (a term past the schedule, an input error, an empty
     field) it could not say whether the row shows, while US-2 AC2 shows it for V2 and V3 always.

- **The term limit a used car above 80% is told (UX review of the term message, 2026-11-22,
  severity 2, AC US-5 AC3 / N9). Settled 2026-12-06 by the contract:** `MaximumLoanPeriod` now
  reports the limit that applies to the loan, so the term message says 72 with its 80% (self-check
  "UX review fixes after the engine's term and car-age change"). As first raised: typed past 84 months, a used car above 80% financing is told
  "Lengsti lánstími er 84 mánuðir" by the term rule and "Lykill veitir lán til að hámarki 84
  mánaða" by the payment area, while the limit that applies to it is 72 (T3), as the slider marker
  shows. Shortening to 84 brings the T3 message and a second change. The cause is in the engine:
  `MaximumLoanPeriodValidator` reports the general limit before it checks the used-car band, and
  the contract does not say which limit the rule reports when both are exceeded. Choosing 72 on
  the screen would be eligibility logic, so the UI leaves it. Not caused by this change: the old
  "6 til 84" wording gave the same 84.

- **UX review round 1, contract gaps.** Two fixes need the API contract to carry more, which
  the UI skill says to raise rather than work around:
  1. **Settled 2026-12-06 by the contract:** `CarAge` carries
     `MaximumLoanPeriodMonthsWithinThreshold` exactly when the ratio is above the threshold, and the
     car-age messages use it (self-checks of 2026-12-06). As first raised: a `CarAge` failure should
     say which band it is in (above the used-car threshold or not), so
     the message can name the 80% threshold and offer "raise the down payment" in the C1 band
     only. Comparing the ratio to the threshold in the UI would be eligibility logic.
  2. **Settled 2026-11-15:** the owner chose to keep the share, and the contract gained
     `CalculateLoanFigures` (see the change of that date). As first raised: the down payment
     percentage should be available whenever the price and down payment are
     valid, so "x% af kaupverði" never disappears. Two parts differ. With the down payment at or
     above the price, or another value out of bounds, the engine answers `InvalidRequest`, which
     could carry the figures. With an empty field, such as the car age just after switching to used,
     the UI sends no request at all, because `LoanRequest` cannot carry an empty value. That needs
     either a separate figures call on the contract or a request that allows a missing value.


- **The input card's headings (2026-11-15). Settled the same day:** the owner removed
  "Fjármögnun" too, so both groups go without a heading. As first raised: with "Bíllinn" removed
  by request, the card's first group (car age, price) has no heading, while the second keeps
  "Fjármögnun" (S1/N4). Reported again in review round 1 of the change, severity 1.
- **Dots while typing and US-6 AC13 (2026-11-15). Settled the same day:** the owner judged that
  a dot does not change the value, so AC13 is met and the story stays. As first raised: AC13 says the screen shall not change a
  value while the user is still typing it. The dots added while typing change the text in the
  field but never a digit. `ux-reviewer` counts AC13 as met, since Language 2 asks for that
  format. If "value" means the text in the field, the story and the requested behaviour
  disagree, and one of them has to change. The story is left as it is.
- **Story 12, car age counting.** `lykill.md` §4.3 does not say what the car's age is counted
  from (first registration or model year) or how part years round. That decides C1/C2 near a
  limit. It belongs in `lykill.md`, then in the field's help text.
- **Story 15, criteria form.** The stories use "WHEN … SHALL" without a starting state, while
  `definition-of-done.md` asks for Given/When/Then. The settlement above stands in for the
  missing scenarios until the story file is updated.
