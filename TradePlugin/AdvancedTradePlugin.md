# AdvancedTradePlugin

## Overview
A comprehensive player-to-player trading system.

## Features
- Provides commands for sending, accepting, declining, and cancelling trade requests.
- Manages active trade connections and pending requests with timeouts.
- Safe visual item exchanges through a custom `TradeItems` inventory mechanism using page 7 (storage visual).
- Phased trade sessions (Player 1 offering -> Player 2 Accepting).
- Safe interruption handling (e.g., if a player disconnects, items return to owner).
- Extensive integration with OpenMod structure and Unity thread switching for handling Unturned inventory operations natively.
