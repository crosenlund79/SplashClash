# Splash Clash - game design (M003)

## Pillars
1. **The ground is the score** in Splash Battle, the main mode. The largest share of paintable ground wins and knockouts only buy time. The other modes have their own goal.
2. **Balloons are slapstick.** Reactions follow from what hit you, where and how fast.
3. **Everyone gets back up.** Nothing is lethal, recovery is quick, and nobody can be juggled.

4. **Every hit is felt.** Whoever lands or takes one knows at once, and only registered hits give feedback.

## Modes
| Mode | Wins | Sides |
| --- | --- | --- |
| Splash Battle | Largest share of ground (neutral ground stays in the percentage) | 2-3 teams of 1-5 |
| Water Fight | Most opponents soaked | 2-3 teams of 1-5 |
| Free-for-All | Most opponents soaked, everyone alone | 2-6 players |
| King of the Splash | Most seconds with more players in the ring than any other side; it moves every 40 s with 6 s notice | 2-3 teams of 1-5 |

Setup also picks arena, length (2-8 min), bot classes and bot skill. The standard match is 3 teams of 4 for 4 minutes with 2 Sprayers, 1 Bomber and 1 Defender per team; the player replaces one of them. Sides: Tidal/drop, Citrus/sun, Razz/star, and in Free-for-All also Grape/diamond, Lemon/triangle, Clover/clover.

## Hit feedback
| Tier | When | Crosshair | On the body |
| --- | --- | --- | --- |
| Light | Stream | Dots, closing to a ring while it stays on target | Splash where the jet lands, ticks that grow and rise in pitch |
| Indirect | Splash from a near burst | Rounded brackets | Small fan on the side facing the burst |
| Direct | Slug, balloon or blast on the body | Cross | Slap, flash, larger fan |
| Power | Knockdown or worse, balloon to the head, any direct Large/XXL | Gold cross with rays | Crash, stars, ground ring; XXL adds a dome and a column of water |

The chain is always nozzle, visible water, splash, reaction. Water leaves the nozzle of the gun in hand and its path is the path that is tested for hits, so it stops at fences and walls as well. When something close to the nozzle blocks the line to the crosshair, a small marker shows where the shot will land.

Water that lands beside somebody only splashes on the ground. The struck part reacts and gets wet first. Clothes darken in their own colour with drops and running streaks, so teams stay readable.

## Classes
| | Sprayer | Bomber | Defender |
| --- | --- | --- | --- |
| Role | Paints and reclaims | Reaches over cover, topples groups | Holds routes, shoves |
| Left click | Continuous spray | Quick throw | Heavy slug (at most staggers) |
| Right click | Wide burst | Charged throw | Pressure blast |
| Q | Pressure Surge | Splash Party | Inflatable Barricade |
| Weakness | Little impact, short range | Water hungry, gaps between throws | Slow, least coverage |

## Water guns
Everybody carries one next to the class equipment. A gun has its own reservoir that is pumped full from the tank; taps fill both.

| | Style | Best at | Soak | Reservoir | Movement |
| --- | --- | --- | --- | --- | --- |
| Squirt Pistol | Precise single shots | 3-11 m | 5.4 per 0.19 s | 14 | 107% |
| Rapid Blaster | Wide hail | 2-10 m | 2.3 per 0.07 s | 48 | 95% |
| Tank Rifle | Steady stream | 5-15 m | 3.1 per 0.105 s | 90 | 86% |
| Long Shot | Hold for pressure, release | 9-21 m | 8 / 17 / 30 | 7 | 90% |
| Drencher | Ten-drop wall | 0-5 m | up to 41 per 0.8 s | 6 | 84% |

Each gun has its own water: thin darts (Squirt Pistol), short pellets (Rapid Blaster), a continuous jet (Tank Rifle), one long lance (Long Shot) and a broad sheet (Drencher).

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

## Bots
Bots have the player's equipment and rules. Each one has its own boldness, steadiness, caution, preferred flank and liking for its gun. They retreat when they take much water at once, refill before they are empty, chase drenched opponents, come from the side, help teammates under fire, sidestep balloons they notice in time, and pick gun or class equipment by distance.

## Look
A playful summer water fight, not a military one: toy vests, bandanas, goggles, camouflage shorts, visible tanks, hoses and balloon pouches. Teams are read from shirt, headgear and accessories. The world keeps natural colours so that team colours and water stand out. Ground water is see-through over soaked grass; it carries the full team tint only where territory scores.

## Arenas
All three are threefold symmetric, so starts are equal.

### Backyard Blitz
 Each sector has a base, a deck with ramps and slide (walkable underneath), a mound, inflatable cover, garden flank, tap, three splash barrels and its own landmark (cubby house, stack of pool rings, stone bed with a tree). The paddling pool with the claimable sprinkler arch is the shared centre.

### Neighborhood Park
Open and wide. A bandstand on a hill in the middle looks over the meadow; hedges, trees, picnic tables and a sand castle break it up. Bushes hide people from bots until they shoot or come close. A climbing tower with stairs on both sides stands between each pair of bases. Rewards range and lobs.

### Summer Camp
Close and crooked. Each sector has a mess hall to run through, a closed bunkhouse, a boathouse with a roof terrace, tents, canoe racks and a wood pile. The quick refill is under the water tower in the central square, contested by everybody; the safe taps are by the fence. Rewards corners and short range.
