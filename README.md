# TradingClubV4 — NinjaTrader Strategy

![NinjaTrader](https://img.shields.io/badge/Platform-NinjaTrader%208-blue)
![Language](https://img.shields.io/badge/Language-C%23-purple)
![Type](https://img.shields.io/badge/Type-Automated%20Strategy-green)

An automated trading strategy built in NinjaScript (C#) for **NinjaTrader 8**. It implements a moving average crossover system with session filters, daily risk management, and advanced entry condition controls.

---

## Table of Contents

- [Overview](#overview)
- [Strategy Logic](#strategy-logic)
- [Configurable Parameters](#configurable-parameters)
- [Entry Conditions](#entry-conditions)
- [Risk Management](#risk-management)
- [Installation](#installation)
- [Code Structure](#code-structure)
- [Technical Notes](#technical-notes)

---

## Overview

**TradingClubV4** is a trend-following strategy based on price crossing a primary moving average (MA1), confirmed by the direction of a secondary moving average (MA2). It only operates within a configurable time window and limits the number of winning and losing trades allowed per day independently.

### Key Features

- Supports both **EMA** and **SMA** as moving average types
- **Session control** by time of day and day of week (New York time)
- Separate **daily limits** for winning and losing trades
- Optional **maximum candle range** filter
- Supports **long only, short only, or both** entry directions
- Configurable **Take Profit** and **Stop Loss** in points

---

## Strategy Logic

### Flowchart

```
OnBarUpdate()
    │
    ├── Enough bars? ──No──► Exit
    │
    ├── Calculate NY time and update daily trade counters
    │
    ├── canTrade? (winners < max && losers < max) ──No──► Skip
    │
    ├── Calculate MA1 and MA2
    │
    ├── inSession? (valid time and day) ──No──► Skip
    │
    ├── longCondition?
    │       - Price crosses MA1 upward (CrossAbove)
    │       - MA1 > MA2 (bullish trend)
    │       - Price was below some MA in last 20 bars (preL)
    │       - [Optional] Candle range ≤ MaxCandleRange
    │       └──► EnterLong + SetProfitTarget + SetStopLoss
    │
    └── shortCondition?
            - Price crosses MA1 downward (CrossBelow)
            - MA1 < MA2 (bearish trend)
            - Price was above some MA in last 20 bars (preS)
            - [Optional] Candle range ≤ MaxCandleRange
            └──► EnterShort + SetProfitTarget + SetStopLoss
```

### Price Crossover (Primary Signal)

The entry signal is triggered when the closing price **crosses** MA1:

- **Long:** `CrossAbove(Close, MA1, 1)` — close moves from below to above MA1.
- **Short:** `CrossBelow(Close, MA1, 1)` — close moves from above to below MA1.

### Trend Confirmation

Before entering, the strategy verifies that MA1 and MA2 are aligned with the trade direction:

- **Long:** `MA1 > MA2`
- **Short:** `MA1 < MA2`

### Price Pre-condition (preL / preS)

Requires that within the last 20 bars price was on the correct side of the moving averages at some point, to avoid crossovers in consolidation zones without a prior directional move:

- **preL:** at least one recent bar closed below MA1 or MA2.
- **preS:** at least one recent bar closed above MA1 or MA2.

---

## Configurable Parameters

### Schedule

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Start Hour` | Session start hour (NY time) | `9` |
| `Start Minute` | Session start minute | `30` |
| `End Hour` | Session end hour (NY time) | `16` |
| `End Minute` | Session end minute | `0` |

### Session

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Trading Days` | Active days as a numeric string (`1`=Sun, `2`=Mon, ..., `7`=Sat) | `"23456"` (Mon–Fri) |

### Conditions

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Use Filter` | Enables the candle range filter | `false` |
| `Max Candle Range` | Maximum allowed candle range (High - Low) in points | `120` |

### Risk Management

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Take Profit` | Profit target in points | `60` |
| `Stop Loss` | Stop loss in points | `30` |
| `Max Winning Trades Per Day` | Maximum winning trades allowed per session | `1` |
| `Max Losing Trades Per Day` | Maximum losing trades allowed per session | `1` |

### Moving Averages

| Parameter | Description | Default |
|-----------|-------------|---------|
| `MA Type` | `EMA` or `SMA` | `EMA` |
| `MA1 Period` | Period of the primary moving average | `50` |
| `MA1 Source` | Price series for MA1 | `Close` |
| `MA2 Period` | Period of the secondary moving average | `100` |
| `MA2 Source` | Price series for MA2 | `Close` |

### Strategy

| Parameter | Description | Default |
|-----------|-------------|---------|
| `Allowed Entry Type` | `LongOnly`, `ShortOnly`, or `Both` | `Both` |

---

## Entry Conditions

### Long Entry

```
CrossAbove(Close, MA1)  → Price crosses MA1 upward
AND MA1 > MA2           → Bullish trend confirmed
AND preL                → Price was below some MA recently
AND inSession           → Within configured trading hours
AND canTrade            → Daily limits not yet reached
AND (!UseFilter OR (High - Low) ≤ MaxCandleRange)
```

### Short Entry

```
CrossBelow(Close, MA1)  → Price crosses MA1 downward
AND MA1 < MA2           → Bearish trend confirmed
AND preS                → Price was above some MA recently
AND inSession           → Within configured trading hours
AND canTrade            → Daily limits not yet reached
AND (!UseFilter OR (High - Low) ≤ MaxCandleRange)
```

---

## Risk Management

### Daily Trade Counter

The strategy tracks winning and losing trades for the current day (based on New York time). At the start of each new session, counters are automatically reset.

```csharp
// Daily reset
if (nyTime.Date != currentDay)
{
    todayWinTrades = 0;
    todayLossTrades = 0;
    // ...
    currentDay = nyTime.Date;
}
```

Once either limit is reached (`MaxWinningTradesPerDay` or `MaxLosingTradesPerDay`), the `canTrade` flag becomes `false` and no new entries are generated for the rest of the day.

### Take Profit and Stop Loss

Targets are calculated in **ticks** from the configured point values, ensuring compatibility with any instrument regardless of tick size:

```csharp
double ticksPerPoint = 1.0 / Instrument.MasterInstrument.TickSize;
int takeProfitTicks = (int)Math.Round(TakeProfit * ticksPerPoint);
int stopLossTicks   = (int)Math.Round(StopLoss * ticksPerPoint);
```

---

## Installation

1. Open **NinjaTrader 8**.
2. Go to `New → NinjaScript Editor`.
3. Create a new file under `Strategies` and paste the contents of `TradingClubV4.cs`.
4. Compile with `F5` or the **Compile** button.
5. Once compiled, the strategy will be available in the Strategy Analyzer and on charts.

> **Note:** The `Print()` calls inside `IsInTradingSession()` output the current, start, and end times to the NinjaTrader **Output** window. It is recommended to remove them in production to improve performance.

---

## Code Structure

```
TradingClubV4.cs
│
├── class TradingClubV4 : Strategy
│   ├── OnStateChange()      → Initial setup and indicator loading
│   ├── OnBarUpdate()        → Main logic executed on each bar
│   └── IsInTradingSession() → Time and day validation
│
├── enum MATypeV4            → EMA | SMA
├── enum PriceTypeV4         → Open | High | Low | Close | Median | Typical | Weighted
├── enum EntryTypeV4         → LongOnly | ShortOnly | Both
└── static class PriceTypeExtensionsV4
    └── ToSeries()           → Converts PriceTypeV4 to ISeries<double>
```

---

## Technical Notes

- **Timezone:** All times are converted to **Eastern Time (New York)** to align with the regular US market session. Compatible with both `Eastern Standard Time` (Windows) and `America/New_York` (Linux/Mac).
- **Bar close calculation:** `Calculate = Calculate.OnBarClose` — logic is evaluated only on bar close.
- **One entry per direction:** `EntriesPerDirection = 1` — no position stacking.
- **Tick compatibility:** TP and SL are dynamically converted to ticks, making the strategy compatible with any instrument (NQ, ES, MNQ, MES, etc.).
- **BarsRequiredToTrade:** A minimum of 20 bars must be loaded before the strategy begins trading.

---

## Disclaimer

This project is for personal and educational use only. It does not constitute financial advice. Trade at your own risk.
