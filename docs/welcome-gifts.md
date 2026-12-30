# Launch welcome gifts

Square Enix's [launch announcement](https://www.square-enix-games.com/en_US/home/echoes-mana-available-now)
names Primm, 2,700 Spirit Crystals and a 4★ Memory Gem illustrated by HACCAN.
[Launch coverage](https://www.player.one/echoes-mana-mobile-147208) also lists both icons and the orbs.
The following consecutive reward groups in the game data match that list.

| Reward group | Sign-in reward |
| --- | --- |
| `420051000020`, `420051000021`, `420051000023` | 800 + 900 + 1,000 free Spirit Crystals |
| `420051000022` | 3★ Primm (Strong and Sweet), wind boomerang |
| `420051000024` | 4★ Seamless Synergy |
| `420051000025` | 4★ Knitwit Icon |
| `420051000026` | 4★ Benevodon Spirit Icon |
| `420051000027` | 100 Awakening Orbs |

We identify Seamless Synergy from the 4★ Memory Gem in this sequence. The announcement does not name it.
Gareth grants the rewards directly on sign-in. This delivery method is a reconstruction.
Characters and memory gems that do not fit go to Presents.

New and existing players are eligible. The saved `primmWelcomeGiftIssued` flag prevents a second Primm,
even after she is sold or used as a material. Owning her or having her waiting in Presents also counts.

The separate `launchBonusesIssued` flag lets accounts that received Primm earlier collect the rest once.
Existing balances and materials do not count as proof of a previous payment. If any of the seven other
reward groups is missing or unexpected, Gareth retries the entire unpaid set on a later sign-in.
Both flags follow the player on transfer. No APK change is required.
