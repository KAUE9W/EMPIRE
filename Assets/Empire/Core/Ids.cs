using System;

namespace Empire.Core
{
    [Serializable]
    public readonly struct CompanyId : IEquatable<CompanyId>
    {
        public readonly string Value;
        public CompanyId(string value) => Value = value ?? string.Empty;
        public static CompanyId New() => new CompanyId(Guid.NewGuid().ToString("N"));
        public bool Equals(CompanyId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is CompanyId other && Equals(other);
        public override int GetHashCode() => Value != null ? Value.GetHashCode() : 0;
        public override string ToString() => Value;
        public static bool operator ==(CompanyId left, CompanyId right) => left.Equals(right);
        public static bool operator !=(CompanyId left, CompanyId right) => !left.Equals(right);
    }

    [Serializable]
    public readonly struct EmployeeId : IEquatable<EmployeeId>
    {
        public readonly string Value;
        public EmployeeId(string value) => Value = value ?? string.Empty;
        public static EmployeeId New() => new EmployeeId(Guid.NewGuid().ToString("N"));
        public bool Equals(EmployeeId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is EmployeeId other && Equals(other);
        public override int GetHashCode() => Value != null ? Value.GetHashCode() : 0;
        public override string ToString() => Value;
    }

    [Serializable]
    public readonly struct ProductId : IEquatable<ProductId>
    {
        public readonly string Value;
        public ProductId(string value) => Value = value ?? string.Empty;
        public static ProductId New() => new ProductId(Guid.NewGuid().ToString("N"));
        public bool Equals(ProductId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ProductId other && Equals(other);
        public override int GetHashCode() => Value != null ? Value.GetHashCode() : 0;
        public override string ToString() => Value;
    }

    [Serializable]
    public readonly struct ProjectId : IEquatable<ProjectId>
    {
        public readonly string Value;
        public ProjectId(string value) => Value = value ?? string.Empty;
        public static ProjectId New() => new ProjectId(Guid.NewGuid().ToString("N"));
        public bool Equals(ProjectId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is ProjectId other && Equals(other);
        public override int GetHashCode() => Value != null ? Value.GetHashCode() : 0;
        public override string ToString() => Value;
    }
}
