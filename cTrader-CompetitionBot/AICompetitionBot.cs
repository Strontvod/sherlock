// ============================================================================
// AICompetitionBot - Production-Ready cTrader Trading Bot
// Version: 1.0.0
// Author: AI Trading Competition Entry
// Description: Multi-instrument, multi-strategy autonomous trading bot
//              optimized for maximum profitability in live trading conditions
// ============================================================================

using System;
using System.Collections.Generic;
using System.Linq;
using cAlgo.API;
using cAlgo.API.Indicators;
using cAlgo.API.Internals;

namespace cAlgo.Robots
{
    [Robot(TimeZone = TimeZones.UTC, AccessRights = AccessRights.None)]
    public class AICompetitionBot : Robot
    {
        #region Parameters - Risk Management

        [Parameter("Risk Per Trade (%)", Group = "Risk Management", DefaultValue = 1.5, MinValue = 0.1, MaxValue = 5.0)]
        public double RiskPercentage { get; set; }

        [Parameter("Max Daily Drawdown (%)", Group = "Risk Management", DefaultValue = 5.0, MinValue = 1.0, MaxValue = 15.0)]
        public double MaxDailyDrawdown { get; set; }

        [Parameter("Max Open Positions", Group = "Risk Management", DefaultValue = 3, MinValue = 1, MaxValue = 10)]
        public int MaxOpenPositions { get; set; }

        [Parameter("Max Correlation Positions", Group = "Risk Management", DefaultValue = 2, MinValue = 1, MaxValue = 5)]
        public int MaxCorrelatedPositions { get; set; }

        #endregion

        #region Parameters - Instrument Selection

        [Parameter("Enable XAUUSD (Gold)", Group = "Instruments", DefaultValue = true)]
        public bool EnableGold { get; set; }

        [Parameter("Enable EURUSD", Group = "Instruments", DefaultValue = true)]
        public bool EnableEURUSD { get; set; }

        [Parameter("Enable GBPUSD", Group = "Instruments", DefaultValue = true)]
        public bool EnableGBPUSD { get; set; }

        [Parameter("Enable BTCUSD", Group = "Instruments", DefaultValue = true)]
        public bool EnableBTCUSD { get; set; }

        [Parameter("Symbol Evaluation Period (Bars)", Group = "Instruments", DefaultValue = 50, MinValue = 20, MaxValue = 200)]
        public int EvaluationPeriod { get; set; }

        #endregion

        #region Parameters - Entry Conditions

        [Parameter("Fast MA Period", Group = "Entry", DefaultValue = 10, MinValue = 5, MaxValue = 50)]
        public int FastMAPeriod { get; set; }

        [Parameter("Slow MA Period", Group = "Entry", DefaultValue = 25, MinValue = 10, MaxValue = 100)]
        public int SlowMAPeriod { get; set; }

        [Parameter("RSI Period", Group = "Entry", DefaultValue = 14, MinValue = 7, MaxValue = 21)]
        public int RSIPeriod { get; set; }

        [Parameter("RSI Overbought", Group = "Entry", DefaultValue = 70, MinValue = 60, MaxValue = 85)]
        public int RSIOverbought { get; set; }

        [Parameter("RSI Oversold", Group = "Entry", DefaultValue = 30, MinValue = 15, MaxValue = 40)]
        public int RSIOversold { get; set; }

        [Parameter("MACD Fast Period", Group = "Entry", DefaultValue = 12, MinValue = 8, MaxValue = 20)]
        public int MACDFastPeriod { get; set; }

        [Parameter("MACD Slow Period", Group = "Entry", DefaultValue = 26, MinValue = 20, MaxValue = 40)]
        public int MACDSlowPeriod { get; set; }

        [Parameter("MACD Signal Period", Group = "Entry", DefaultValue = 9, MinValue = 5, MaxValue = 15)]
        public int MACDSignalPeriod { get; set; }

        [Parameter("Bollinger Period", Group = "Entry", DefaultValue = 20, MinValue = 10, MaxValue = 50)]
        public int BollingerPeriod { get; set; }

        [Parameter("Bollinger StdDev", Group = "Entry", DefaultValue = 2.0, MinValue = 1.0, MaxValue = 3.0)]
        public double BollingerStdDev { get; set; }

        [Parameter("ATR Period", Group = "Entry", DefaultValue = 14, MinValue = 7, MaxValue = 21)]
        public int ATRPeriod { get; set; }

        #endregion

        #region Parameters - Exit Conditions

        [Parameter("Risk Reward Ratio", Group = "Exit", DefaultValue = 2.0, MinValue = 1.5, MaxValue = 5.0)]
        public double RiskRewardRatio { get; set; }

        [Parameter("Use Trailing Stop", Group = "Exit", DefaultValue = true)]
        public bool UseTrailingStop { get; set; }

        [Parameter("Trailing Stop ATR Multiplier", Group = "Exit", DefaultValue = 2.0, MinValue = 1.0, MaxValue = 4.0)]
        public double TrailingStopATRMultiplier { get; set; }

        [Parameter("Max Trade Duration (Hours)", Group = "Exit", DefaultValue = 48, MinValue = 1, MaxValue = 168)]
        public int MaxTradeDurationHours { get; set; }

