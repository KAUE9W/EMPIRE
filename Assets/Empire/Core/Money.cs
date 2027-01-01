using System;

namespace Empire.Core
{
    /// <summary>
    /// Representação monetária baseada em centavos (long) para evitar drift de float.
    /// Valores são em centavos da moeda base do jogo (BRL por padrão).
    /// </summary>
    [Serializable]
    public readonly struct Money : IComparable<Money>, IEquatable<Money>
    {
        public readonly long Cents;

        public Money(long cents) => Cents = cents;

        public static Money Zero => new Money(0);
        public static Money FromCents(long cents) => new Money(cents);
        public static Money FromUnits(decimal units) => new Money((long)Math.Round(units * 100m, MidpointRounding.AwayFromZero));

        public decimal ToUnits() => Cents / 100m;
        public bool IsNegative => Cents < 0;
        public bool IsZero => Cents == 0;

        public static Money operator +(Money a, Money b) => new Money(a.Cents + b.Cents);
        public static Money operator -(Money a, Money b) => new Money(a.Cents - b.Cents);
        public static Money operator -(Money a) => new Money(-a.Cents);
        public static Money operator *(Money a, decimal factor) => new Money((long)Math.Round(a.Cents * factor, MidpointRounding.AwayFromZero));
        public static Money operator *(decimal factor, Money a) => a * factor;
        public static Money operator /(Money a, int divisor) => new Money(divisor == 0 ? 0 : a.Cents / divisor);

        public static bool operator >(Money a, Money b) => a.Cents > b.Cents;
        public static bool operator <(Money a, Money b) => a.Cents < b.Cents;
        public static bool operator >=(Money a, Money b) => a.Cents >= b.Cents;
        public static bool operator <=(Money a, Money b) => a.Cents <= b.Cents;
        public static bool operator ==(Money a, Money b) => a.Cents == b.Cents;
        public static bool operator !=(Money a, Money b) => a.Cents != b.Cents;

        public int CompareTo(Money other) => Cents.CompareTo(other.Cents);
        public bool Equals(Money other) => Cents == other.Cents;
        public override bool Equals(object obj) => obj is Money other && Equals(other);
        public override int GetHashCode() => Cents.GetHashCode();

        public override string ToString()
        {
            decimal units = ToUnits();
            string sign = units < 0 ? "-" : "";
            decimal abs = Math.Abs(units);
            if (abs >= 1_000_000_000m) return $"{sign}R$ {abs / 1_000_000_000m:0.##} bi";
            if (abs >= 1_000_000m) return $"{sign}R$ {abs / 1_000_000m:0.##} mi";
            if (abs >= 1_000m) return $"{sign}R$ {abs / 1_000m:0.##} mil";
            return $"{sign}R$ {abs:0.00}";
        }

        public string ToRawString() => $"R$ {ToUnits():N2}";
    }
}
