namespace MilkTeaShop.App.Core;

/// <summary>
/// Nguồn sinh số ngẫu nhiên trừu tượng giúp kiểm thử xác định.
/// </summary>
public interface IRandomSource
{
    double NextDouble();
    int NextInt(int minInclusive, int maxExclusive);
}