        [Parameter("Break-Even After ATR Move", Group = "Exit", DefaultValue = 1.5, MinValue = 0.5, MaxValue = 3.0)]
        public double BreakEvenATRMultiplier { get; set; }

        #endregion

        #region Parameters - Strategy Selection

        [Parameter("Strategy Mode", Group = "Strategy", DefaultValue = StrategyMode.Adaptive)]
        public StrategyMode ActiveStrategy { get; set; }

        [Parameter("Min Signal Strength", Group = "Strategy", DefaultValue = 2, MinValue = 1, MaxValue = 5)]
        public int MinSignalStrength { get; set; }

        #endregion

        #region Enums

        public enum StrategyMode
        {
            TrendFollowing,
            MeanReversion,
            Breakout,
            Adaptive
        }

        public enum MarketRegime
        {
            Trending,
            Ranging,
            Volatile,
            Quiet
        }

        public enum SignalType
        {
            None,
            Buy,
            Sell
        }

        #endregion

        #region Private Fields

        // Instrument data structures
        private Dictionary<string, InstrumentData> _instruments;
        private string _currentBestInstrument;

        // Performance tracking
        private double _startingBalance;
        private double _dailyStartBalance;
        private DateTime _lastDailyReset;
        private int _totalTrades;
        private int _winningTrades;
        private int _losingTrades;

        // Trade management
        private const string BotLabel = "AICompBot";
        private DateTime _lastEvaluationTime;
        private readonly TimeSpan _evaluationInterval = TimeSpan.FromMinutes(15);

        // Fail-safe flags
        private bool _tradingEnabled = true;
        private bool _isInitialized = false;

        #endregion

        #region Instrument Data Class

        private class InstrumentData
        {
            public Symbol Symbol { get; set; }
            public Bars Bars { get; set; }
            public MovingAverage FastMA { get; set; }
            public MovingAverage SlowMA { get; set; }
            public RelativeStrengthIndex RSI { get; set; }
            public MacdCrossOver MACD { get; set; }
            public BollingerBands Bollinger { get; set; }
            public AverageTrueRange ATR { get; set; }
            public double Score { get; set; }
            public MarketRegime Regime { get; set; }
            public bool IsActive { get; set; }
            public DateTime LastTradeTime { get; set; }
            public int ConsecutiveLosses { get; set; }
        }

        #endregion

        #region Lifecycle Methods

        protected override void OnStart()
        {
            try
            {
                LogInfo("========================================");
                LogInfo("AI Competition Bot Starting...");
                LogInfo($"Account Balance: {Account.Balance:C}");
                LogInfo($"Risk Per Trade: {RiskPercentage}%");
                LogInfo("========================================");

                // Initialize performance tracking
                _startingBalance = Account.Balance;
                _dailyStartBalance = Account.Balance;
                _lastDailyReset = Server.Time.Date;

                // Initialize instruments dictionary
                _instruments = new Dictionary<string, InstrumentData>();

                // Initialize each enabled instrument
                InitializeInstruments();

                if (_instruments.Count == 0)
                {
                    LogError("No instruments initialized. Bot will not trade.");
                    _tradingEnabled = false;
                    return;
                }

                // Perform initial instrument evaluation
                EvaluateInstruments();

                // Subscribe to position events
                Positions.Closed += OnPositionClosed;

                _isInitialized = true;
                LogInfo($"Initialization complete. Active instruments: {_instruments.Count}");
                LogInfo($"Best initial instrument: {_currentBestInstrument}");
            }
            catch (Exception ex)
            {
                LogError($"OnStart Error: {ex.Message}");
                _tradingEnabled = false;
            }
        }

        protected override void OnBar()
        {
            if (!_tradingEnabled || !_isInitialized)
                return;

            try
            {
                // Reset daily tracking at start of new day
                CheckDailyReset();

                // Check daily drawdown limit
                if (IsMaxDrawdownReached())
                {
                    LogWarning("Daily drawdown limit reached. Trading suspended until next day.");
                    return;
                }

                // Periodic instrument re-evaluation
                if (Server.Time - _lastEvaluationTime > _evaluationInterval)
                {
                    EvaluateInstruments();
                    _lastEvaluationTime = Server.Time;
                }

                // Manage existing positions
                ManageOpenPositions();

                // Check for new trading opportunities
                if (GetOpenPositionCount() < MaxOpenPositions)
                {
                    ScanForTrades();
                }
            }
            catch (Exception ex)
            {
                LogError($"OnBar Error: {ex.Message}");
            }
        }

        protected override void OnTick()
        {
            if (!_tradingEnabled || !_isInitialized)
                return;

            try
            {
                // Update trailing stops on tick for better precision
                if (UseTrailingStop)
                {
                    UpdateTrailingStops();
                }
            }
            catch (Exception ex)
            {
                LogError($"OnTick Error: {ex.Message}");
            }
        }

        protected override void OnStop()
        {
            try
            {
                // Log final performance statistics
                LogPerformanceReport();

                // Unsubscribe from events
                Positions.Closed -= OnPositionClosed;

                LogInfo("AI Competition Bot Stopped.");
            }
            catch (Exception ex)
            {
                LogError($"OnStop Error: {ex.Message}");
            }
        }

        #endregion

