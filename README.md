# Chicken

A variant where a killed archer **turns into a chicken**. The chicken runs, flaps
and pecks. A chicken that pecks an archer to death **turns back into an archer**, and
the archer it killed becomes a chicken in turn.

A mod for **FortRise 5** (>= 5.3.3).

## Installation

1. Install FortRise 5 and start the game through `FortRise.exe`.
2. Copy `release/Ebe1.Chicken` into `<TowerFall>/FortRise/Mods/`.

Settings are under **Options > Mods > Chicken**. Log lines go to
`<TowerFall>/FortRise/Logs/`.

## Usage

Tick the **Chickens** variant in the `EBE1 MODS` column of the versus variants
screen, or turn on the "Variant activated even when variant is not selected" setting.

It works in **Last Man Standing**, **Head Hunters** and **Team Deathmatch**. Modes
added by other mods have their own end-of-round rules, so chickens stay out of them.

## Playing as a chicken

The chicken uses the archer's own controls.

| Button | Chicken |
|--------|---------|
| Move | run |
| Jump | jump; in the air, flap (3 flaps before landing) |
| Hold jump while falling | glide |
| Shoot | peck |
| Dodge | short dash |

- **A peck kills** an archer in front of the beak. A shield absorbs it, as it would
  a stomp. Teammates cannot be pecked.
- **A chicken dies** to any arrow in flight, or when an archer lands on it. It leaves
  a burst of feathers and does not come back.
- **A chicken lives 10 seconds** (adjustable). The bar above its head shows the time
  left, and it blinks during the last two seconds.
- The scarf has the player's colour, so you can tell whose chicken it is.

## Round end and final kill

The round waits until every chicken is gone. After the last archer standing, the
remaining chickens still have their chance: if one of them pecks the survivor, the
roles swap and the round goes on.

The **match-winning kill stays final**. It gets no chicken, and every chicken still
alive flies off, so nobody gets pecked during the victory slow motion.

A peck counts as a kill for the chicken's player: it scores in Head Hunters, and the
archer it brings back is the one standing at the end in Last Man Standing.

## Settings

Every setting is also reachable from the variants screen: highlight the **Chickens**
box and press the left upper shoulder (`Alt2`).

| Setting | Effect |
|---------|--------|
| Variant activated even when variant is not selected | chickens in every match |
| Chicken time (seconds) | how long a chicken lives, 3 to 30 (default 10) |
| Clucks | the chicken sounds |

## Sounds

The clucks, the peck, the squawk and the death cry are synthesised, and live in
`Content/SFX/`. Replace any of them with a 16-bit PCM WAV of the same name
(`cluck1-3.wav`, `peck.wav`, `squawk.wav`, `death.wav`) and it is picked up at the
next launch.
