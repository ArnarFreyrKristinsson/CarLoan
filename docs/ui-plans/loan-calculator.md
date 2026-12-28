# Loan calculator

**Story:** US-1 to US-6 in `docs/spec/user-stories.md`
**Status:** built and reviewed. Last change 2026-12-10 (owner decision): a car too old for any term
at any ratio is told both car-age limits, 12 and 20 years, from the engine. Since 2026-12-06 the
display logic lives in `CarLoan.Presentation`, and the engine reports the term limit that applies
and the term within the 80% threshold, which the term and car-age messages use.

## Story review settlement

`ux-reviewer` reviewed the stories before building (2026-11-02): 15 findings. The story file
defines correct, so it is not rewritten; the screen and engine are built to this settlement. Human
decisions: the contract change (1, 3), the down payment after a price cut (6), the first car age (8).

| # | Finding | Sev | Settled as |
|---|---|---|---|
| 1 | The stories need figures the contract does not carry | 4 | The contract gains them: loan amount, financing ratio rounded up to one decimal, down payment percentage (100 − that ratio, so Language 5 is the engine's), financed amount, total interest (P5), whether the loan is accepted, and the reasons a price is missing. Human decision: `MonthlyPayment`, `InterestRate` and `OriginationFee` become nullable, null exactly when the lender's schedule has no price for the terms. |
| 2 | The term marker needs eligibility logic, edge cases undefined | 4 | The engine reports the longest term the term and car-age rules allow. The marker shows when that is from 6 up to 83 months. At 84 it is not shown (AC10's "moves to 84" means the marker leaves the slider). Below 6, or when there is none, there is no marker; the rule message says what to change. |
| 3 | "Always show" against "can't be calculated" | 4 | Every US-2 row is always on screen. A figure the lender has no price for shows "—", never a number: above 90% financing the interest rate. Past the fee schedule (over 84 months since schedule no. 95, outside 6–84 before it): the fee rate, fee, amount saved and principal (the financed amount before 2026-11-22); the registration fee still shows. With no loan (down payment covers the price): every loan figure. Whenever a rule fails, all figures are muted with the payment, not only the payment. |
| 4 | No story covers `InvalidRequest` | 3 | An empty field: the results ask for that field and show no rule message. A price or term of 0, or a value above the contract's `Maximum…` constants: a plain message beside that field, and the payment area says why it can't be calculated. The fields take no more digits than those constants need. A down payment above the price while the user is still in the field: the "no loan" statement, until the user leaves the field (AC15). |
| 5 | "Digits only" against the Icelandic format and pasting | 3 | Typing inserts digits only. The dots already shown stay as separators while editing and are ignored when the value is read. The field is reformatted when the user leaves it. A paste keeps the digits before a decimal comma and drops "kr.", spaces and dots: "5.000.000 kr." gives 5.000.000, and "4.500.000,50" gives 4.500.000, never 450.000.050. Since 2026-11-15, by request: in the krónur fields the dots are added as the user types. |
| 6 | AC14 overwrites the down payment and never restores it | 3 | Human decision: the down payment the user set comes back when the price rises again (S6). A typed price cuts the down payment only when the user leaves the price field, never during a typing pause. |
| 7 | Which fee rate is shown | 3 | The rate as it applies, as in the reference table and Language 6: 1,60% for V3, 2,20% for V2 on 72–84 months. When F4 raised the fee to the minimum, the fee shows a "minimum fee" note, from an engine flag. A rate with more decimals shows them all: 1,125% for V3 on 36–47 months (fixed 2026-11-15; it showed 1,13%). |
| 8 | No car age on the first switch to used | 3 | Human decision: empty, and the results ask for the car's age until it is entered. |
| 9 | No boundary scenarios | 2 | The engine tests cover every limit in `lykill.md` (`LykillBoundaryTests` plus the pricing tests). The self-check walks a sample of them on the screen. |
| 10 | Rule message and "can't be calculated" can repeat | 2 | Both show: the rule message says what to change, the one-line statement why there is no number. Two reasons at once are both named in the statement. One message per failing rule code. |
| 11 | Engine-side criteria, unmeasured timings | 2 | The rate and fee table choices are checked through engine tests and the figures they put on screen. Typing pause: 600 ms. Highlight: 2 seconds. |
| 12 | How car age is counted is not stated | 2 | For human decision (below). The field takes whole years, the only unit the contract has. |
| 13 | Combined years can round onto the limit | 2 | Car-age messages state the limit and what to change, not the computed total. |
| 14 | Slider definitions incomplete | 2 | Down payment slider steps of 10.000 kr., term slider steps of 1 month. A typed value off the step keeps its exact value, and the slider sits at the nearest step. The down payment slider is disabled at its minimum whenever it has no top end (US-6 AC6; before 2026-11-26, with a price under 150.000 kr.). |
| 15 | Criteria not in Given/When/Then | 2 | For human decision (below). Not rewritten here, because the story file defines correct. |

## Rule plan

Written before building. The design aim: the user should feel trust, clarity, calm, control and
taken seriously; every rule is read through it. Lines later changes override are named in those
changes, not rewritten here.

| ID | How this screen satisfies it, or why it doesn't apply |
|---|---|
| N1 / S3 | Every change recalculates at once: sliders and choices immediately, typing after a 600 ms pause or on leaving the field. The payment area always says which of three states it is in: available ("Stenst lánareglur Lykils"), not on these terms (muted, labelled), or cannot be calculated (with the reason). Feedback is modest for frequent actions (numbers change in place) and substantial for the rare system-made change: the down payment field is highlighted for 2 seconds and a note says why. (A compact payment bar on narrow screens was removed 2026-11-26.) |
| N2 | Icelandic throughout, in the lender's vocabulary (kaupverð, útborgun, lánsfjárhæð, fjármögnunarhlutfall, lántökugjald, vextir), kr. and %, terms in months. Icelandic number format, whole krónur. Inputs in the order a buyer thinks: the car (type, new or used, age, price), then the financing (down payment, term). No rule IDs, field names or codes anywhere. |
| N3 / S6 / S7 | Nothing is committed and nothing is destructive. Every input is changed back the way it was changed. Switching new → used → new restores the car age. A down payment cut by a lower price comes back when the price rises (human decision). A typed value outside a slider's range is kept, and the term marker never caps the slider. The only change the screen makes on its own is that down payment cut, and the screen says so. Undo/redo: not applicable, as nothing is committed. |
| N4 / S1 | One name per figure, in the figures list and in every message ("fjármögnunarhlutfall", US-5 AC5). The three slider fields are one component, so they look and behave the same; the two choices are one component. Same number format everywhere. Native radio groups and range inputs, so the keyboard follows the platform. |
| N5 / S5 | Fields accept digits only, and only as many as the engine's input bounds need. Sliders are bounded. The down payment cannot stay above the price. The term marker shows the longest allowed term before the user crosses it. Out-of-range values are kept, never corrected silently. |
| N6 / S8 | All inputs and all figures are on one screen at once. Slider ends are labelled, the down payment shows its percentage beside it, and the marker labels the longest term. Messages repeat the limit, so nothing must be remembered from elsewhere. |
| N7 / S2 | Sliders for exploring, typed fields for an exact number (the accelerator), arrow and Page keys on sliders. Layout from 320 px up, every control reachable and operable by keyboard with a visible focus ring, labels tied to inputs, results in a polite live region, touch targets at least 44 px, AA contrast, reduced motion respected. Icelandic only, as the stories require. |
| N8 | One emphasised number (the payment). The figures are a quiet list. Messages appear only when a rule fails. No decoration, no marketing copy. One short footnote says what the numbers are based on and that they are not a loan offer. |
| N9 | Each message says what is wrong, the limit, and what to change, in plain Icelandic (US-5 AC3). "Can't be calculated" always says why. |
| N10 | No separate help: labels and the hints on the two fields that need one (car age in whole years, down payment as a share of the price) carry it. The footnote says where the numbers come from. |
| S4 | Each change ends with a clear result state, so the user knows when the loan works: "Stenst lánareglur Lykils", or the reasons it does not. |

### Layout and tone

The vehicle type and new-or-used choices sit above the card as two sets of pill buttons. In the
card, the inputs on the left: car age (used cars only) and price, then the down payment and term.
Results on the right: the monthly payment is the one large number, with total interest beneath it
and a plain status line; then the messages, only when a rule fails; then the figures as a quiet
list.

Palette per the colour brief (below): off-white surfaces and slate text, one deep blue for every
control, the selected state and focus, and warm teal only on the available monthly payment. A loan
not on these terms gets amber, not red: the screen informs rather than scolds. Red only for a value
the engine cannot evaluate at all. System font with tabular figures, so numbers don't jitter. No
imagery, no marketing copy, no exclamation marks. One footnote says what the numbers rest on and
that they are not a loan offer: that honesty earns trust.

The UI decides only which engine fact to show and how to word it: a figure or "—", one of three
payment states from the result's nulls and `IsAccepted`, one message per failed rule code. It
computes no figure.

### Change: colours and a dark mode (2026-11-02)

Requested: colours carrying trust, clarity, calm, control and being taken seriously, and a dark mode.

| ID | How the change satisfies it |
|---|---|
| N1 / S3 | The theme switches at once, and the toggle shows its state (`aria-pressed`, filled when dark is on). |
| N3 / S6 / S7 | The visitor decides. The page follows the system setting until they choose; the choice is remembered in their browser, and choosing the theme the system gives forgets it, so the same toggle is the way back to following the system. The theme is applied again after Blazor's `enhancedload`. In Windows high contrast the toggle is hidden. |
| N4 / S1 | One set of colour tokens, the same meaning in both themes: deep blue for controls and focus (teal before the colour brief), teal only on the payment, green for "stenst", amber for "not on these terms" and limits, red only for a value the engine cannot evaluate. Shadows and the reconnect overlay use theme tokens. |
| N8 | Dark is deep slate, not black; the accent is lifted only enough to keep its contrast. Nothing new competes with the payment. |
| S2 / N7 | Every text colour is WCAG AA (4.5:1) on every background it sits on, and control edges and focus 3:1 or more, in both themes; computed, not eyeballed. Native controls follow the theme (`color-scheme`). |

### Change: the colour brief (2026-11-02)

The requester set the palette: deep blue main colour (#1E4D8C) for trust; off-white backgrounds
(#F7F9FB) and slate text (#1F2933) for calm; one warm teal accent (#0F8B8D) only for what to look
at, the monthly payment; sliders and inputs in the main colour with clear focus and hover states;
no gradients, neon or playful colours, status colours only for meaning; dark mode on slate
(#121820) with lighter versions of the same blue and teal. Fields rest neutral and turn blue on
hover or focus, so rest, hover and focus stay distinct (the brief's "in the main colour" could also
mean blue edges at rest: left to the requester).

| ID | How the change satisfies it |
|---|---|
| N8 | One accent with one job: teal marks the available monthly payment, nothing else. Every other element is neutral or the main blue. Muted, the payment turns grey. |
| N4 / S1 | Main blue means "a control you work" in both themes; green, amber and red keep their meanings. |
| N1 / S3 | Every control answers the pointer: text fields take a blue border on hover, slider thumbs a translucent blue halo on hover and fill while dragged, choices a blue border, the toggle a blue border (thicker when pressed). Focus is a solid outline. |
| S2 / N7 | All text pairs AA and control edges 3:1 in both themes, computed. Teal in light is about 4:1, AA for large text only, so it is used on the payment's large bold figure and nowhere smaller. |

### Change: less scrolling, and a softer, warmer light theme (2026-11-10)

Requested: as little scrolling as possible, using Lykill's own calculator as support for density
only (its "see more" fold is not used, since US-2 AC1 has every figure always on screen; its apply
button is out of scope), while following these rules. The results panel stays as it is, by the
requester's choice, changing only where a rule needs it. The light theme becomes softer and warmer
without losing trust, clarity, calm, control and being taken seriously.

| ID | How the change satisfies it |
|---|---|
| N1 / S3, N6 / S8 | On a laptop the inputs and the payment are in view together. No figure is folded away; slider ends, the down payment's share and the marker stay visible. |
| N3 / S6 / S7 | Nothing in a field changes height while its slider is dragged, and a notice coming or going moves nothing: the hint sits under the label in the row's own height, its line kept while empty; the refusal or notice has one fixed-height line below the slider, beside the end labels (two lines on the narrowest cards). The term slider reserves its marker space. Notices and refusals are one line ("Útborgunin er aftur sú sem þú valdir.", "Þetta er ekki tala. Dæmi: 4.500.000"). |
| N7 / S2 | Touch targets stay 44 px; no text got smaller. Focus on a slider is a solid ring round the thumb (blue with a surface gap, 3:1 or better), after the hover rules; the line below starts under it. In forced colours the native slider keeps its outline and the line steps down clear of it. The refusal's live region is always rendered; only the notice is hidden while empty or while a refusal shows. Every light pair recomputed: text 4.5:1 or more, control edges 3:1 or more. |
| N8 | One card for the inputs instead of two, less empty space, nothing added. Warmer neutrals, the same single teal accent and deep blue. |

Light palette (the brief's off-white and slate become warm; blue #1E4D8C and teal #0F8B8D stay):
page #F6F3EE, surface #FDFBF8, subtle surface #F1ECE5, borders #E6E0D7 and #8B8275, text #272623,
muted #545049, quiet #635E56, softer warm shadows. Dark mode unchanged.

### Change: vehicle choices above the card, and a lighter page (2026-11-14–15)

Each step the requester's decision: the vehicle type and new-or-used choices move above the card,
without their labels ("Tegund bíls", "Nýr eða notaður") or the "Bíllinn" heading; the options are
rounded buttons with no box around each set; the instruction sits under the question at every
width; no header brand text or banner, the theme toggle kept top right on the page background;
thousands dots while typing; the "Það sem þarf að breytast" heading above the rule messages hidden.

- **Pills.** 44 px tall, fully rounded, thin border, regular text (weight 400). Selected: blue
  border, light blue fill, semibold (600) blue text; in high contrast a 3 px Highlight ring drawn
  over the pill's own border, taking no space. An invisible semibold copy of each label gives every
  pill its selected width from the start, so selecting never widens a pill or rewraps the row.
  Hovering an unselected pill turns its border blue. Pills are `inline-flex`, so they wrap (never
  stack) even where a browser ignores `display: contents` on a fieldset.
- **Choice names.** Each set is a native radio group, named by a visually hidden legend.
- **Typing.** Price and down payment get their thousands dots as the user types, the caret staying
  after the same digit. The term takes up to four digits (the engine's 1.200-month bound), so a
  term of 1.000 or more is grouped too; car age never reaches four digits.
- **Refusal notes.** In the krónur fields a typed dot gets "Punktarnir bætast við sjálfkrafa.";
  in the term and car age a dot means a decimal point: "Aðeins heilar tölur, án kommu.". The note
  follows `IsAmount`. A readable paste with too many digits, or a typed extra digit, gets "Of margir
  tölustafir fyrir þennan reit."; an unreadable paste gets the amount example only in the krónur
  fields and "Sláðu inn heila tölu." in the months and years fields. A comma says whole numbers
  only; anything else says digits only; the note stays up while the user keeps typing.
- **Rule messages.** No visible heading; it stays as visually hidden text naming the region.
- **Delete and Backspace at a thousands dot.** Delete at a dot does nothing and Backspace steps over
  it: declined as a finding (owner decision, 2026-11-15), still counted as remaining.

### Change: the down payment's share stays, and no headings in the card (2026-11-15)

Owner decisions: the share "x% af kaupverði" stays whenever price and down payment are filled in,
whatever the other fields hold, read from the engine's `CalculateLoanFigures`; at a down payment
equal to the price it reads "100,0% af kaupverði"; above the price, or with no price, there is no
share. "Fjármögnun" is removed too, so neither group in the card has a heading; one divider line
separates the car from the financing; the card keeps only its visually hidden "Forsendur" heading. The dots added while typing do not change the value, so US-6
AC13 is met. The share's line is reserved under the label, so it coming or going moves nothing, and
it describes both the field and its slider.

### Change: a share for an empty down payment, and Nýr / Notaður beside the last type (2026-11-15)

Owner's requests and details:
- **Empty down payment.** The share shows "0,0% af kaupverði", as a typed 0 does (the screen asks
  `CalculateLoanFigures` for 0 while the field is empty); the results still ask for the down payment.
- **Nýr / Notaður on narrow rows.** When the types wrap and "Rafmagn eða vetni" starts a line, Nýr /
  Notaður sits on that line, flush right. The type set's fieldset and option row are `display:
  contents`, so type pills flow in the shared row; Nýr / Notaður stays one box, never split, at
  least 1rem from the types (twice the gap between pills of one set). Below 440 px pill side padding
  drops from 1.1rem to 0.75rem, so the pair fits beside "Rafmagn eða vetni" on 375–430 px phones.
  Both sets keep native radio-group semantics and arrow keys.

### Change: the term message after fee schedule no. 95 (2026-11-22)

Schedule no. 95 prices the fee from 1 month (FR1), so the engine's fee gap for the term is 1–84,
while T4 still declines under 6 months. "1 til 84 mánaða" would be false; the owner chose "loans are
offered for at most 84 months" (US-5 AC8). The message uses only the gap's maximum: it neither
hardcodes 6 nor joins T4 to the gap, which would be loan logic in the UI.

- **Over 84 months:** "Ekki er hægt að reikna mánaðarlega greiðslu" with "Lykill veitir lán til að
  hámarki 84 mánaða.", the same shape as the rate-gap reason; the term rule's message beside it.
- **1–5 months** (typed; the slider starts at 6): priced, so the figures show muted with the T4
  message (AC7), like any declined loan.

### Change: the principal and the registration fee (2026-11-22)

Owner decision, from Lykill's own calculator: the principal ("Höfuðstóll láns") is the loan amount
plus the origination fee plus the 1.500 kr. registration fee (RF1). The contract reports
`RegistrationFee`, and `Principal` in place of `FinancedAmount`.

- A "Þinglýsingargjald" row follows the origination-fee rows. The last row is "Höfuðstóll
  (lánsfjárhæð með lántökugjaldi og þinglýsingargjaldi)", in the owner's words, its value from
  `Principal`. The long label wraps; its value never does.
- No loan: both rows "—" (US-2 AC5). Past 84 months: the principal "—", the registration fee still
  1.500 kr. (US-2 AC6). Both follow settlement 3.

### Change: the payment fee in the monthly payment (2026-11-22)

Owner decision: the monthly payment includes Lykill's payment fee by direct debit (greiðslugjald,
120 kr., P6), as Lykill's calculator does; the contract reports it as `PaymentFee`. Total interest
counts the annuity alone (P5). Under the payment amount: "Með greiðslugjaldi, 120 kr. á hverjum
gjalddaga (beingreiðsla)." in the fee schedule's own words, the amount the engine's `PaymentFee`
formatted like any amount (the screen holds no fee of its own). It shows whenever a payment number
does (US-2 AC7), turns quiet with a muted payment (US-5 AC7), and is absent with no payment. Same
place, size and colour as any note; the payment stays the one emphasised number.

### Change: narrower inputs beside the results, no payment bar, new slider ends, two texts (2026-11-26)

Requested by the owner and settled with them:
- the price slider runs to 30.000.000 kr. (US-6 AC5);
- the down payment slider ends at 97% of the price (US-6 AC6); its bottom end is the engine's
  `GetLenderLimits().MinimumDownPayment`, and the 97% top end is display logic
  (`CalculatorSliders`, asking the engine `IsValidPurchasePrice`), since 2026-12-06;
- narrower sliders so the results stay beside the inputs, side by side down to 600 px, stacked
  below (owner decision);
- the compact payment bar is removed; on a phone the payment is at the top of the results, below
  the inputs, and the rule notes repeated beside each input are the feedback there (owner's choice,
  made knowing the payment is out of view while inputs are worked);
- the instruction "Breyttu forsendunum og niðurstaðan uppfærist strax." is removed, and the figures
  heading becomes "Sundurliðun mánaðargreiðslu" (owner's wording). No other text changes.

How: the input column is at most 22rem (the narrowest in which a field's label, its hint and its
10rem input box still share one row) and at most half the row; results take the rest. Cards stack
below 600 px; the repeated rule notes beside inputs show only when stacked. The types and Nýr /
Notaður form one row at every width, Nýr / Notaður flush right, wrapping as above. With no top end
(no price, a price input error, or a top end not above the bottom), the down payment slider is
disabled at its bottom end. A down payment above the top end is kept, the slider parked at its top
end, with no highlight (AC6, AC12). Touch targets stay 44 px; with a shorter track, typed fields and
arrow and Page keys stay the way to an exact number.

### Change: one card for inputs and results (2026-11-26)

Owner's request, no reviewer by their request: one card, the inputs in their narrow column and the
results in the rest, split by a quiet vertical line the card's full height (across, when stacked at
600 px and below). The results are not sticky. From 600 px up the payment is at the top of the
results column and scrolls with the page, in view while an input is worked only while that input
and the top of the card fit the window together. **Checked by the owner (2026-12-10):** on 1366 ×
657 with a used car (car-age row shown), the payment stays in view while the term slider is worked.

### Change: display logic in `CarLoan.Presentation` (2026-12-06)

A cleanup, nothing on screen meant to change. Display logic left `CarLoan.Web` for
`CarLoan.Presentation`, tested from the stories, the contract and these rules; components only bind
and branch on what it prepares:

- `CalculatorScreen`: inputs and starting state (US-1 AC4), the missing-input prompt, the request (no
  car age for a new car), fitting the down payment to the price and which notice says so (US-6
  AC14–15), the share (AC4), the term marker (AC8), whether the amount-saved row shows (from the
  engine's `OffersFeeDiscount`, US-2 AC2–3).
- `ResultView`: the payment's state, the figure rows, the messages and the input beside each, input
  errors beside their fields (all four), the payment-fee note (built from the fee as a figure of its
  own) and the status line (kind `MeetsLenderRules` or `NotOnTheseTerms`).
- `CalculatorSliders`, `SliderRange`: slider ends (price and term bottom ends from `GetLenderLimits`),
  clamping and position (US-6 AC5–7, AC12). A bottom end above the top end raises the top end to it.
- `FieldEditor`, `TypingRules`: when typing becomes a value (US-6 AC3, AC13, S6), digit limits from
  the contract's `Maximum…` constants (13, 4, 2; N5), which refusal note fits.
- `IcelandicFormat`, `ShownShare`, `TypedNumber`: formatting, display rounding, parsing.
- `Labels`, `LoanText`, `Notices`: the wording, keyed by message and notice kind.

Decisions settled in its reviews:
- Every figure a message states travels on its data (`Limit`, `Basis`, `Threshold`,
  `TermWithinThreshold`, and the 20 years), and the text is built from those alone, so a test checks
  each against the engine; the screen shows only the message. The marker's figure likewise.
- A rule or pricing-gap code the screen does not know shows in the results only, beside no input
  (a rule code as "lánar ekki á þessum kjörum").
  Input errors that read the same are listed once; each rule message shows once.
- `CommitPrice` and `CommitDownPayment` say what happens to the down payment's notice (`NoticeChange`
  with `Action` Keep, Clear or Show): the user setting the down payment clears it; a price change
  that moves it shows one; one that doesn't keeps the shown one. The component applies it and runs
  the timers.
- The page and the tests take the engine from `LoanEngine.Create()`; a test asserts exactly one
  lender result.
- "No loan" stays out of `InputErrorFor` and shows once beside the down payment, as its rule note.

### Change: term and car-age messages from the engine's new figures (2026-12-06 to 2026-12-09)

The engine reports the term limit that applies (`MaximumLoanPeriod`: the used-car band's 72 with its
80% threshold when tighter, even past 84) and, above the threshold, the longest term at 80% or less
(`CarAge`'s `MaximumLoanPeriodMonthsWithinThreshold`). The screen reads one fact from it,
`TermOutlook`: when the longest term is 0 and the car-age rule failed, lower financing opens a term
if the engine reports one within the threshold, otherwise no ratio does. Both the term and the
car-age messages take it, so they cannot disagree.

Each message states what is wrong, its limit, and only a change that can lead to a loan, and sits
beside the input whose change can fix it (S8; from 600 px up the notes beside inputs are hidden and
the results list carries every message):

| Case | Message | Beside |
|---|---|---|
| C1, a term left (8 years at 85%) | "Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki vera meira en 12 ár. Styttu lánstímann í 48 mánuði eða skemur, eða hækkaðu útborgunina: ef fjármögnunarhlutfallið er 80% eða lægra er hægt að fá allt að 84 mánuði." | term |
| No term above 80%, lower financing opens one (15 years at 85%) | "Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki vera meira en 12 ár. Bíllinn nær því hámarki einn og sér. Hækkaðu útborgunina: ef fjármögnunarhlutfallið er 80% eða lægra er hægt að fá allt að 60 mánuði." | down payment |
| Used-car term message, lower financing opens a term | "Á notuðum bíl með fjármögnunarhlutfall yfir 80% er lengsti lánstími 72 mánuðir, en miðað við aldur bílsins er enginn lánstími í boði við þetta fjármögnunarhlutfall. Hækkaðu útborgunina." | down payment |
| General-limit or minimum-term message, lower financing opens a term | the plain message ("Lengsti lánstími er … Styttu lánstímann." / "… Lengdu lánstímann."): the general limit applies at every ratio, and a term below the minimum still needs lengthening | term |
| Term messages when no ratio opens a term | the limit, "en miðað við aldur bílsins er enginn lánstími í boði fyrir þennan bíl. Lán fæst aðeins á yngri bíl." | car age |
| Car too old at any ratio, above 80% (since 2026-12-10, owner decision) | "Þegar fjármögnunarhlutfallið er yfir 80% mega aldur bílsins og lánstíminn samanlagt ekki vera meira en 12 ár. Ef fjármögnunarhlutfallið er 80% eða lægra er hámarkið 20 ár. Bíllinn nær báðum hámörkunum einn og sér, svo enginn lánstími er í boði fyrir þennan bíl. Lán fæst aðeins á yngri bíl." (both limits from the engine) | car age |
| Car too old at 80% or less | "… 20 ár … sama hvert fjármögnunarhlutfallið er", ending "Lán fæst aðeins á yngri bíl." | car age |
| Past 84 months above 80% | the used-car term message with 72 and 80%; the marker at 72. The payment area's "Lykill veitir lán til að hámarki 84 mánaða" stays: a different fact (no fee past 84, US-5 AC8 wording), and removing it would leave the missing payment unexplained (N9) | term |

"allt að" takes the accusative "mánuði". Messages above 80% for the same case open with the same
sentence and end with the same way out. Lykill never produces the general-limit-with-lower-financing
case: above 80% it reports the tighter 72-month band.

## Acceptance criteria

Checked on the running screen 2026-11-02, rows dated later re-checked or updated then. "Engine"
means the behaviour is proven by the engine tests and the screen only shows the result. Since
2026-12-06 every row is also asserted by `CarLoan.Presentation.Tests`.

| Criterion | How the built screen satisfies it |
|---|---|
| US-1 AC1 | Purchase price, down payment and term, each a typed field with a slider, the term in months. |
| US-1 AC2 | The payment is the one large number at the top of the results, only the payment-fee note under it, total interest and the status line beside it (2026-11-22). |
| US-1 AC3 | Reference example (used V3, 5 years, 5.000.000, 1.000.000, 84 months) shows 69.624 kr. (2026-11-22, with the payment fee; from the engine, not re-driven on screen). |
| US-1 AC4 | Opens on V3, new, 5.000.000 kr., 1.000.000 kr., 60 months, already calculated (88.326 kr., 2026-11-22). Rendered with it, so no empty first frame. |
| US-1 AC5 | Starting state shows no rule message; its loan passes every rule. |
| US-2 AC1 | Loan amount, financing ratio, interest rate, fee rate, fee amount, registration fee and principal always listed (2026-11-22); total interest under the payment, its row kept with "—" when there is no payment. A figure the engine has no number for shows "—". |
| US-2 AC2 | "Sparnaður á lántökugjaldi" for plug-in hybrid and electric/hydrogen, from `OffersFeeDiscount`. |
| US-2 AC3 | Not shown for petrol/diesel. |
| US-2 AC4 | Reference example: 4.000.000 kr., 80,0%, 20,0% (beside the down payment), 10,95%, 1,60%, 64.000 kr., 64.000 kr., 1.500 kr., 4.065.500 kr., 69.624 kr. with the 120 kr. payment-fee note, 1.772.872 kr. (2026-11-22; payment from the engine). |
| US-2 AC5 | Down payment = price: "Þinglýsingargjald" and "Höfuðstóll …" show "—" with every loan figure. |
| US-2 AC6 | Term 85: "Höfuðstóll …" "—", "Þinglýsingargjald" 1.500 kr. |
| US-2 AC7 | "Með greiðslugjaldi, 120 kr. á hverjum gjalddaga (beingreiðsla)." under any payment amount, quiet with a muted payment, none without a payment. |
| US-3 AC1–2 | One radio group with exactly the three types, one always selected, as pills above the card. |
| US-3 AC3–5 | Engine: rate table and fee discount per type (`LykillPricingTests`, `LykillPricingBoundaryTests`). Reference loan: 10,95% / 1,60% for V3, 11,65% / 2,20% for V2. |
| US-3 AC6 | Changing the type re-evaluates at once. |
| US-4 AC1–2 | New/used choice as pills above the card; used shows "Aldur bílsins" in whole years, first in the card. |
| US-4 AC3 | New hides the field and sends no car age (since 2026-12-06), which the engine never checks for a new car. |
| US-4 AC4 | Used → new → used restores the age entered (checked with 7). |
| US-4 AC5 | Engine: T1–T3, C1–C2 (`LykillBoundaryTests`, `LykillLongestTermTests`). |
| US-5 AC1–2 | One message per failed rule code; a used car aged 8 at 85% over 84 months shows both the T3 and the C1 message. |
| US-5 AC3 | Each message gives the problem, the limit and the change to make; the T3 message is the story's example in Icelandic. |
| US-5 AC4 | No rule IDs or codes anywhere. |
| US-5 AC5 | "Fjármögnunarhlutfall" in the figures and in every message. |
| US-5 AC6, AC9 | Messages and states are rebuilt from each evaluation, so a passing rule's message disappears and the normal state returns. |
| US-5 AC7 | Payment and total interest turn grey with the "Ekki í boði á þessum kjörum" badge, the figures muted with them. |
| US-5 AC8 | No number. "Ekki er hægt að reikna mánaðarlega greiðslu" with the reasons: no rate above 90%, loans for at most 84 months, no loan when the down payment covers the price; both when both apply. A 1–5 month term is priced and falls under AC7. |
| US-6 AC1 | Price, down payment and term each have a slider and a typed field, in sync. |
| US-6 AC2 | Sliders and choices re-evaluate on every movement, no button. |
| US-6 AC3 | Typing re-evaluates after a 600 ms pause or on leaving the field. |
| US-6 AC4 | The down payment in kr. and as "x% af kaupverði" (engine's figure), kept while another field is empty or has an error; 100,0% at a down payment equal to the price, 0,0% with the field empty (owner decision, 2026-11-15). |
| US-6 AC5–7 | Price from the engine's lowest purchase price, 900.000, to 30.000.000 in 50.000 steps. Down payment from 150.000 (engine) to 97% of the price rounded down to a 10.000 step, 4.850.000 at the starting price; disabled at 150.000 when the engine says the price is not valid or the top end is not above 150.000; a down payment above the top end is kept, the thumb parked at the end. Term 6–84, from the engine's lender limits. |
| US-6 AC8–9 | Marker "Hámark 48 mán." at the longest allowed term when below 84. The slider moves past it freely; the fill turns amber past the marker and the rule message appears. |
| US-6 AC10 | Nothing but the user changes the term. |
| US-6 AC11 | Only digits can be typed; thousands dots added as the user types in the krónur fields. A paste keeps the digits before a decimal comma; fields take no more digits than the engine's bounds need. |
| US-6 AC12 | Typed 3 months: kept, slider at 6, T4 message. Typed 100.000 kr. down: kept, A2 message. Typed 35.000.000 kr.: kept, slider at its 30.000.000 end. At 5.050.000 kr., a typed 4.895.000 kr. down: kept, slider at its 4.890.000 end. |
| US-6 AC13 | The number in a field never changes while it has focus; only the thousands dots are added, the caret kept after the same digit. A typed price of "4" left the down payment at 1.000.000 during the pause. |
| US-6 AC14 | Price slider to 900.000: the down payment drops to 900.000, highlighted, with a note. Price back to 5.000.000: it returns to 1.000.000, with a note (human decision). |
| US-6 AC15 | A typed 6.000.000 kr. down payment on 5.000.000 shows "no loan" while in the field, and comes down to 5.000.000, highlighted, on leaving it. |

## Findings applied

None yet: `docs/ux-findings.md` has no entries.

## Self-check

Every change was self-checked against every rule ID and criterion before review, on the running
screen (headless Edge, light and dark, 320–1366 px) unless noted. Fixes made at a self-check:

| Date | Rule | What was wrong → what changed |
|---|---|---|
| 2026-11-02 | N8 / S1, N1 / N6 | A sliver of amber at every slider's end, and past the marker the track looked allowed → the "past the limit" shading only on a slider with a marker, and the fill turns amber from the marker on. |
| 2026-11-02 | N9 | An empty car age read as an error → a missing input has its own calm state asking for the value. |
| 2026-11-02 | N8, N7 / S2 | "kr." wrapped onto its own line on a phone → figure values never wrap (since 2026-11-22 the payment area's total interest too). |
| 2026-11-02 | N2 | Messages ending in an amount read "kr.." → the amount's own full stop ends the sentence. |
| 2026-11-02 | N5 / S7 | Typing before the page went live was overwritten (100.000 became 100) → fields, sliders and choices take no input until the page is live. |
| 2026-11-02 | — | An Icelandic singular-month rule was untested logic in the UI → removed: every term Lykill's rules name takes the plural. |
| 2026-11-02 | S2 / N7, S1 / N4 | A light-theme field border at 1.6:1 → 3:1 or more; fixed colours in shadows and the reconnect overlay → theme tokens. |
| 2026-11-15 | — | CSS without effect after the choices moved (`.choice .field-label`, its 31rem float, `.choice + .field`, the 420 px stacking rule, `--options`) → removed. |
| 2026-11-26 | — | Stylesheet rules for the removed instruction line → removed. |

The type options wrap to two lines on a laptop ("Bensín eða dísil", "Rafmagn eða vetni"); they stay
44 px and readable, so this was left. Not verified on: Safari, Firefox, the phones' own fonts (San
Francisco, Roboto), widths under about 500 px in headless Edge for the 2026-11-15 pill measurements.

## Review rounds

Every round's findings were fixed unless listed below as declined or open; the fixes are in the
changes above. Rounds by `ux-reviewer` unless named:

| Change | Rounds | Result |
|---|---|---|
| Screen as built (2026-11-02) | 3 | 3 left after round 3 (the most severe a 3: focus visibility), fixed after it, not re-reviewed |
| Colours and dark mode (2026-11-02) | 3 | No findings in round 3 |
| Colour brief (2026-11-02) | 3 | No findings in round 3 |
| Less scrolling (2026-11-10) | 3 | 1 left (severity 2: a silent refused digit), fixed after round 3, not re-reviewed |
| Vehicle choices (2026-11-15) | 3 | 4 left, all from round 1, since settled or declined (below) |
| Down payment share and headings (2026-11-15) | 1 | No findings |
| Empty down payment and Nýr / Notaður (2026-11-15) | 1 | No findings; the `inline-flex` pills after it not re-reviewed |
| Term message after schedule no. 95 (2026-11-22) | 1 | 1 finding, an engine question, settled 2026-12-06 (below) |
| Principal and registration fee (2026-11-22) | 2 | No findings in round 2 |
| Payment fee in the monthly payment (2026-11-22) | 3 | No findings in round 3 |
| Narrower inputs, no bar, new slider ends (2026-11-26) | 2 | No findings in round 2 |
| Display logic moved, `display-logic-reviewer` (2026-12-06) | 3 | Round 3's findings fixed after it; severities not recorded |
| Term and car-age messages (2026-12-06 to 12-09) | 3 UX, 3 display-logic | UX: 4 left after round 3, 3 fixed after it, not re-reviewed, 1 settled 2026-12-10 (below). Display logic: 2 left (severity 2 and 1), fixed after round 3, not re-reviewed |
| Both car-age limits (2026-12-10) | 1 UX, 2 display-logic | No findings |

Screen decisions from review fixes, not stated in the changes above:
- Leaving a field counts as a choice only if the user typed in it, so tabbing through the down
  payment after a price cut doesn't make the cut value the remembered one (S6/N3).
- The down payment notes have three wordings (cut, back to your choice, raised with the price); note
  and highlight clear when the user acts (N1/S3).
- On narrow screens each message is repeated beside the input that fixes it, after the slider and
  its end labels, so a message appearing never moves a slider mid-drag; "no loan" too, beside the
  down payment (S8/N6, S7/N3).
- A polite live region announces added messages only (S2/N7).
- A paste is taken only if it reads as an Icelandic amount; otherwise it is refused with a note
  (S5/N5).
- Slider inputs are 44 px tall, thumbs 24 px (S2/N7). The down payment slider is described by the
  same hint as its field, the term slider by the marker where there is one.
- Every focusable control has a solid accent outline. In forced colours: selection is a border or
  outline in system colours, focus an outline, sliders render natively, the marker has a
  system-colour border (S2/N7).
- An over-long term or price, past the engine's bound, reads "Lánstíminn er of langur. Styttu
  lánstímann." (the price alike), never quoting the 1.200-month bound (N9, N4/S1).
- The term marker shows even when there is no payment (US-5 AC8, US-6 AC8).
- The error UI keeps its `reload` class: Blazor's script looks for `#blazor-error-ui .reload`.

Declined and still counted as remaining: Delete at a thousands dot does nothing, and Backspace steps
over it (S7/N3, N4/S1, severity 2; owner decision 2026-11-15: the field staying the same at a dot is
fine, and skipping the dot to delete the digit past it does not make sense).

## Engine review

`engine-reviewer` on the engine stage, each loop three rounds; every finding fixed, the last
round's after it without re-review. Owner decisions in them:
- **Pricing (2026-11-02):** each lookup returns its price or null, the gap derived from the same
  lookup, the default rates gone; `OriginationFeeSettings.MinimumContractMonths` is required and must
  fall inside the shortest tier; an empty rate tier list is rejected.
- **Down payment share (2026-11-15):** `CalculateLoanFigures` returns (0, 0, 100) at equal amounts
  and null above the price; the contract states the exception.
- **Down payment slider ends (2026-11-26):** the engine reported both ends (replaced 2026-12-06 by
  `GetLenderLimits` and `IsValidPurchasePrice`).

Guardrails the reviewer suggested, not acted on: a public-API approval test on
`CarLoan.Application`, and a `.gitattributes` that fixes line endings.

## Needs user test

From the reviews; none has been run:
- **Results:** whether a muted payment reads as "not an offer", even as large as a typed 1-month
  term makes it (4.072.829 kr.); whether "amount saved" on a small V2 or V3 loan looks like a fault;
  whether hand-checkers distrust total interest (P5 uses the payment before whole-krónur rounding,
  and excludes the 120 kr. fee); whether "Með greiðslugjaldi, 120 kr. …" reads as included, not on
  top, and whether people not paying by direct debit see their fee may differ; whether people tell
  the loan amount from the principal and which they take as what they borrow; whether the
  principal's long label is read on a phone or crowds the list; whether people on phones find the
  payment below the inputs; whether the wide results area at 1366 px is easy to read across.
- **Inputs:** whether a typed value with its slider parked at the end looks like a mismatch,
  including a thumb parked at the top with a down payment between 97% and 100%; whether people can
  set a price by dragging the short track (a pixel is over 100.000 kr.); whether the slider looks
  broken when it greys out while a price is retyped; whether the brief highlight is noticed;
  whether "x% af kaupverði" is found under the label; whether "0,0% af kaupverði" under an empty
  field reads as "no down payment" or a fault; whether people see a contradiction between the share
  and the "—" the waiting results show; whether the reserved empty line under each slider on a phone
  reads as uneven spacing; whether "Of margir tölustafir" leads someone entering a model year to
  enter an age.
- **Choices and page:** whether the unlabelled first row reads as fuel type and the second as new
  or used; whether a petrol, hybrid or used-car buyer who misses them reads off the starting payment
  (electric and new: the lowest rate and fee); whether Nýr / Notaður, flush right and apart, is seen
  as part of the same questions, and on phones not as two more types (in the starting state both
  selected pills can share one line); whether, with no header, people know the figures are Lykill's
  before the status line or footnote, and take a refusal as Lykill's; whether in light theme a
  hovered pill is mistaken for the selected one, and the faint hover is noticed; whether the denser
  card still feels calm and the warmer palette keeps trust. On an iPhone (Safari, San Francisco):
  that the pair sits beside "Rafmagn eða vetni" as in Edge.
- **Messages:** whether, with no visible heading, the amber messages after the "can't calculate"
  reasons read as what to change; whether people work out the down payment that gets them to "80%
  eða lægra" (a ratio, not an amount); whether the two-way C1 message reads as two options and is
  not too long on a phone; whether T3's 72 and C1's 48 side by side read as two rules, and "lengsti
  lánstími er 72 mánuðir, en … enginn lánstími í boði" as a limit then this car's situation, not a
  contradiction; whether a car aged 12–19 at 85%, with no marker, leads people to the down payment;
  whether laptop users, seeing messages only in the results list, connect a car-age message to the
  car-age field; whether "hámarkið 20 ár" reads as a limit on age plus term, not a maximum car age;
  whether the four-sentence message beside the car age, next to the T3 message, reads as cluttered.

## For human decision

Open:
- **Story 12, car age counting.** `lykill.md` §4.3 doesn't say what the car's age is counted from
  (first registration or model year) or how part years round, which decides C1/C2 near a limit. It
  belongs in `lykill.md`, then in the field's help text.
- **Story 15, criteria form.** The stories use "WHEN … SHALL" without a starting state, while
  `definition-of-done.md` asks for Given/When/Then. The settlement above stands in for the missing
  scenarios until the story file is updated.

Settled:
- **Contract gap 1, the car-age band (2026-11-02):** settled 2026-12-06 by the contract; `CarAge`
  carries `MaximumLoanPeriodMonthsWithinThreshold` above the threshold, and the messages offer the
  down payment where it helps. Comparing the ratio to the threshold in the UI would be eligibility
  logic.
- **Contract gap 2, the share without `LoanFigures` (2026-11-02):** settled 2026-11-15 by the owner;
  the contract gained `CalculateLoanFigures`.
- **The input card's headings (2026-11-15):** the owner removed "Fjármögnun" too.
- **Dots while typing and US-6 AC13 (2026-11-15):** the owner judged a dot does not change the
  value, so AC13 is met and the story stays.
- **The term limit a used car above 80% is told (2026-11-22):** settled 2026-12-06 by the contract;
  `MaximumLoanPeriod` reports the limit that applies, so the message says 72 with its 80%.
- **Lykill in the genitive (2026-12-06):** the owner decided the status line "Stenst lánareglur
  Lykils" keeps the name written out in the wording, since `LenderName` is the nominative.
- **The amount-saved row with no fee (2026-12-06):** resolved by the contract's `OffersFeeDiscount`.
- **The 20-year limit for a car too old at any ratio (2026-12-09):** settled 2026-12-10 by the
  owner; the contract gained `MaximumCombinedYearsWithinThreshold`.
