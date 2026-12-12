using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using MilkTeaShop.App.Core;

namespace MilkTeaShop.App.Interop;

/// <summary>
/// Adapter lưu trữ tiến trình vào LocalStorage của trình duyệt thông qua [JSImport].
/// </summary>
[SupportedOSPlatform("browser")]
public sealed partial class BrowserStorageAdapter : IStorageAdapter
{
    public string? Load(string key) => StorageGet(key);

    public void Save(string key, string value) => StorageSet(key, value);

    public void Remove(string key) => StorageRemove(key);

    [JSImport("storageGet", "gameInterop")]
    private static partial string? StorageGet(string key);

    [JSImport("storageSet", "gameInterop")]
    private static partial void StorageSet(string key, string value);

    [JSImport("storageRemove", "gameInterop")]
    private static partial void StorageRemove(string key);
}
