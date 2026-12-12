namespace MilkTeaShop.App.Core;

/// <summary>
/// Cài đặt mặc định của <see cref="IRandomSource"/> dùng <see cref="Random.Shared"/>.
/// </summary>
public sealed class SystemRandomSource : IRandomSource
{
    public double NextDouble() => Random.Shared.NextDouble();
    public int NextInt(int minInclusive, int maxExclusive) => Random.Shared.Next(minInclusive, maxExclusive);
}