        #region Instrument Initialization and Evaluation

        private void InitializeInstruments()
        {
            var symbolsToInit = new List<(string symbolName, bool enabled)>
            {
                ("XAUUSD", EnableGold),
                ("EURUSD", EnableEURUSD),
                ("GBPUSD", EnableGBPUSD),
                ("BTCUSD", EnableBTCUSD)
            };

            foreach (var (symbolName, enabled) in symbolsToInit)
            {
                if (!enabled)
                    continue;

                try
                {
                    var symbol = Symbols.GetSymbol(symbolName);
                    if (symbol == null)
                    {
                        LogWarning($"Symbol {symbolName} not available.");
                        continue;
                    }

                    var bars = MarketData.GetBars(TimeFrame, symbolName);
                    if (bars == null || bars.Count < SlowMAPeriod + EvaluationPeriod)
                    {
                        LogWarning($"Insufficient data for {symbolName}.");
                        continue;
                    }

                    var instrData = new InstrumentData
                    {
                        Symbol = symbol,
                        Bars = bars,
                        FastMA = Indicators.MovingAverage(bars.ClosePrices, FastMAPeriod, MovingAverageType.Exponential),
                        SlowMA = Indicators.MovingAverage(bars.ClosePrices, SlowMAPeriod, MovingAverageType.Exponential),
                        RSI = Indicators.RelativeStrengthIndex(bars.ClosePrices, RSIPeriod),
                        MACD = Indicators.MacdCrossOver(bars.ClosePrices, MACDFastPeriod, MACDSlowPeriod, MACDSignalPeriod),
                        Bollinger = Indicators.BollingerBands(bars.ClosePrices, BollingerPeriod, BollingerStdDev, MovingAverageType.Simple),
                        ATR = Indicators.AverageTrueRange(bars, ATRPeriod, MovingAverageType.Exponential),
                        IsActive = true,
                        Score = 0,
                        ConsecutiveLosses = 0
                    };

                    _instruments[symbolName] = instrData;
                    LogInfo($"Initialized {symbolName} successfully.");
                }
                catch (Exception ex)
                {
                    LogWarning($"Failed to initialize {symbolName}: {ex.Message}");
                }
            }
        }

        private void EvaluateInstruments()
        {
            double bestScore = double.MinValue;
            string bestInstrument = null;

            foreach (var kvp in _instruments)
            {
                var symbolName = kvp.Key;
                var instrData = kvp.Value;

                try
                {
                    // Calculate instrument score based on multiple factors
                    double score = CalculateInstrumentScore(instrData);
                    instrData.Score = score;

                    // Determine market regime
                    instrData.Regime = DetermineMarketRegime(instrData);

                    LogInfo($"{symbolName}: Score={score:F2}, Regime={instrData.Regime}");

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestInstrument = symbolName;
                    }
                }
                catch (Exception ex)
                {
                    LogWarning($"Error evaluating {symbolName}: {ex.Message}");
                }
            }

            if (bestInstrument != null)
            {
                _currentBestInstrument = bestInstrument;
            }
        }

        private double CalculateInstrumentScore(InstrumentData instrData)
        {
            double score = 0;

            var bars = instrData.Bars;
            var atr = instrData.ATR;
            var symbol = instrData.Symbol;

            // 1. Volatility Score (ATR relative to price) - Higher is better for trading opportunities
            double atrPercent = (atr.Result.LastValue / symbol.Bid) * 100;
            double volatilityScore = Math.Min(atrPercent * 10, 30); // Cap at 30 points

            // 2. Spread Cost Score - Lower spread is better
            double spreadPercent = (symbol.Spread / symbol.Bid) * 100;
            double spreadScore = Math.Max(30 - spreadPercent * 1000, 0); // Up to 30 points

            // 3. Trend Strength Score - Strong trends are better for trend-following
            double trendStrength = CalculateTrendStrength(instrData);
            double trendScore = trendStrength * 20; // Up to 20 points

            // 4. Recent Momentum Score
            double momentum = CalculateMomentum(bars);
            double momentumScore = Math.Abs(momentum) * 10; // Up to ~20 points based on momentum

            // 5. RSI Position Score - Middle range RSI suggests room for movement
            double rsi = instrData.RSI.Result.LastValue;
            double rsiScore = 10 - Math.Abs(rsi - 50) * 0.2; // Best when RSI around 50

            score = volatilityScore + spreadScore + trendScore + momentumScore + rsiScore;

            // Penalty for consecutive losses on this instrument
            score -= instrData.ConsecutiveLosses * 5;

            return Math.Max(score, 0);
        }

        private double CalculateTrendStrength(InstrumentData instrData)
        {
            var fastMA = instrData.FastMA.Result.LastValue;
            var slowMA = instrData.SlowMA.Result.LastValue;
            var price = instrData.Symbol.Bid;

            // ADX-like calculation using MA separation
            double maSeparation = Math.Abs(fastMA - slowMA) / slowMA * 100;
            double priceAboveMA = (price - slowMA) / slowMA * 100;

            return Math.Min((maSeparation + Math.Abs(priceAboveMA)) / 2, 1.0);
        }

