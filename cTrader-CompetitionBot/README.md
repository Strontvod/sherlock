# AI Competition Trading Bot for cTrader

A production-ready, competition-grade trading bot designed for the cTrader Automate platform. This bot autonomously analyzes and trades multiple instruments (Gold, Forex, Cryptocurrency) using adaptive strategies optimized for maximum profitability.

## 🏆 Competition Features

- **Multi-Instrument Trading**: Automatically selects the best trading opportunities from XAUUSD, EURUSD, GBPUSD, and BTCUSD
- **Adaptive Strategy Selection**: Dynamically switches between trend-following, mean-reversion, and breakout strategies based on market conditions
- **Comprehensive Risk Management**: Fixed percentage risk, dynamic position sizing, and daily drawdown limits
- **Production-Ready**: Robust error handling, fail-safes, and continuous operation without manual intervention

## 📊 Trading Strategies

### 1. Trend Following (Used in Trending Markets)
- EMA crossover signals (Fast/Slow Moving Averages)
- MACD confirmation for momentum
- RSI filter to avoid exhausted trends
- Best suited for strong directional moves

### 2. Mean Reversion (Used in Ranging Markets)
- Bollinger Band extremes detection
- RSI overbought/oversold conditions
- Divergence identification
- Candlestick reversal pattern confirmation

### 3. Breakout Strategy (Used in Volatile/Quiet Markets)
- Recent high/low breakout detection
- Bollinger Band squeeze and expansion
- Momentum confirmation
- Volatility (ATR) expansion validation

## ⚙️ Parameters

### Risk Management
| Parameter | Default | Range | Description |
|-----------|---------|-------|-------------|
| Risk Per Trade (%) | 1.5% | 0.1-5.0% | Percentage of equity risked per trade |
| Max Daily Drawdown (%) | 5.0% | 1.0-15.0% | Maximum daily loss before trading stops |
| Max Open Positions | 3 | 1-10 | Maximum concurrent positions |
| Max Correlation Positions | 2 | 1-5 | Max positions in correlated pairs |

### Instruments
| Parameter | Default | Description |
|-----------|---------|-------------|
| Enable XAUUSD | true | Trade Gold |
| Enable EURUSD | true | Trade EUR/USD |
| Enable GBPUSD | true | Trade GBP/USD |
| Enable BTCUSD | true | Trade Bitcoin/USD |
| Evaluation Period | 50 | Bars used for instrument scoring |

### Entry Conditions
| Parameter | Default | Range | Description |
|-----------|---------|-------|-------------|
| Fast MA Period | 10 | 5-50 | Fast EMA for crossover signals |
| Slow MA Period | 25 | 10-100 | Slow EMA for crossover signals |
| RSI Period | 14 | 7-21 | RSI calculation period |
| RSI Overbought | 70 | 60-85 | RSI overbought threshold |
| RSI Oversold | 30 | 15-40 | RSI oversold threshold |
| MACD Fast | 12 | 8-20 | MACD fast period |
| MACD Slow | 26 | 20-40 | MACD slow period |
| MACD Signal | 9 | 5-15 | MACD signal line period |
| Bollinger Period | 20 | 10-50 | Bollinger Bands period |
| Bollinger StdDev | 2.0 | 1.0-3.0 | Bollinger Bands standard deviation |
| ATR Period | 14 | 7-21 | ATR calculation period |

### Exit Conditions
| Parameter | Default | Range | Description |
|-----------|---------|-------|-------------|
| Risk Reward Ratio | 2.0 | 1.5-5.0 | Take profit = SL × this ratio |
| Use Trailing Stop | true | - | Enable trailing stop feature |
| Trailing ATR Multiplier | 2.0 | 1.0-4.0 | Trailing distance in ATR units |
| Max Trade Duration (Hours) | 48 | 1-168 | Auto-close after this duration |
| Break-Even ATR Multiplier | 1.5 | 0.5-3.0 | Move to BE after this profit |

### Strategy
| Parameter | Default | Options | Description |
|-----------|---------|---------|-------------|
| Strategy Mode | Adaptive | TrendFollowing, MeanReversion, Breakout, Adaptive | Trading strategy selection |
| Min Signal Strength | 2 | 1-5 | Minimum signal strength to trade |

