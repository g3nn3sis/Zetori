# VR camera: roll lock, smoothing and panel-style open/close

## Intent

The stream from the in-game VR camera tablet should be comfortable to watch in first person, and the
tablet should open and close like the in-game control panel.

## Design

- **Roll Lock** (off by default): the view through your own eyes stays level when you tilt your head
  ear to shoulder. Looking left, right, up and down is unchanged. The levelling fades out within
  about 20 degrees of straight up or down, where "level" has no meaning, and stays off while your
  head is past vertical or tipped fully onto its side.
- **Smooth Camera** (off by default): the view through your own eyes gets slightly softer rotation and
  light position smoothing. Smoothing is relative to the XR tracking space, so locomotion and turning
  add no lag, and the camera never trails your eyes by more than 2 cm, so your body stays out of shot.
- Both apply to the First shot, and to the same head view shown while the tablet is put away. The
  Third, Follow and Hand shots are unchanged.
- **Controls:** toggles on the in-game panel's VR Camera page, and two buttons on the tablet's
  bottom row, after Cosmetics. The buttons light when on and grey out outside the First shot, like
  Cosmetics. The four existing bottom buttons move closer together to make room. The new ones reuse an
  existing button mesh, so the model file does not change.
- **Open and close:** the tablet scales in with overshoot over 0.25 s and out over 0.15 s with the
  control panel's squash kicks. The rise from the ground, fade, sink, landing buzz and screen
  switch-on are removed. Both panels share one transition class so they cannot drift apart.

## Approaches

- Smoothing relative to the tracking space with a distance cap (picked): no lag from movement, and a
  hard bound on how far the camera can leave your head.
- Smoothing in world space: simpler, but lags behind a swinging player and shows their body.
- Rotation-only smoothing: cannot show the body, but leaves positional shake, which was asked for.

## Non-goals

No smoothing strength slider, no roll lock for a hand-held tablet, no change to the control panel's
behaviour.