        private double CalculateMomentum(Bars bars)
        {
            if (bars.Count < EvaluationPeriod)
                return 0;

            double currentPrice = bars.ClosePrices.LastValue;
            double pastPrice = bars.ClosePrices.Last(EvaluationPeriod - 1);

            return (currentPrice - pastPrice) / pastPrice * 100;
        }

        private MarketRegime DetermineMarketRegime(InstrumentData instrData)
        {
            var atr = instrData.ATR.Result.LastValue;
            var bb = instrData.Bollinger;
            var bars = instrData.Bars;

            // Calculate Bollinger Band width as percentage
            double bbWidth = (bb.Top.LastValue - bb.Bottom.LastValue) / bb.Main.LastValue * 100;

            // Calculate average BB width for comparison
            double avgBBWidth = 0;
            int lookback = Math.Min(20, bars.Count - 1);
            for (int i = 1; i <= lookback; i++)
            {
                avgBBWidth += (bb.Top.Last(i) - bb.Bottom.Last(i)) / bb.Main.Last(i) * 100;
            }
            avgBBWidth /= lookback;

            // Trend determination
            double trendStrength = CalculateTrendStrength(instrData);

            // Regime classification
            if (bbWidth > avgBBWidth * 1.5)
            {
                return MarketRegime.Volatile;
            }
            else if (bbWidth < avgBBWidth * 0.5)
            {
                return MarketRegime.Quiet;
            }
            else if (trendStrength > 0.5)
            {
                return MarketRegime.Trending;
            }
            else
            {
                return MarketRegime.Ranging;
            }
        }

        #endregion

        #region Trading Logic

        private void ScanForTrades()
        {
            // Prioritize best-scoring instruments
            var sortedInstruments = _instruments
                .Where(x => x.Value.IsActive)
                .OrderByDescending(x => x.Value.Score)
                .ToList();

            foreach (var kvp in sortedInstruments)
            {
                var symbolName = kvp.Key;
                var instrData = kvp.Value;

                // Check if we can trade this instrument (correlation check)
                if (!CanTradeInstrument(symbolName))
                    continue;

                // Get trading signal based on strategy
                var signal = GetTradingSignal(instrData);

                if (signal.Type != SignalType.None && signal.Strength >= MinSignalStrength)
                {
                    ExecuteTrade(instrData, signal);

                    // Exit after placing a trade to manage risk
                    break;
                }
            }
        }

        private (SignalType Type, int Strength, string Reason) GetTradingSignal(InstrumentData instrData)
        {
            // Select strategy based on mode and market regime
            StrategyMode effectiveStrategy = ActiveStrategy;

            if (ActiveStrategy == StrategyMode.Adaptive)
            {
                effectiveStrategy = instrData.Regime switch
                {
                    MarketRegime.Trending => StrategyMode.TrendFollowing,
                    MarketRegime.Ranging => StrategyMode.MeanReversion,
                    MarketRegime.Volatile => StrategyMode.Breakout,
                    MarketRegime.Quiet => StrategyMode.MeanReversion,
                    _ => StrategyMode.TrendFollowing
                };
            }

            return effectiveStrategy switch
            {
                StrategyMode.TrendFollowing => GetTrendFollowingSignal(instrData),
                StrategyMode.MeanReversion => GetMeanReversionSignal(instrData),
                StrategyMode.Breakout => GetBreakoutSignal(instrData),
                _ => (SignalType.None, 0, "")
            };
        }

        private (SignalType Type, int Strength, string Reason) GetTrendFollowingSignal(InstrumentData instrData)
        {
            int buyStrength = 0;
            int sellStrength = 0;
            var reasons = new List<string>();

            var fastMA = instrData.FastMA.Result;
            var slowMA = instrData.SlowMA.Result;
            var rsi = instrData.RSI.Result;
            var macd = instrData.MACD;
            var price = instrData.Symbol.Bid;

            // 1. MA Crossover Signal
            bool fastAboveSlow = fastMA.LastValue > slowMA.LastValue;
            bool wasFastBelowSlow = fastMA.Last(1) <= slowMA.Last(1);
            bool wasFastAboveSlow = fastMA.Last(1) >= slowMA.Last(1);
            bool fastBelowSlow = fastMA.LastValue < slowMA.LastValue;

            if (fastAboveSlow && wasFastBelowSlow)
            {
                buyStrength += 2;
                reasons.Add("MA Bullish Cross");
            }
            else if (fastBelowSlow && wasFastAboveSlow)
            {
                sellStrength += 2;
                reasons.Add("MA Bearish Cross");
            }
            else if (fastAboveSlow)
            {
                buyStrength += 1;
            }
            else if (fastBelowSlow)
            {
                sellStrength += 1;
            }

            // 2. MACD Confirmation
            bool macdBullish = macd.MACD.LastValue > macd.Signal.LastValue;
            bool macdBearish = macd.MACD.LastValue < macd.Signal.LastValue;
            bool macdCrossBullish = macdBullish && macd.MACD.Last(1) <= macd.Signal.Last(1);
            bool macdCrossBearish = macdBearish && macd.MACD.Last(1) >= macd.Signal.Last(1);

            if (macdCrossBullish)
            {
                buyStrength += 2;
                reasons.Add("MACD Bullish Cross");
            }
            else if (macdCrossBearish)
            {
                sellStrength += 2;
                reasons.Add("MACD Bearish Cross");
            }
            else if (macdBullish && macd.Histogram.LastValue > 0)
            {
                buyStrength += 1;
            }
            else if (macdBearish && macd.Histogram.LastValue < 0)
            {
                sellStrength += 1;
            }

            // 3. RSI Filter - Avoid overbought/oversold in trend direction
            if (rsi.LastValue > 50 && rsi.LastValue < RSIOverbought)
            {
                buyStrength += 1;
            }
            else if (rsi.LastValue < 50 && rsi.LastValue > RSIOversold)
            {
                sellStrength += 1;
            }

            // 4. Price above/below slow MA
            if (price > slowMA.LastValue * 1.001) // 0.1% buffer
            {
                buyStrength += 1;
            }
            else if (price < slowMA.LastValue * 0.999)
            {
                sellStrength += 1;
            }

            // Determine final signal
            if (buyStrength >= MinSignalStrength && buyStrength > sellStrength)
            {
                return (SignalType.Buy, buyStrength, string.Join(", ", reasons));
            }
            else if (sellStrength >= MinSignalStrength && sellStrength > buyStrength)
            {
                return (SignalType.Sell, sellStrength, string.Join(", ", reasons));
            }

            return (SignalType.None, 0, "");
        }