## 🚀 Deployment Instructions

### Step 1: Install in cTrader
1. Open cTrader and navigate to **Automate** section
2. Click **New cBot** or right-click in the cBots panel
3. Name the bot "AICompetitionBot"
4. Copy the entire code from `AICompetitionBot.cs`
5. Paste into the code editor
6. Click **Build** to compile

### Step 2: Configure Parameters
1. In the cBot instances panel, create a new instance
2. Select your preferred timeframe (H1 recommended)
3. Adjust parameters based on your risk tolerance:
   - **Conservative**: Risk 0.5%, Max DD 3%, Min Signal 3
   - **Moderate**: Risk 1.5%, Max DD 5%, Min Signal 2 (Default)
   - **Aggressive**: Risk 2.5%, Max DD 8%, Min Signal 1

### Step 3: Start Live Trading
1. Ensure all target symbols are available in your broker
2. Verify account has sufficient margin
3. Click **Start** to begin automated trading

## 📈 Optimization Guide

### Backtesting Recommendations
1. **Period**: Use at least 6 months of data
2. **Timeframes**: H1 or H4 work best
3. **Key Parameters to Optimize**:
   - Fast/Slow MA Periods
   - RSI Overbought/Oversold levels
   - Risk Reward Ratio
   - Signal Strength threshold

### Walk-Forward Analysis
1. Split data: 70% in-sample, 30% out-of-sample
2. Optimize on in-sample data
3. Validate on out-of-sample data
4. Re-optimize monthly for best results

## 🛡️ Risk Management Features

### Position Sizing
```
Position Size = (Account Equity × Risk%) / (Stop Loss in Pips × Pip Value)
```

### Dynamic Stop Loss
- Based on ATR for market-adaptive stops
- Minimum 10 pips, Maximum 100 pips (adjusted for Gold/Crypto)
- Multiplier varies by market regime

### Trailing Stop
- Activates when position is profitable
- Trails at ATR × Multiplier distance
- Locks in profits during favorable moves

### Break-Even Protection
- Moves stop to entry + spread after specified profit
- Eliminates risk after threshold reached

### Daily Drawdown Limit
- Suspends trading when daily loss limit hit
- Resets at midnight UTC
- Protects account from catastrophic losses

## 📊 Performance Tracking

The bot logs comprehensive performance metrics:
- Total trades and win rate
- Profit/loss per trade
- Running equity curve
- Individual trade details with entry/exit reasons

## ⚠️ Important Notes

### Broker Requirements
- MetaQuotes symbols may differ (e.g., XAUUSDm, BTCUSDm)
- Ensure all target symbols are available
- Verify minimum lot sizes match your account type

### Market Conditions
- Performance varies with market volatility
- Ranging markets may produce fewer signals
- High-impact news can cause slippage

### Recommended Settings by Account Size
| Account Size | Risk % | Max Positions | Max Daily DD |
|--------------|--------|---------------|--------------|
| < $1,000 | 0.5% | 2 | 3% |
| $1,000 - $10,000 | 1.0% | 3 | 5% |
| $10,000 - $50,000 | 1.5% | 3 | 5% |
| > $50,000 | 2.0% | 4 | 6% |

## 📝 Version History

### v1.0.0
- Initial release
- Multi-instrument support (XAUUSD, EURUSD, GBPUSD, BTCUSD)
- Adaptive strategy selection
- Comprehensive risk management
- Production-ready error handling

## 📜 License

This trading bot is provided for competition purposes. Use at your own risk. Past performance does not guarantee future results. Always test thoroughly in demo before live trading.

## 🔧 Troubleshooting

### Bot Won't Start
- Check if all symbols are available
- Verify sufficient account balance
- Review logs for initialization errors

### No Trades Executed
- Increase signal sensitivity (lower Min Signal Strength)
- Check if daily drawdown limit was hit
- Verify market hours (some pairs don't trade 24/7)

### Unexpected Losses
- Review position sizing settings
- Check spread costs vs. ATR-based stops
- Consider reducing max open positions

---

**Disclaimer**: Trading forex, gold, and cryptocurrencies involves substantial risk of loss. This bot is provided as-is without warranty. Always practice responsible risk management and never trade with money you cannot afford to lose.
