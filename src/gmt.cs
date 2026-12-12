using System;

namespace MayaCalendar
{
    public class MayaDate
    {
        public LongCount LongCount { get; set; }
        
        public int TzolkinNumber { get; set; }
        public required string TzolkinName { get; set; }

        public int HaabDay { get; set; }
        public required string HaabMonth { get; set; }

        public override string ToString()
        {
            string haabDayStr = HaabDay == 0 
                ? "Ch'en / Asiento de" : HaabDay.ToString();
            return $"{LongCount} | {TzolkinNumber} {TzolkinName} | {haabDayStr} {HaabMonth}";
        }
    }

    public struct LongCount
    {
        public int Baktun { get; set; }
        public int Katun { get; set; }
        public int Tun { get; set; }
        public int Winal { get; set; }
        public int Kin { get; set; }

        public LongCount(int baktun, int katun, int tun, int winal, int kin)
        {
            Baktun = baktun;
            Katun = katun;
            Tun = tun;
            Winal = winal;
            Kin = kin;
        }

        public long ToTotalDays()
        {
            return (Baktun * 144000L) +
                   (Katun * 7200L) +
                   (Tun * 360L) +
                   (Winal * 20L) +
                   Kin;
        }

        public override string ToString() =>
            $"{Baktun}.{Katun}.{Tun}.{Winal}.{Kin}";
    }

    public static class MayaConverter
    {
        // Constante GMT estándar (11 de agosto de 3114 a.C. gregoriano = 0.0.0.0.0)
        // Nota: Geraldine Patrick discute esta constante frente a su propuesta 583172.
        public const long GMT_CORRELATION = 584283;

        private static readonly string[] TzolkinNames = {
            "Imix", "Ik'", "Ak'b'al", "K'an", "Chikchan",
            "Kimi", "Manik'", "Lamat", "Muluk", "Ok",
            "Chuwen", "Eb'", "B'en", "Ix", "Men",
            "K'ib'", "Kab'an", "Etz'nab'", "Kawak", "Ajaw"
        };

        private static readonly string[] HaabMonths = {
            "Pop", "Wo'", "Sip", "Sotz'", "Sek",
            "Xul", "Yaxk'in", "Mol", "Ch'en", "Yax",
            "Sak'", "Keh", "Mak", "K'ank'in", "Muwan'",
            "Pax", "K'ayab", "Kumk'u", "Wayeb'"
        };

        /// <summary>
        /// Convierte una fecha Gregoriana a Maya (Cuenta Larga, Tzolk'in y Haab').
        /// </summary>
        public static MayaDate GregorianToMaya(int year, int month, int day, 
            long correlation = GMT_CORRELATION)
        {
            long jdn = GregorianToJdn(year, month, day);
            long daysSinceCreation = jdn - correlation;

            if (daysSinceCreation < 0)
                throw new ArgumentOutOfRangeException(nameof(year), 
                    "La fecha es anterior al punto cero maya (0.0.0.0.0).");

            // 1. Cálculo de la Cuenta Larga
            long rem = daysSinceCreation;
            int baktun = (int)(rem / 144000); rem %= 144000;
            int katun  = (int)(rem / 7200);   rem %= 7200;
            int tun    = (int)(rem / 360);    rem %= 360;
            int winal  = (int)(rem / 20);
            int kin    = (int)(rem % 20);

            // 2. Cálculo del Tzolk'in (0.0.0.0.0 corresponde a 4 Ajaw)
            // 4 Ajaw -> numeral = 4 (índice 3 en base 0), veintena = Ajaw (índice 19)
            int tzolkinNum = (int)(((daysSinceCreation + 3) % 13) + 1);
            int tzolkinNameIdx = (int)((daysSinceCreation + 19) % 20);

            // 3. Cálculo del Haab' (0.0.0.0.0 corresponde a 8 Kumk'u)
            // 8 Kumk'u es el día 348 del año Haab' de 365 días (17 * 20 + 8)
            int haabTotalDay = (int)((daysSinceCreation + 348) % 365);
            int haabMonthIdx = haabTotalDay / 20;
            int haabDay = haabTotalDay % 20;

            return new MayaDate
            {
                LongCount = new LongCount(baktun, katun, tun, winal, kin),
                TzolkinNumber = tzolkinNum,
                TzolkinName = TzolkinNames[tzolkinNameIdx],
                HaabDay = haabDay,
                HaabMonth = HaabMonths[haabMonthIdx]
            };
        }