        private (SignalType Type, int Strength, string Reason) GetMeanReversionSignal(InstrumentData instrData)
        {
            int buyStrength = 0;
            int sellStrength = 0;
            var reasons = new List<string>();

            var bb = instrData.Bollinger;
            var rsi = instrData.RSI.Result;
            var price = instrData.Symbol.Bid;

            // 1. Bollinger Band Touch/Break
            double lowerBand = bb.Bottom.LastValue;
            double upperBand = bb.Top.LastValue;
            double middleBand = bb.Main.LastValue;

            if (price <= lowerBand)
            {
                buyStrength += 2;
                reasons.Add("Price at Lower BB");
            }
            else if (price >= upperBand)
            {
                sellStrength += 2;
                reasons.Add("Price at Upper BB");
            }

            // 2. RSI Extremes
            if (rsi.LastValue <= RSIOversold)
            {
                buyStrength += 2;
                reasons.Add($"RSI Oversold ({rsi.LastValue:F1})");

                // RSI divergence check
                if (rsi.LastValue > rsi.Last(1) && instrData.Bars.ClosePrices.LastValue < instrData.Bars.ClosePrices.Last(1))
                {
                    buyStrength += 1;
                    reasons.Add("Bullish RSI Divergence");
                }
            }
            else if (rsi.LastValue >= RSIOverbought)
            {
                sellStrength += 2;
                reasons.Add($"RSI Overbought ({rsi.LastValue:F1})");

                // RSI divergence check
                if (rsi.LastValue < rsi.Last(1) && instrData.Bars.ClosePrices.LastValue > instrData.Bars.ClosePrices.Last(1))
                {
                    sellStrength += 1;
                    reasons.Add("Bearish RSI Divergence");
                }
            }

            // 3. Price stretched from middle band
            double distanceFromMiddle = (price - middleBand) / middleBand * 100;
            if (distanceFromMiddle < -1.5)
            {
                buyStrength += 1;
            }
            else if (distanceFromMiddle > 1.5)
            {
                sellStrength += 1;
            }

            // 4. Candle pattern confirmation (bullish/bearish reversal)
            var bars = instrData.Bars;
            double lastClose = bars.ClosePrices.LastValue;
            double lastOpen = bars.OpenPrices.LastValue;
            double prevClose = bars.ClosePrices.Last(1);
            double prevOpen = bars.OpenPrices.Last(1);

            // Bullish engulfing
            if (lastClose > lastOpen && prevClose < prevOpen &&
                lastClose > prevOpen && lastOpen < prevClose)
            {
                buyStrength += 1;
                reasons.Add("Bullish Engulfing");
            }
            // Bearish engulfing
            else if (lastClose < lastOpen && prevClose > prevOpen &&
                     lastClose < prevOpen && lastOpen > prevClose)
            {
                sellStrength += 1;
                reasons.Add("Bearish Engulfing");
            }

            // Determine final signal
            if (buyStrength >= MinSignalStrength && buyStrength > sellStrength)
            {
                return (SignalType.Buy, buyStrength, string.Join(", ", reasons));
            }
            else if (sellStrength >= MinSignalStrength && sellStrength > buyStrength)
            {
                return (SignalType.Sell, sellStrength, string.Join(", ", reasons));
            }

            return (SignalType.None, 0, "");
        }

