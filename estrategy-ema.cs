#region Using declarations
using System;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using NinjaTrader.Cbi;
using NinjaTrader.Gui.Tools;
using NinjaTrader.NinjaScript;
using NinjaTrader.NinjaScript.Strategies;
using NinjaTrader.Data;
using NinjaTrader.NinjaScript.Indicators;
#endregion

namespace NinjaTrader.NinjaScript.Strategies
{
    public class TradingClubV4 : Strategy
    {
        private EMA ema1;
        private EMA ema2;
        private SMA sma1;
        private SMA sma2;

        private int todayWinTrades = 0;
        private int todayLossTrades = 0;
        private int lastWinTrades = 0;
        private int lastLossTrades = 0;
        private DateTime currentDay = DateTime.MinValue;
        private TimeZoneInfo nyTimeZone;

        [NinjaScriptProperty]
        [Display(Name = "Start Hour", Order = 1, GroupName = "Horario")]
        public int A_StartHour { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Start Minute", Order = 2, GroupName = "Horario")]
        public int B_StartMinute { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "End Hour", Order = 3, GroupName = "Horario")]
        public int C_EndHour { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "End Minute", Order = 4, GroupName = "Horario")]
        public int D_EndMinute { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Días de Trading", Order = 5, GroupName = "Sesión")]
        public string TradingDays { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Usar Filtro", Order = 6, GroupName = "Condiciones")]
        public bool UseFilter { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Máximo Rango de Vela", Order = 7, GroupName = "Condiciones")]
        public double MaxCandleRange { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Take Profit", Order = 8, GroupName = "Gestión")]
        public double TakeProfit { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Stop Loss", Order = 9, GroupName = "Gestión")]
        public double StopLoss { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Máx. Ganadoras por Día", Order = 10, GroupName = "Gestión")]
        public int MaxWinningTradesPerDay { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Máx. Perdedoras por Día", Order = 11, GroupName = "Gestión")]
        public int MaxLosingTradesPerDay { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Tipo de Media", Order = 12, GroupName = "Medias")]
        public MATypeV4 MAType { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Periodo MA1", Order = 13, GroupName = "Medias")]
        public int MALength1 { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Fuente MA1", Order = 14, GroupName = "Medias")]
        public PriceTypeV4 MASource1 { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Periodo MA2", Order = 15, GroupName = "Medias")]
        public int MALength2 { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Fuente MA2", Order = 16, GroupName = "Medias")]
        public PriceTypeV4 MASource2 { get; set; }

        [NinjaScriptProperty]
        [Display(Name = "Tipo de Entrada", Order = 17, GroupName = "Estrategia")]
        public EntryTypeV4 AllowedEntryType { get; set; }

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "TradingClubV4";  // Cambié el nombre a TradingClubV4
                Calculate = Calculate.OnBarClose;
                EntriesPerDirection = 1;
                EntryHandling = EntryHandling.AllEntries;
                IsExitOnSessionCloseStrategy = false;
                ExitOnSessionCloseSeconds = 30;
                MaximumBarsLookBack = MaximumBarsLookBack.TwoHundredFiftySix;
                OrderFillResolution = OrderFillResolution.Standard;
                Slippage = 0;
                StartBehavior = StartBehavior.WaitUntilFlat;
                TimeInForce = TimeInForce.Gtc;
                TraceOrders = false;
                RealtimeErrorHandling = RealtimeErrorHandling.StopCancelClose;
                StopTargetHandling = StopTargetHandling.PerEntryExecution;
                BarsRequiredToTrade = 20;

                A_StartHour = 9;
                B_StartMinute = 30;
                C_EndHour = 16;
                D_EndMinute = 0;
                TradingDays = "23456";
                UseFilter = false;
                MaxCandleRange = 120;
                TakeProfit = 60;
                StopLoss = 30;
                MaxWinningTradesPerDay = 1;
                MaxLosingTradesPerDay = 1;
                MAType = MATypeV4.EMA;
                MALength1 = 50;
                MASource1 = PriceTypeV4.Close;
                MALength2 = 100;
                MASource2 = PriceTypeV4.Close;
                AllowedEntryType = EntryTypeV4.Both;

                try
                {
                    nyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
                }
                catch
                {
                    try { nyTimeZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York"); }
                    catch { nyTimeZone = TimeZoneInfo.CreateCustomTimeZone("EST", TimeSpan.FromHours(-5), "Eastern", "Eastern"); }
                }
            }
            else if (State == State.DataLoaded)
            {
                if (MAType == MATypeV4.EMA)
                {
                    ema1 = EMA(PriceTypeExtensionsV4.ToSeries(MASource1, this), MALength1);
                    ema2 = EMA(PriceTypeExtensionsV4.ToSeries(MASource2, this), MALength2);
                }
                else
                {
                    sma1 = SMA(PriceTypeExtensionsV4.ToSeries(MASource1, this), MALength1);
                    sma2 = SMA(PriceTypeExtensionsV4.ToSeries(MASource2, this), MALength2);
                }
            }
        }

        protected override void OnBarUpdate()
        {
            if (CurrentBar < Math.Max(MALength1, MALength2)) return;

            DateTime nyTime = TimeZoneInfo.ConvertTimeFromUtc(Time[0].ToUniversalTime(), nyTimeZone);

            if (nyTime.Date != currentDay)
            {
                todayWinTrades = 0;
                todayLossTrades = 0;
                lastWinTrades = SystemPerformance.AllTrades.Count(t => t.ProfitCurrency > 0);
                lastLossTrades = SystemPerformance.AllTrades.Count(t => t.ProfitCurrency < 0);
                currentDay = nyTime.Date;
            }
            else
            {
                todayWinTrades = SystemPerformance.AllTrades.Count(t => t.ProfitCurrency > 0) - lastWinTrades;
                todayLossTrades = SystemPerformance.AllTrades.Count(t => t.ProfitCurrency < 0) - lastLossTrades;
            }

            bool canTrade = todayWinTrades < MaxWinningTradesPerDay && todayLossTrades < MaxLosingTradesPerDay;

            double ma1 = MAType == MATypeV4.EMA ? ema1[0] : sma1[0];
            double ma2 = MAType == MATypeV4.EMA ? ema2[0] : sma2[0];

            bool inSession = IsInTradingSession(nyTime);

            bool preL = Enumerable.Range(0, Math.Min(20, CurrentBar)).Any(i => Close[i] < ma1 || Close[i] < ma2);
            bool preS = Enumerable.Range(0, Math.Min(20, CurrentBar)).Any(i => Close[i] > ma1 || Close[i] > ma2);

            bool maLong = ma1 > ma2;
            bool maShort = ma1 < ma2;

            bool longCross = CrossAbove(Close, ma1, 1);
            bool shortCross = CrossBelow(Close, ma1, 1);

            double ticksPerPoint = 1.0 / Instrument.MasterInstrument.TickSize;
            int takeProfitTicks = (int)Math.Round(TakeProfit * ticksPerPoint);
            int stopLossTicks = (int)Math.Round(StopLoss * ticksPerPoint);

            bool longCondition = (AllowedEntryType == EntryTypeV4.LongOnly || AllowedEntryType == EntryTypeV4.Both) &&
                                 longCross && maLong && preL && inSession && canTrade &&
                                 (!UseFilter || (High[0] - Low[0]) <= MaxCandleRange);

            bool shortCondition = (AllowedEntryType == EntryTypeV4.ShortOnly || AllowedEntryType == EntryTypeV4.Both) &&
                                  shortCross && maShort && preS && inSession && canTrade &&
                                  (!UseFilter || (High[0] - Low[0]) <= MaxCandleRange);

            if (longCondition && Position.MarketPosition != MarketPosition.Long)
            {
                EnterLong("Long");
                SetProfitTarget("Long", CalculationMode.Ticks, takeProfitTicks);
                SetStopLoss("Long", CalculationMode.Ticks, stopLossTicks, false);
            }
            else if (shortCondition && Position.MarketPosition != MarketPosition.Short)
            {
                EnterShort("Short");
                SetProfitTarget("Short", CalculationMode.Ticks, takeProfitTicks);
                SetStopLoss("Short", CalculationMode.Ticks, stopLossTicks, false);
            }
        }

        private bool IsInTradingSession(DateTime nyTime)
        {
            // Verificar hora actual
            TimeSpan now = nyTime.TimeOfDay;
            TimeSpan start = new TimeSpan(A_StartHour, B_StartMinute, 0);
            TimeSpan end = new TimeSpan(C_EndHour, D_EndMinute, 0);

            // Log para ver si las horas se están calculando bien
            Print("Hora actual: " + now);
            Print("Hora de inicio: " + start);
            Print("Hora de fin: " + end);

            bool timeOK = now >= start && now <= end;

            // Comprobar que el día de la semana está dentro de los días permitidos
            int dayOfWeek = (int)nyTime.DayOfWeek;
            int pineDayNum = dayOfWeek == 0 ? 1 : dayOfWeek + 1;
            bool dayOK = TradingDays.Contains(pineDayNum.ToString());

            return timeOK && dayOK;
        }
    }

    public enum MATypeV4
    {
        EMA,
        SMA
    }

    public enum PriceTypeV4
    {
        Open,
        High,
        Low,
        Close,
        Median,
        Typical,
        Weighted
    }

    public enum EntryTypeV4
    {
        LongOnly,
        ShortOnly,
        Both
    }

    public static class PriceTypeExtensionsV4
    {
        public static ISeries<double> ToSeries(PriceTypeV4 priceType, Strategy strategy)
        {
            switch (priceType)
            {
                case PriceTypeV4.Open: return strategy.Open;
                case PriceTypeV4.High: return strategy.High;
                case PriceTypeV4.Low: return strategy.Low;
                case PriceTypeV4.Close: return strategy.Close;
                case PriceTypeV4.Median: return strategy.Median;
                case PriceTypeV4.Typical: return strategy.Typical;
                case PriceTypeV4.Weighted: return strategy.Weighted;
                default: return strategy.Close;
            }
        }
    }
}