        /// <summary>
        /// Convierte una Cuenta Larga Maya a fecha Gregoriana (Año, Mes, Día).
        /// </summary>
        public static (int Year, int Month, int Day) MayaToGregorian(LongCount lc, 
            long correlation = GMT_CORRELATION)
        {
            long jdn = lc.ToTotalDays() + correlation;
            return JdnToGregorian(jdn);
        }

        /// <summary>
        /// Algoritmo estándar para convertir fecha Gregoriana
        /// (incluyendo fechas a.C. astronómicas) a Día Juliano (JDN).
        /// Nota: En numeración astronómica, 1 a.C. = 0, 2 a.C. = -1, etc.
        /// </summary>
        public static long GregorianToJdn(int year, int month, int day)
        {
            int a = (14 - month) / 12;
            int y = year + 4800 - a;
            int m = month + (12 * a) - 3;

            return day + ((153 * m + 2) / 5) 
                + (365L * y) + (y / 4) 
                - (y / 100) + (y / 400)
                - 32045;
        }

        /// <summary>
        /// Algoritmo inverso para convertir Día Juliano (JDN) a fecha Gregoriana.
        /// </summary>
        public static (int Year, int Month, int Day) JdnToGregorian(long jdn)
        {
            long a = jdn + 32044;
            long b = (4 * a + 3) / 146097;
            long c = a - ((146097 * b) / 4);
            long d = (4 * c + 3) / 1461;
            long e = c - ((1461 * d) / 4);
            long m = (5 * e + 2) / 153;

            int day = (int)(e - ((153 * m + 2) / 5) + 1);
            int month = (int)(m + 3 - 12 * (m / 10));
            int year = (int)(100 * b + d - 4800 + (m / 10));

            return (year, month, day);
        }
    }

    class Program
    {
        static void Main()
        {
            // Ejemplo: Conversión de la fecha de ayer a Maya
            var fechaX = DateTime.Now.Date.AddDays(-1);
            var ayer = MayaConverter.GregorianToMaya(fechaX.Year,
                fechaX.Month, fechaX.Day);
            Console.WriteLine($"{fechaX:d} -> {ayer}");

            // Ejemplo 1: Fin del 13 B'ak'tun según GMT (21 de diciembre de 2012)
            var fecha1 = MayaConverter.GregorianToMaya(
                year: 2012, month: 12, day: 21);
            Console.WriteLine($"21/12/2012 -> {fecha1}");
            // Salida esperada: 13.0.0.0.0 | 4 Ajaw | 3 K'ank'in

            // Ejemplo 2: Fecha actual
            var hoy = MayaConverter.GregorianToMaya(DateTime.Now.Year,
                DateTime.Now.Month, DateTime.Now.Day);
            Console.WriteLine($"{DateTime.Now:d} -> {hoy}");

            // Ejemplo 3: Conversión inversa (0.0.0.0.0 a Gregoriano)
            var origen = MayaConverter.MayaToGregorian(new LongCount(0, 0, 0, 0, 0));
            Console.WriteLine($"0.0.0.0.0  -> {origen.Day:D2}/{origen.Month:D2}/{origen.Year} (11 de agosto de 3114 a.C., origen según GMT)");
            // Salida esperada: 11/08/-3113 (11 de agosto de 3114 a.C.)
        }
    }
}