        private (SignalType Type, int Strength, string Reason) GetBreakoutSignal(InstrumentData instrData)
        {
            int buyStrength = 0;
            int sellStrength = 0;
            var reasons = new List<string>();

            var bars = instrData.Bars;
            var bb = instrData.Bollinger;
            var atr = instrData.ATR.Result.LastValue;
            var price = instrData.Symbol.Bid;

            // Calculate recent high/low
            double recentHigh = double.MinValue;
            double recentLow = double.MaxValue;
            int lookback = Math.Min(20, bars.Count - 1);

            for (int i = 1; i <= lookback; i++)
            {
                recentHigh = Math.Max(recentHigh, bars.HighPrices.Last(i));
                recentLow = Math.Min(recentLow, bars.LowPrices.Last(i));
            }

            // 1. Breakout above recent high
            if (bars.ClosePrices.LastValue > recentHigh)
            {
                buyStrength += 2;
                reasons.Add("Breakout Above Recent High");
            }
            // Breakout below recent low
            else if (bars.ClosePrices.LastValue < recentLow)
            {
                sellStrength += 2;
                reasons.Add("Breakout Below Recent Low");
            }

            // 2. Bollinger Band squeeze and expansion
            double currentBBWidth = bb.Top.LastValue - bb.Bottom.LastValue;
            double prevBBWidth = bb.Top.Last(1) - bb.Bottom.Last(1);
            double avgBBWidth = 0;

            for (int i = 2; i <= Math.Min(20, bars.Count - 1); i++)
            {
                avgBBWidth += bb.Top.Last(i) - bb.Bottom.Last(i);
            }
            avgBBWidth /= Math.Min(18, bars.Count - 3);

            bool isSqueeze = prevBBWidth < avgBBWidth * 0.7;
            bool isExpanding = currentBBWidth > prevBBWidth * 1.1;

            if (isSqueeze && isExpanding)
            {
                if (price > bb.Main.LastValue)
                {
                    buyStrength += 2;
                    reasons.Add("BB Squeeze Breakout Up");
                }
                else
                {
                    sellStrength += 2;
                    reasons.Add("BB Squeeze Breakout Down");
                }
            }

            // 3. Strong momentum confirmation
            double momentum = (bars.ClosePrices.LastValue - bars.ClosePrices.Last(5)) / bars.ClosePrices.Last(5) * 100;

            if (momentum > 1.0)
            {
                buyStrength += 1;
                reasons.Add($"Strong Bullish Momentum ({momentum:F2}%)");
            }
            else if (momentum < -1.0)
            {
                sellStrength += 1;
                reasons.Add($"Strong Bearish Momentum ({momentum:F2}%)");
            }

            // 4. Volume proxy using ATR expansion
            double prevATR = instrData.ATR.Result.Last(1);
            if (atr > prevATR * 1.2)
            {
                if (buyStrength > 0) buyStrength += 1;
                if (sellStrength > 0) sellStrength += 1;
                reasons.Add("Increasing Volatility");
            }

            // Determine final signal
            if (buyStrength >= MinSignalStrength && buyStrength > sellStrength)
            {
                return (SignalType.Buy, buyStrength, string.Join(", ", reasons));
            }
            else if (sellStrength >= MinSignalStrength && sellStrength > buyStrength)
            {
                return (SignalType.Sell, sellStrength, string.Join(", ", reasons));
            }

            return (SignalType.None, 0, "");
        }

        private void ExecuteTrade(InstrumentData instrData, (SignalType Type, int Strength, string Reason) signal)
        {
            try
            {
                var symbol = instrData.Symbol;
                var atr = instrData.ATR.Result.LastValue;

                // Calculate position size based on risk
                double stopLossPips = CalculateStopLossPips(instrData, signal.Type);
                double volume = CalculatePositionSize(symbol, stopLossPips);

                if (volume < symbol.VolumeInUnitsMin)
                {
                    LogWarning($"Calculated volume {volume} below minimum for {symbol.Name}. Skipping trade.");
                    return;
                }

                volume = symbol.NormalizeVolumeInUnits(volume);

                // Calculate stop loss and take profit prices
                double stopLossPrice;
                double takeProfitPrice;

                if (signal.Type == SignalType.Buy)
                {
                    stopLossPrice = symbol.Ask - stopLossPips * symbol.PipSize;
                    takeProfitPrice = symbol.Ask + (stopLossPips * RiskRewardRatio) * symbol.PipSize;
                }
                else
                {
                    stopLossPrice = symbol.Bid + stopLossPips * symbol.PipSize;
                    takeProfitPrice = symbol.Bid - (stopLossPips * RiskRewardRatio) * symbol.PipSize;
                }

                // Create unique label for position tracking
                string label = $"{BotLabel}_{symbol.Name}_{Server.Time.Ticks}";

                // Execute trade
                TradeResult result;
                if (signal.Type == SignalType.Buy)
                {
                    result = ExecuteMarketOrder(TradeType.Buy, symbol.Name, volume, label, stopLossPips, stopLossPips * RiskRewardRatio);
                }
                else
                {
                    result = ExecuteMarketOrder(TradeType.Sell, symbol.Name, volume, label, stopLossPips, stopLossPips * RiskRewardRatio);
                }

                if (result.IsSuccessful)
                {
                    instrData.LastTradeTime = Server.Time;
                    _totalTrades++;

                    LogInfo($"TRADE EXECUTED: {signal.Type} {symbol.Name}");
                    LogInfo($"  Volume: {volume:F2}, Entry: {result.Position.EntryPrice:F5}");
                    LogInfo($"  SL: {stopLossPips:F1} pips, TP: {stopLossPips * RiskRewardRatio:F1} pips");
                    LogInfo($"  Reason: {signal.Reason}");
                    LogInfo($"  Signal Strength: {signal.Strength}");
                }
                else
                {
                    LogError($"Trade failed for {symbol.Name}: {result.Error}");
                }
            }
            catch (Exception ex)
            {
                LogError($"ExecuteTrade Error: {ex.Message}");
            }
        }

