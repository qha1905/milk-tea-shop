namespace MilkTeaShop.App.Core;

/// <summary>
/// Bộ chuyển đổi lưu trữ tiến trình dạng key-value JSON (tách biệt LocalStorage của trình duyệt).
/// </summary>
public interface IStorageAdapter
{
    string? Load(string key);
    void Save(string key, string value);
    void Remove(string key);
}
