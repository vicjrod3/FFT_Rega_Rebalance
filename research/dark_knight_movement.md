# Dark Knight movement ability: options K1-K4 (2.39.1, for Regabond to pick)

Today the WotL Dark Knight skillset (224, inside the exe) offers Movement +3 (488) to women and Jump +3 (491) to men.
488 is now Swift Feet, so Dark Knight women see Swift Feet until a pick is made. Free movement ids: none left in
486-509, so the pick either reuses one of Jump +3 (491) / Teleport-style slots or replaces the women's 488 entry in
the exe skillset row (one byte patch at load, both genders then get the same ability).

- **K1 Dread March:** after moving, foes within 2 tiles lose 3 Brave (Shaken). Fits the fear theme; uses the same
  after-move step as Encore Step.
- **K2 Blood Stride:** +1 Move and +1 Jump for each 25% of max HP missing (up to +3). A reckless knight closes in
  when hurt.
- **K3 Shadow Step:** ignore enemy units when moving (pass through foes' tiles, can't stop on them). Vanilla has the
  path rule for allies, so it's a flag change on the path check.
- **K4 Abyssal Footing:** Move +2, Jump +2 and immunity to terrain penalties (swamp, lava, water depth). A plain,
  sturdy replacement for Move/Jump +3.

My pick: K1 (on theme and cheap: it copies Encore Step's after-move hook). Either way both genders would get the same
ability, freeing Jump +3 (491) to stay a normal Dragoon/Geomancer pick.