        #endregion

        #region Position Management

        private void ManageOpenPositions()
        {
            var botPositions = Positions.Where(p => p.Label != null && p.Label.StartsWith(BotLabel)).ToList();

            foreach (var position in botPositions)
            {
                try
                {
                    // Time-based exit
                    TimeSpan positionAge = Server.Time - position.EntryTime;
                    if (positionAge.TotalHours >= MaxTradeDurationHours)
                    {
                        ClosePosition(position);
                        LogInfo($"Closed {position.SymbolName} due to max duration ({MaxTradeDurationHours}h)");
                        continue;
                    }

                    // Move to break-even if in sufficient profit
                    if (position.StopLoss.HasValue)
                    {
                        var instrData = GetInstrumentData(position.SymbolName);
                        if (instrData != null)
                        {
                            double atr = instrData.ATR.Result.LastValue;
                            double breakEvenThreshold = atr * BreakEvenATRMultiplier;

                            double profitInPrice = position.TradeType == TradeType.Buy
                                ? position.Symbol.Bid - position.EntryPrice
                                : position.EntryPrice - position.Symbol.Ask;

                            if (profitInPrice > breakEvenThreshold)
                            {
                                double newStopLoss = position.TradeType == TradeType.Buy
                                    ? position.EntryPrice + position.Symbol.Spread
                                    : position.EntryPrice - position.Symbol.Spread;

                                // Only move SL if it improves the position
                                if (position.TradeType == TradeType.Buy && newStopLoss > position.StopLoss.Value)
                                {
                                    ModifyPosition(position, newStopLoss, position.TakeProfit);
                                    LogInfo($"Moved {position.SymbolName} to break-even");
                                }
                                else if (position.TradeType == TradeType.Sell && newStopLoss < position.StopLoss.Value)
                                {
                                    ModifyPosition(position, newStopLoss, position.TakeProfit);
                                    LogInfo($"Moved {position.SymbolName} to break-even");
                                }
                            }
                        }
                    }

                    // Check for adverse market conditions (significant drawdown)
                    if (position.Pips < -50) // 50 pips adverse
                    {
                        var instrData = GetInstrumentData(position.SymbolName);
                        if (instrData != null)
                        {
                            var signal = GetTradingSignal(instrData);
                            // If signal now opposes our position, exit early
                            if ((position.TradeType == TradeType.Buy && signal.Type == SignalType.Sell && signal.Strength >= 3) ||
                                (position.TradeType == TradeType.Sell && signal.Type == SignalType.Buy && signal.Strength >= 3))
                            {
                                ClosePosition(position);
                                LogInfo($"Early exit {position.SymbolName}: Strong opposing signal detected");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogError($"Position management error for {position.SymbolName}: {ex.Message}");
                }
            }
        }

        private void UpdateTrailingStops()
        {
            var botPositions = Positions.Where(p => p.Label != null && p.Label.StartsWith(BotLabel)).ToList();

            foreach (var position in botPositions)
            {
                try
                {
                    var instrData = GetInstrumentData(position.SymbolName);
                    if (instrData == null) continue;

                    double atr = instrData.ATR.Result.LastValue;
                    double trailingDistance = atr * TrailingStopATRMultiplier;

                    if (position.TradeType == TradeType.Buy)
                    {
                        double newStopLoss = position.Symbol.Bid - trailingDistance;
                        if (position.StopLoss.HasValue && newStopLoss > position.StopLoss.Value &&
                            newStopLoss > position.EntryPrice) // Only trail if in profit
                        {
                            ModifyPosition(position, newStopLoss, position.TakeProfit);
                        }
                    }
                    else
                    {
                        double newStopLoss = position.Symbol.Ask + trailingDistance;
                        if (position.StopLoss.HasValue && newStopLoss < position.StopLoss.Value &&
                            newStopLoss < position.EntryPrice) // Only trail if in profit
                        {
                            ModifyPosition(position, newStopLoss, position.TakeProfit);
                        }
                    }
                }
                catch (Exception ex)
                {
                    LogError($"Trailing stop error for {position.SymbolName}: {ex.Message}");
                }
            }
        }

        private void OnPositionClosed(PositionClosedEventArgs args)
        {
            var position = args.Position;

            if (position.Label == null || !position.Label.StartsWith(BotLabel))
                return;

            try
            {
                var instrData = GetInstrumentData(position.SymbolName);

                if (position.GrossProfit > 0)
                {
                    _winningTrades++;
                    if (instrData != null)
                    {
                        instrData.ConsecutiveLosses = 0;
                    }
                    LogInfo($"WIN: {position.SymbolName}, Profit: {position.GrossProfit:C}, Pips: {position.Pips:F1}");
                }
                else
                {
                    _losingTrades++;
                    if (instrData != null)
                    {
                        instrData.ConsecutiveLosses++;
                    }
                    LogInfo($"LOSS: {position.SymbolName}, Loss: {position.GrossProfit:C}, Pips: {position.Pips:F1}");
                }

                LogInfo($"Running Stats - Wins: {_winningTrades}, Losses: {_losingTrades}, Win Rate: {GetWinRate():F1}%");
            }
            catch (Exception ex)
            {
                LogError($"OnPositionClosed Error: {ex.Message}");
            }
        }

        #endregion

        #region Risk Management

        private double CalculatePositionSize(Symbol symbol, double stopLossPips)
        {
            // Risk amount in account currency
            double riskAmount = Account.Equity * (RiskPercentage / 100.0);

            // Value per pip for 1 lot
            double pipValue = symbol.PipValue;

            // Calculate volume
            double volumeInUnits = riskAmount / (stopLossPips * pipValue);

            // Apply limits
            volumeInUnits = Math.Min(volumeInUnits, symbol.VolumeInUnitsMax);
            volumeInUnits = Math.Max(volumeInUnits, symbol.VolumeInUnitsMin);

            return volumeInUnits;
        }

        private double CalculateStopLossPips(InstrumentData instrData, SignalType signalType)
        {
            double atr = instrData.ATR.Result.LastValue;
            double atrInPips = atr / instrData.Symbol.PipSize;

            // Stop loss is 1.5x ATR for trend-following, 2x for mean reversion
            double multiplier = instrData.Regime == MarketRegime.Ranging ? 2.0 : 1.5;
            double stopLossPips = atrInPips * multiplier;

            // Minimum stop loss of 10 pips, maximum of 100 pips
            stopLossPips = Math.Max(10, Math.Min(stopLossPips, 100));

            // For Gold (XAUUSD), different pip calculations may apply
            if (instrData.Symbol.Name.Contains("XAU"))
            {
                stopLossPips = Math.Max(30, Math.Min(stopLossPips * 3, 300));
            }

            // For crypto, wider stops
            if (instrData.Symbol.Name.Contains("BTC"))
            {
                stopLossPips = Math.Max(50, Math.Min(stopLossPips * 5, 500));
            }

            return stopLossPips;
        }

        private bool CanTradeInstrument(string symbolName)
        {
            // Check max open positions
            int openCount = GetOpenPositionCount();
            if (openCount >= MaxOpenPositions)
                return false;

            // Check correlation - limit positions in correlated pairs
            int usdPairCount = 0;
            foreach (var pos in Positions)
            {
                if (pos.Label != null && pos.Label.StartsWith(BotLabel))
                {
                    if (pos.SymbolName.Contains("USD"))
                        usdPairCount++;
                }
            }

            if (symbolName.Contains("USD") && usdPairCount >= MaxCorrelatedPositions)
                return false;

            // Check if already have position in this symbol
            bool hasPosition = Positions.Any(p =>
                p.Label != null &&
                p.Label.StartsWith(BotLabel) &&
                p.SymbolName == symbolName);

            if (hasPosition)
                return false;

            return true;
        }

        private bool IsMaxDrawdownReached()
        {
            double currentDrawdown = (_dailyStartBalance - Account.Equity) / _dailyStartBalance * 100;
            return currentDrawdown >= MaxDailyDrawdown;
        }

        private void CheckDailyReset()
        {
            if (Server.Time.Date > _lastDailyReset)
            {
                _dailyStartBalance = Account.Equity;
                _lastDailyReset = Server.Time.Date;
                LogInfo($"Daily reset. New balance baseline: {_dailyStartBalance:C}");
            }
        }

        #endregion

        #region Helper Methods

        private InstrumentData GetInstrumentData(string symbolName)
        {
            return _instruments.TryGetValue(symbolName, out var data) ? data : null;
        }

        private int GetOpenPositionCount()
        {
            return Positions.Count(p => p.Label != null && p.Label.StartsWith(BotLabel));
        }

        private double GetWinRate()
        {
            int total = _winningTrades + _losingTrades;
            return total > 0 ? (_winningTrades / (double)total) * 100 : 0;
        }

        private void LogPerformanceReport()
        {
            double totalReturn = ((Account.Equity - _startingBalance) / _startingBalance) * 100;
            double avgProfit = _totalTrades > 0 ? (Account.Equity - _startingBalance) / _totalTrades : 0;

            LogInfo("========================================");
            LogInfo("PERFORMANCE REPORT");
            LogInfo("========================================");
            LogInfo($"Starting Balance: {_startingBalance:C}");
            LogInfo($"Ending Balance: {Account.Equity:C}");
            LogInfo($"Total Return: {totalReturn:F2}%");
            LogInfo($"Total Trades: {_totalTrades}");
            LogInfo($"Winning Trades: {_winningTrades}");
            LogInfo($"Losing Trades: {_losingTrades}");
            LogInfo($"Win Rate: {GetWinRate():F1}%");
            LogInfo($"Average P/L per Trade: {avgProfit:C}");
            LogInfo("========================================");
        }

        #endregion

        #region Logging

        private void LogInfo(string message)
        {
            Print($"[INFO] {Server.Time:yyyy-MM-dd HH:mm:ss} - {message}");
        }

        private void LogWarning(string message)
        {
            Print($"[WARN] {Server.Time:yyyy-MM-dd HH:mm:ss} - {message}");
        }

        private void LogError(string message)
        {
            Print($"[ERROR] {Server.Time:yyyy-MM-dd HH:mm:ss} - {message}");
        }

        #endregion
    }
}
