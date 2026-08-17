# CapSt UI Design System

## 1. Direction

CapSt uses a dark concert-stage interface with cool navy glass, cyan focus light, and
small magenta spectrum accents. The memorable element is the selected track: its
spectrogram becomes a wide, luminous “audio fingerprint” rather than a tiny preview.

The song-select layout is based on the supplied rhythm-game reference: a fixed
four-item navigation rail on the left and a content workspace on the right. The
reference supplies structure only; labels, colors, and interactions are CapSt-specific.

## 2. Color Tokens

| Token | Value | Use |
| --- | --- | --- |
| `stage-950` | `#050812` | full-screen background |
| `stage-900` | `#091120` | navigation rail |
| `stage-800` | `#101B30` | cards and inactive buttons |
| `stage-700` | `#192A45` | hover and separators |
| `ink-100` | `#F2F7FF` | primary text |
| `ink-400` | `#91A4C4` | secondary text |
| `cyan-400` | `#45D9FF` | selected state and focus |
| `cyan-600` | `#168CB8` | active fill depth |
| `magenta-400` | `#E45BFF` | spectrum accent |
| `warning-400` | `#FFB840` | low HP warning state |
| `danger-400` | `#FF6685` | quit confirmation |

## 3. Typography

Use the project TextMesh Pro default font so Korean fallback remains reliable.

- Display: 40, bold, uppercase English eyebrow allowed.
- Section title: 30, bold.
- Navigation: 24, bold.
- Body / track: 20, medium.
- Caption: 15, regular.

## 4. Spacing and Geometry

Base spacing unit is 4. Screen padding is 32. The left rail is 272 wide. Navigation
items are 76 high with 12 gaps. Cards use 12 corner rounding where a sliced Unity
sprite is available; otherwise depth comes from layered tonal fills and a 2 px focus
edge. Touch/click targets never fall below 48 high.

## 5. Reusable Primitives

- `NavigationItem`: inactive, hover, pressed, active, keyboard-selected.
- `TrackRow`: default, hover, selected, disabled. Shows index, title, and “분석 완료”.
- `SpectrumCard`: empty guidance and loaded spectrogram states; preserves image aspect.
- `PrimaryAction`: disabled, ready, hover, pressed.
- `ModalPanel`: dimmed backdrop, title, content, close action.
- `VolumeControl`: label, slider, percent readout.
- `GeneratorForm`: labeled URL/path field, source guidance, primary generation action,
  persistent analysis preview, progress status, and completion action.
- `GameplayHud`: slim song header, centered judgement stack, lane-key chips, and
  settings hint that preserve the note-reading field. Its `VerticalHpRail` occupies
  the left safety gutter, fills bottom-to-top, and pairs a numeric value with
  normal, warning, danger, and damage-trail states. Gameplay spectrum bars begin
  to its right and never enter the reserved HP strip.
- `VideoFrame`: non-interactive cyan edge and small BGA label layered around the
  existing video texture without replacing, masking, or dimming it.

## 6. Motion

Unity selectable color fades use 0.12 seconds. State changes communicate selection;
there is no decorative looping motion. The spectrogram appears immediately after
selection to keep input feedback direct. HP changes use an interruptible exponential
follow: the main fill tracks the current value quickly, while a slower red trail makes
damage direction legible. The danger pulse is reserved for HP at or below 10.

## 7. Responsive Behavior

The Canvas scales from a 1920×1080 reference. The navigation rail remains fixed in
proportion while the workspace expands. Text truncates with ellipsis rather than
overlapping. The spectrogram uses aspect-fit, never stretch-to-fill.

## 8. Accessibility and Accepted Debt

- Selected state uses color plus a bright leading rail and label weight.
- Primary text contrast targets WCAG AA against every surface.
- Keyboard navigation follows Unity `Selectable` navigation.
- Quit requires a confirmation modal to prevent accidental loss.
- Accepted debt: screen-reader semantics depend on Unity/platform accessibility
  support and are not fully testable in the current project setup.
