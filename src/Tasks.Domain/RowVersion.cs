namespace Tasks.Domain;

public readonly record struct RowVersion(uint Value)
{
    public static implicit operator RowVersion(uint value) => new(value);
    public static implicit operator uint(RowVersion version) => version.Value;
}