# Splash Clash - game design (M001)

## Pillars
1. **The ground is the score.** The largest share of paintable ground wins. Knockouts only buy time.
2. **Balloons are slapstick.** Reactions follow from what hit you, where and how fast.
3. **Everyone gets back up.** Nothing is lethal, recovery is quick, and nobody can be juggled.

## Match
3 teams of 4 (Tidal/drop/cyan, Citrus/sun/orange, Razz/star/raspberry), 4 minutes. Neutral ground stays in the percentage. Teams field 2 Sprayers, 1 Bomber and 1 Defender by default; the player replaces one of them.

## Classes
| | Sprayer | Bomber | Defender |
| --- | --- | --- | --- |
| Role | Paints and reclaims | Reaches over cover, topples groups | Holds routes, shoves |
| Left click | Continuous spray | Quick throw | Heavy slug (at most staggers) |
| Right click | Wide burst | Charged throw | Pressure blast |
| Q | Pressure Surge | Splash Party | Inflatable Barricade |
| Weakness | Little impact, short range | Water hungry, gaps between throws | Slow, least coverage |

## Balloons
| | Mass | Launch m/s | Water | Splash radius | Interval |
| --- | --- | --- | --- | --- | --- |
| Small | 0.35 | 13-36 | 5 | 1.25 m | 0.38 s |
| Medium | 1 | 11-26 | 10 | 2.1 m | 0.75 s |
| Large | 2.5 | 9-18.5 | 20 | 3.1 m | 1.3 s |
| XXL | 6 | 7.5-13.5 | 38 | 4.4 m | 2.4 s |

## Impact
`score = mass^0.6 x closing speed x body part x glancing x state / resistance`

Flinch 4, stagger 14, knockdown 23, ragdoll 31. Closing speed includes both movements, so running into a balloon hurts more. A leg hit of 12 or more trips a runner. After standing up a character can only flinch for 2.2 s, and each fall raises the thresholds for a while. Soak is a separate meter: full soak means a short time out and a respawn with a visible protective bubble.

Two intended ways to a ragdoll: a fast small balloon to the head, or a square Large/XXL hit.

## Arena: Backyard Blitz
Threefold symmetric, so starts are equal. Each sector has a base, a deck with ramps and slide (walkable underneath), a mound, inflatable cover, garden flank, tap, three splash barrels and its own landmark (duck, ice cream, flamingo). The paddling pool with the claimable sprinkler is the shared centre.
